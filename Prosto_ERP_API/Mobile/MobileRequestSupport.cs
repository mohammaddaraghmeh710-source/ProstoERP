using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Http;
using Newtonsoft.Json;

namespace Prosto_ERP_API.Mobile
{
    internal static class MobileRequestSupport {
        internal static readonly JsonSerializerSettings JsonSettings=new JsonSerializerSettings { MissingMemberHandling=MissingMemberHandling.Error,TypeNameHandling=TypeNameHandling.None,MaxDepth=16 };
        internal static DateTimeOffset ParseTime(string value) {
            DateTimeOffset parsed;
            if(value==null || !Regex.IsMatch(value,@"(?:Z|[+-]\d{2}:\d{2})$") || !DateTimeOffset.TryParse(value,CultureInfo.InvariantCulture,DateTimeStyles.None,out parsed)) throw Invalid();
            return parsed;
        }
        internal static void ValidateOperation(Guid operation,string occurredAt) {
            var time=ParseTime(occurredAt);
            if(operation==Guid.Empty || time.Year<2000 || time>DateTimeOffset.UtcNow.AddMinutes(5)) throw Invalid();
        }
        internal static List<Dictionary<string,object>> Rows(DataSet data,int table=0) {
            if(data.Tables.Count<=table) return new List<Dictionary<string,object>>();
            return data.Tables[table].Rows.Cast<DataRow>().Select(r=> {
                var result=MobileApiSupport.Row(r);
                foreach(var key in result.Keys.ToList()) if(result[key] is DateTime) result[key]=DateTime.SpecifyKind((DateTime)result[key],DateTimeKind.Utc);
                return result;
            }).ToList();
        }
        internal static MobileRequestException Invalid() { return new MobileRequestException(HttpStatusCode.BadRequest,"INVALID_REQUEST","تحقق من الحقول المطلوبة والقيم المرسلة."); }
    }
    public class MobileEmployeeIdentity { [Range(1,int.MaxValue)] public int EmployeeNumber { get;set; } }
    public class MobileRequestEvent : MobileEmployeeIdentity {
        public Guid OperationID { get;set; }
        [Required,StringLength(40)] public string OccurredAt { get;set; }
    }
    internal sealed class MobileRequestException : Exception {
        internal readonly HttpStatusCode Status; internal readonly string Code;
        internal MobileRequestException(HttpStatusCode status,string code,string message):base(message) { Status=status; Code=code; }
    }
    internal sealed class MobileRequestDb : IDisposable {
        readonly SqlConnection connection; SqlTransaction transaction;
        internal MobileRequestDb() { connection=new SqlConnection(ConfigurationManager.ConnectionStrings["Prosto_ERP_ConnectionConnection"].ConnectionString); connection.Open(); }
        internal void Begin() { transaction=connection.BeginTransaction(); }
        internal void Commit() { transaction.Commit(); transaction.Dispose(); transaction=null; }
        internal bool RollbackConfirmed() { try { if(transaction==null || transaction.Connection==null) return false; transaction.Rollback(); return true; } catch { return false; } }
        internal DataSet Proc(string name,params object[] parameters) { return Query(name,CommandType.StoredProcedure,parameters); }
        internal DataSet Text(string sql,params object[] parameters) { return Query(sql,CommandType.Text,parameters); }
        DataSet Query(string sql,CommandType type,object[] parameters) {
            using(var cmd=new SqlCommand(sql,connection,transaction)) {
                cmd.CommandType=type; cmd.CommandTimeout=60;
                for(int i=0;i<parameters.Length;i+=2) cmd.Parameters.AddWithValue("@"+parameters[i],parameters[i+1]??DBNull.Value);
                var result=new DataSet(); using(var adapter=new SqlDataAdapter(cmd)) adapter.Fill(result); return result;
            }
        }
        public void Dispose() { if(transaction!=null) transaction.Dispose(); connection.Dispose(); }
    }
}
