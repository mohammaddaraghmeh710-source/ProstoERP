using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Http;
using System.Web.Http.Controllers;
using System.Web.Http.Filters;
using Newtonsoft.Json;

namespace Prosto_ERP_API.Mobile
{
    // Deliberately separate from MobileSession: customer tokens never create an employee identity.
    public sealed class CustomerSessionAttribute : AuthorizationFilterAttribute
    {
        public override void OnAuthorization(HttpActionContext context)
        {
            if(context.Response!=null) return;
            if(!MobileApiSupport.TransportAllowed(context.Request)) {
                context.Response=MobileApiSupport.Error(context.Request,HttpStatusCode.Forbidden,"HTTPS_REQUIRED","Use HTTPS.");return;
            }
            var auth=context.Request.Headers.Authorization;
            var hash=auth!=null && string.Equals(auth.Scheme,"Bearer",StringComparison.OrdinalIgnoreCase) ? MobileApiSupport.TokenHash(auth.Parameter) : null;
            try {
                var rows=hash==null ? new List<Dictionary<string,object>>() : CustomerPortalController.Rows(MobileApiSupport.Query("dbo.CustomerApi_Authenticate",MobileApiSupport.P("@TokenHash",SqlDbType.Binary,hash,32)));
                if(rows.Count==0) { context.Response=MobileApiSupport.Error(context.Request,HttpStatusCode.Unauthorized,"SESSION_INVALID","يلزم تسجيل دخول العميل مجددًا.");return; }
                context.Request.Properties["CustomerSession"]=rows[0];
                context.Request.Properties["CustomerTokenHash"]=hash;
            } catch(Exception ex) {
                Trace.TraceError("Customer authentication failed ({0}).",ex.GetType().Name);
                context.Response=MobileApiSupport.Error(context.Request,HttpStatusCode.InternalServerError,"SERVER_ERROR","تعذر التحقق من الجلسة.");
            }
        }
    }

    [MobileTransport,RoutePrefix("api/v1/customer")]
    public sealed class CustomerPortalController : ApiController
    {
        [HttpPost, Route("splash"), CustomerSession]
        public HttpResponseMessage Splash()
        {
            return Execute(() => Success(MobileController.SplashData(MobileApiSupport.Query("dbo.SplashClaim",
                MobileApiSupport.P("@Actor", SqlDbType.Int, Account),
                MobileApiSupport.P("@Login", SqlDbType.Binary, Request.Properties["CustomerTokenHash"], 32),
                MobileApiSupport.P("@CustomerStamp", SqlDbType.UniqueIdentifier, Stamp)))));
        }

        int retryAfter;
        Dictionary<string,object> Session { get { return (Dictionary<string,object>)Request.Properties["CustomerSession"]; } }
        int Account { get { return Convert.ToInt32(Session["AccountID"]); } }
        Guid Stamp { get { return (Guid)Session["SecurityStamp"]; } }
        // Legacy portal dates are local server dates, not UTC. Preserve their original kind.
        internal static List<Dictionary<string,object>> Rows(DataSet data,int index=0) {
            return data.Tables.Count<=index ? new List<Dictionary<string,object>>() : data.Tables[index].Rows.Cast<DataRow>().Select(MobileApiSupport.Row).ToList();
        }
        DataSet Query(MobileRequestDb db,string proc,params object[] args) {
            return db.Proc(proc,new object[]{"AccountID",Account,"Stamp",Stamp}.Concat(args).ToArray());
        }
        [HttpPost,Route("login")]
        public HttpResponseMessage Login(CustomerPortalLogin model) { return Execute(()=> {
            Validate(model);
            using(var db=new MobileRequestDb()) {
                var rate=Rows(db.Proc("dbo.CustomerApi_CheckLoginRate","ClientHash",ClientHash()))[0];
                if(!Convert.ToBoolean(rate["Allowed"])) { retryAfter=Convert.ToInt32(rate["RetryAfterSeconds"]);throw new MobileRequestException((HttpStatusCode)429,"RATE_LIMIT","حاول تسجيل الدخول لاحقًا."); }
                var credentials=Rows(db.Proc("dbo.Customer_Credentials","Username",model.Username.Trim()));
                var credential=credentials.FirstOrDefault();
                byte[] actual;
                using(var derive=new Rfc2898DeriveBytes(model.Password,credential==null ? new byte[32] : (byte[])credential["Salt"],credential==null ? 210000 : Convert.ToInt32(credential["Iterations"]),HashAlgorithmName.SHA256)) actual=derive.GetBytes(32);
                var expected=credential==null ? new byte[32] : (byte[])credential["PasswordHash"];
                int difference=actual.Length^expected.Length;
                for(int i=0;i<actual.Length;i++) difference|=actual[i]^expected[i];
                var logged=credential==null ? new List<Dictionary<string,object>>() : Rows(db.Proc("dbo.Customer_LoginResult","AccountID",credential["AccountID"],"Stamp",credential["SecurityStamp"],"Success",difference==0));
                if(logged.Count==0) {db.Proc("dbo.Customer_LogLoginFailure","Username",model.Username.Trim());throw new MobileRequestException(HttpStatusCode.Unauthorized,"INVALID_CREDENTIALS","اسم المستخدم أو كلمة المرور غير صحيحة أو الحساب غير متاح.");}
                var identity=logged[0]; string token=MobileApiSupport.NewToken();
                var created=Rows(db.Proc("dbo.CustomerApi_CreateSession","AccountID",identity["AccountID"],"Stamp",identity["SecurityStamp"],"TokenHash",MobileApiSupport.TokenHash(token)))[0];
                return Success(new { Token=token,TokenType="Bearer",ExpiresUtc=created["ExpiresUtc"],IdleMinutes=480,Customer=new { AccountID=identity["AccountID"],Name=identity["Name_AR"] } });
            }
        }); }
        [CustomerSession,HttpPost,Route("logout")]
        public HttpResponseMessage Logout() { return Execute(()=> { using(var db=new MobileRequestDb()) db.Proc("dbo.CustomerApi_Logout","TokenHash",Request.Properties["CustomerTokenHash"]);return Success(new { LoggedOut=true }); }); }
        [CustomerSession,HttpGet,Route("me")]
        public HttpResponseMessage Me() { return Execute(()=> { using(var db=new MobileRequestDb()) {var row=Rows(Query(db,"dbo.Customer_Session"))[0];return Success(new { AccountID=Account,Name=row["Name_AR"],ExpiresUtc=Session["ExpiresUtc"] });} }); }

        byte[] ClientHash() {
            string address=null;object context;
            if(Request.Properties.TryGetValue("MS_HttpContext",out context) && context is HttpContextBase) address=((HttpContextBase)context).Request.UserHostAddress;
            if(string.IsNullOrWhiteSpace(address) && HttpContext.Current!=null) address=HttpContext.Current.Request.UserHostAddress;
            IPAddress parsed;address=IPAddress.TryParse(address,out parsed) ? parsed.MapToIPv6().ToString() : "unknown-connection";
            using(var hash=SHA256.Create()) return hash.ComputeHash(Encoding.UTF8.GetBytes(address));
        }
        void Validate(object model) {if(model==null || !ModelState.IsValid || !Validator.TryValidateObject(model,new ValidationContext(model),new List<ValidationResult>(),true)) throw MobileRequestSupport.Invalid();}
        HttpResponseMessage Success(object data) {var response=Request.CreateResponse(HttpStatusCode.OK,new {Success=true,Data=data});MobileApiSupport.NoCache(response);return response;}
        HttpResponseMessage Execute(Func<HttpResponseMessage> action) {try{return action();}catch(Exception ex){return Failure(ex);}}
        HttpResponseMessage Failure(Exception ex) {
            var known=ex as MobileRequestException;var sql=ex as SqlException;HttpResponseMessage response;
            if(known!=null) response=MobileApiSupport.Error(Request,known.Status,known.Code,known.Message);
            else if(sql!=null && sql.Number==51911) response=MobileApiSupport.Error(Request,HttpStatusCode.Unauthorized,"SESSION_INVALID","يلزم تسجيل الدخول مجددًا.");
            else if(sql!=null && sql.Number==51912) response=MobileApiSupport.Error(Request,HttpStatusCode.NotFound,"NOT_FOUND","الطلب غير متاح لك.");
            else if(sql!=null && (sql.Number==51910 || sql.Number==51500)) response=MobileApiSupport.Error(Request,HttpStatusCode.BadRequest,"BUSINESS_RULE",sql.Message);
            else if(sql!=null && (sql.Number==51802 || sql.Number==1205)) response=MobileApiSupport.Error(Request,HttpStatusCode.Conflict,"RETRY_OPERATION","أعد المحاولة بنفس رقم العملية.");
            else if(ex is JsonException || ex is ArgumentException || ex is FormatException) response=MobileApiSupport.Error(Request,HttpStatusCode.BadRequest,"INVALID_REQUEST","تحقق من بيانات الطلب.");
            else {Trace.TraceError("Customer API failed ({0}).",ex.GetType().Name);response=MobileApiSupport.Error(Request,HttpStatusCode.InternalServerError,"SERVER_ERROR","تعذر إتمام العملية.");}
            if(retryAfter>0) response.Headers.RetryAfter=new RetryConditionHeaderValue(TimeSpan.FromSeconds(retryAfter));return response;
        }
    }
    public sealed class CustomerPortalLogin {
        [Required,StringLength(100)] public string Username {get;set;}
        [Required,StringLength(128)] public string Password {get;set;}
    }
}
