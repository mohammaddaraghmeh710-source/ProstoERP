using System;
using System.Configuration;
using System.Data.SqlClient;
using System.IO;
using System.Text;
using System.Web;
using System.Web.Hosting;
// Loaded into the isolated schema-only test application, never Portal.
public sealed class HRRequestHost : MarshalByRefObject {
 sealed class Worker:SimpleWorkerRequest {
  string path,query,token,contentType;byte[] body;public MemoryStream Output=new MemoryStream();public int Status=200;public string ContentType;
  public Worker(string path,string query,byte[] body,string token,string contentType):base("fixture.aspx",query,new StringWriter()){this.path=path;this.query=query;this.body=body;this.token=token;this.contentType=contentType;}
  public override string GetFilePath(){return "/"+path;}public override string GetFilePathTranslated(){return Path.Combine(HttpRuntime.AppDomainAppPath,path.Replace('/',Path.DirectorySeparatorChar));}public override string GetPathInfo(){return "";}public override string GetUriPath(){return "/"+path;}public override string GetRawUrl(){return "/"+path+"?"+query;}
  public override string GetHttpVerbName(){return body==null?"GET":"POST";}public override byte[] GetPreloadedEntityBody(){return body;}public override int GetPreloadedEntityBodyLength(){return body==null?0:body.Length;}public override int GetTotalEntityBodyLength(){return GetPreloadedEntityBodyLength();}public override bool IsEntireEntityBodyIsPreloaded(){return true;}
  public override string[][] GetUnknownRequestHeaders(){return token==null?null:new[]{new[]{"X-HR-Request-CSRF",token}};}
  public override string GetKnownRequestHeader(int index){if(index==HeaderCookie)return "ASP.NET_SessionId=hrrequestfixtureabcdefgh";if(index==HeaderContentType&&body!=null)return contentType;if(index==HeaderContentLength&&body!=null)return body.Length.ToString();return base.GetKnownRequestHeader(index);}
  public override void SendResponseFromMemory(byte[] data,int length){Output.Write(data,0,length);}public override void SendStatus(int code,string description){Status=code;}
  public override void SendKnownResponseHeader(int index,string value){if(index==HeaderContentType)ContentType=value;}
  public override void SendResponseFromFile(string name,long offset,long length){using(var file=File.OpenRead(name)){file.Position=offset;var bytes=new byte[8192];while(length>0){int read=file.Read(bytes,0,(int)Math.Min(bytes.Length,length));if(read==0)break;Output.Write(bytes,0,read);length-=read;}}}
 }
 public int Status;public string ContentType;public byte[] Bytes;
 public string Request(string url,byte[] body,string token,string contentType){var parts=url.TrimStart('/').Split(new[]{'?'},2);var worker=new Worker(parts[0],parts.Length>1?parts[1]:"",body,token,contentType);HttpRuntime.ProcessRequest(worker);Status=worker.Status;ContentType=worker.ContentType;Bytes=worker.Output.ToArray();return Encoding.UTF8.GetString(Bytes);}
 public override object InitializeLifetimeService(){return null;}
}
public sealed class HRRequestFixtureIdentity:IHttpModule {

 public void Init(HttpApplication app){app.PostAcquireRequestState+=delegate{var context=HttpContext.Current;int actor;if(context.Session==null||!Int32.TryParse(context.Request.QueryString["fixtureActor"],out actor))return;var builder=new SqlConnectionStringBuilder(ConfigurationManager.ConnectionStrings["Prosto_ERP_ConnectionConnection"].ConnectionString);if(!System.Text.RegularExpressions.Regex.IsMatch(builder.InitialCatalog,"^HRRequestTest_[a-f0-9]{32}$")||!(builder.DataSource=="localhost"||builder.DataSource=="."||builder.DataSource=="(local)"))throw new HttpException(403,"Isolated test database required.");CRM.CustomerPortalData.Current=null;if(actor==0){CRM.SessionManager.GetInstance.Users=null;return;}CRM.SessionManager.GetInstance.Users=new CRM.UserEntity{UserID=actor,UserType=actor==1?1:4,Username="fixture",NameAr="Synthetic employee"};};}
 public void Dispose(){}
}
