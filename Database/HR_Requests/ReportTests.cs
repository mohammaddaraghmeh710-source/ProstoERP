using System;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Web;
using System.Xml.Linq;
using CRM;
class ReportTests {
 static int checks;
 static string Connection {get{return System.Configuration.ConfigurationManager.ConnectionStrings["Prosto_ERP_ConnectionConnection"].ConnectionString;}}
 static object Scalar(string sql){using(var c=new SqlConnection(Connection)){c.Open();return new SqlCommand(sql,c).ExecuteScalar();}}
 static void Sql(string sql){using(var c=new SqlConnection(Connection)){c.Open();new SqlCommand(sql,c).ExecuteNonQuery();}}
 static void Assert(bool ok,string text){if(!ok)throw new Exception(text);checks++;Console.WriteLine("PASS REPORT: "+text);}
 static void Reject(Action action,string text){try{action();}catch(ArgumentException){Assert(true,text);return;}catch(HttpException){Assert(true,text);return;}throw new Exception("Not rejected: "+text);}
 static HRReportFilter Filter(string kind="vacation"){return new HRReportFilter{Kind=kind};}
 static void Main(){
  Reject(()=>HRRequestReports.Load(2,Filter()),"ordinary employee cannot read global report");Reject(()=>HRRequestReports.Options(2,"vacation"),"ordinary employee cannot read report selectors");
  var all=HRRequestReports.Load(1,Filter());Assert(all.Tables["Requests"].Rows.Count>0,"administrator reads requests without being a participant");
  Assert(all.Tables["Requests"].Rows.Cast<DataRow>().All(r=>(string)r["Kind"]=="vacation"),"vacation report excludes leave requests");
  var leave=HRRequestReports.Load(1,Filter("leave"));Assert(leave.Tables["Requests"].Rows.Count>0,"leave report reads persisted requests");
  var filtered=Filter();filtered.EmployeeID=2;Assert(HRRequestReports.Load(1,filtered).Tables["Requests"].Rows.Cast<DataRow>().All(r=>(int)r["ApplicantID"]==2),"employee filter uses request applicant ID");
  filtered=Filter();filtered.Status="rejected";Assert(HRRequestReports.Load(1,filtered).Tables["Requests"].Rows.Cast<DataRow>().All(r=>(string)r["Status"]=="rejected"),"status filter selects rejected requests");
  filtered=Filter();filtered.TypeID=2;Assert(HRRequestReports.Load(1,filtered).Tables["Requests"].Rows.Count==0,"request-type filter uses local catalog ID");
  filtered=Filter();filtered.FromDate=HRRequestData.Today().AddDays(3).ToString("yyyy-MM-dd");filtered.ToDate=filtered.FromDate;Assert(HRRequestReports.Load(1,filtered).Tables["Requests"].Rows.Count>0,"period filter includes requests overlapping a selected day");
  filtered=Filter();filtered.FromDate="2020-01-01";filtered.ToDate="2020-01-02";Assert(HRRequestReports.Load(1,filtered).Tables["Requests"].Rows.Count==0,"period outside requests yields empty report");
  filtered=Filter();filtered.FromDate="2026-12-01";filtered.ToDate="2026-11-01";Reject(()=>HRRequestReports.Load(1,filtered),"reversed report dates rejected");
  filtered=Filter();filtered.DateBasis="bad";Reject(()=>HRRequestReports.Load(1,filtered),"unknown date basis rejected");
  var id=Convert.ToInt32(Scalar("SELECT MIN(ID) FROM HR_Requests WHERE Kind='vacation' AND Status='approved'"));var single=Filter();single.RequestID=id;
  Sql("UPDATE HR_Requests SET CreatedUtc='2026-10-31T22:00:00',Notes=N'<script>alert(1)</script>',Reason=N'=1+1' WHERE ID="+id);
  filtered=Filter();filtered.RequestID=id;filtered.DateBasis="submitted";filtered.FromDate="2026-11-01";filtered.ToDate="2026-11-01";Assert(HRRequestReports.Load(1,filtered).Tables["Requests"].Rows.Count==1,"submission date range respects Jordan local-day boundaries");
  var seen=Convert.ToInt32(Scalar("SELECT COUNT(*) FROM HR_Request_Notices WHERE ReadUtc IS NOT NULL"));var actions=Convert.ToInt32(Scalar("SELECT COUNT(*) FROM HR_Request_Actions"));var detail=HRRequestReports.Load(1,single);
  var html=HRRequestReports.Print(detail,single,"http://localhost");Assert(html.Contains("&lt;script&gt;")&&!html.Contains("<script>alert"),"print/detail HTML encodes stored request text");Assert(html.Contains("الموافقات")&&html.Contains("المرفقات")&&html.Contains("@media print"),"print document includes approval timeline and attachments");
  Assert(seen==Convert.ToInt32(Scalar("SELECT COUNT(*) FROM HR_Request_Notices WHERE ReadUtc IS NOT NULL"))&&actions==Convert.ToInt32(Scalar("SELECT COUNT(*) FROM HR_Request_Actions")),"report reads do not acknowledge notices or mutate actions");
  var fileID=Convert.ToInt32(Scalar("SELECT TOP(1) ID FROM HR_Request_Files ORDER BY ID"));Assert(HRRequestReports.FileRecord(1,fileID)!=null,"administrator report download permits global request attachment");Reject(()=>HRRequestReports.FileRecord(2,fileID),"report download rejects ordinary employee even on own attachment");Reject(()=>HRRequestData.FileRecord(1,fileID),"employee download path retains participant-only authorization");
  Assert(!all.Tables["Files"].Columns.Contains("StoredName")&&!all.Tables["Files"].Columns.Contains("Hash"),"report datasets omit private storage paths and file hashes");
  Sql("INSERT UsersMembers(ID,FullName_Ar,Employee_Number,Brand_ID,Branch_ID,Shif_ID,Type,IsActive,IsDeleted,IsHR) VALUES(10,'Other brand HR',10,2,2,10,2,1,0,1)");
  var path=new HRWorkflowModel{kind="vacation",brand="2",name="Other brand route",notes="",active=true,branches=new[]{"2"},types=new[]{"1"},rules=new System.Collections.Generic.List<HRWorkflowRule>{new HRWorkflowRule{role="4",steps=new System.Collections.Generic.List<HRWorkflowStep>{new HRWorkflowStep{kind="hr",target="any"}}}}};HRWorkflowData.Save(1,path);
  bool created=false;var otherID=HRRequestData.Submit(6,new HRRequestInput{kind="vacation",typeID=1,startDate=HRRequestData.Today().AddDays(1).ToString("yyyy-MM-dd"),endDate=HRRequestData.Today().AddDays(1).ToString("yyyy-MM-dd"),reason="Other branch request",submissionKey=Guid.NewGuid().ToString()},new System.Collections.Generic.List<HRRequestFile>(),ref created);
  filtered=Filter();filtered.BranchID=2;var other=HRRequestReports.Load(1,filtered);Assert(other.Tables["Requests"].Rows.Count==1&&(int)other.Tables["Requests"].Rows[0]["ID"]==otherID,"administrator branch filter includes another brand's request");
  Sql("UPDATE UsersMembers SET IsActive=0 WHERE ID=6");Assert(HRRequestReports.Options(1,"vacation").Tables["Employees"].Rows.Cast<DataRow>().Any(r=>(int)r["ID"]==6),"historical employee remains selectable after deactivation");Sql("UPDATE UsersMembers SET IsActive=1 WHERE ID=6");
  Sql("DECLARE @i int=0;WHILE @i<55 BEGIN INSERT HR_Requests(Kind,ApplicantID,ApplicantName,BrandID,BranchID,ShiftID,VacationTypeID,LeaveTypeID,TypeName,WorkflowID,WorkflowVersion,RulesSnapshot,StartsAt,EndsAt,Duration,BalanceSnapshot,AllowPastSnapshot,AllowInsufficientSnapshot,AlternateID,Reason,Notes,Phone,Status,CurrentStep,SubmissionKey,PayloadHash) SELECT Kind,ApplicantID,ApplicantName,BrandID,BranchID,ShiftID,VacationTypeID,LeaveTypeID,TypeName,WorkflowID,WorkflowVersion,RulesSnapshot,StartsAt,EndsAt,Duration,BalanceSnapshot,AllowPastSnapshot,AllowInsufficientSnapshot,AlternateID,Reason,Notes,Phone,Status,CurrentStep,NEWID(),PayloadHash FROM HR_Requests WHERE ID="+id+";SET @i+=1;END");
  var first=HRRequestReports.Load(1,Filter(),0);var second=HRRequestReports.Load(1,Filter(),1);all=HRRequestReports.Load(1,Filter());Assert(first.Tables["Requests"].Rows.Count==50&&second.Tables["Requests"].Rows.Count>0&&all.Tables["Requests"].Rows.Count>50,"paged screen and full export cover all filtered records");
  Assert(!first.Tables["Requests"].Rows.Cast<DataRow>().Select(r=>(int)r["ID"]).Intersect(second.Tables["Requests"].Rows.Cast<DataRow>().Select(r=>(int)r["ID"])).Any(),"report pages do not repeat requests");
  var bytes=HRRequestReports.Excel(all,"http://localhost");using(var stream=new MemoryStream(bytes))using(var zip=new ZipArchive(stream,ZipArchiveMode.Read)){
   XNamespace ns="http://schemas.openxmlformats.org/spreadsheetml/2006/main";XDocument workbook;using(var reader=zip.GetEntry("xl/workbook.xml").Open()){workbook=XDocument.Load(reader);}Assert(workbook.Descendants(ns+"sheet").Count()==3,"Excel workbook contains requests approvals and attachments sheets");
   XNamespace rel="http://schemas.openxmlformats.org/officeDocument/2006/relationships";var relationID=workbook.Descendants(ns+"sheet").First().Attribute(rel+"id").Value;XDocument relations;using(var reader=zip.GetEntry("xl/_rels/workbook.xml.rels").Open()){relations=XDocument.Load(reader);}var target=relations.Root.Elements().Single(e=>e.Attribute("Id").Value==relationID).Attribute("Target").Value;var sheetPath=target.StartsWith("/")?target.TrimStart('/'):"xl/"+target;
   XDocument sheet;using(var reader=zip.GetEntry(sheetPath).Open()){sheet=XDocument.Load(reader);}Assert(sheet.Descendants(ns+"row").Count()==all.Tables["Requests"].Rows.Count+1,"Excel includes every filtered request, beyond current screen page");Assert(!sheet.Descendants(ns+"f").Any(),"formula-like request text is exported as text without formulas");
   Assert(zip.Entries.Where(e=>e.FullName.Contains("worksheets/_rels/")).Any(e=>{using(var reader=new StreamReader(e.Open()))return reader.ReadToEnd().Contains("ReportFile.aspx");}),"Excel attachment URLs are clickable authenticated hyperlinks");
  }
  filtered=Filter();filtered.TypeID=2;Assert(HRRequestReports.Excel(HRRequestReports.Load(1,filtered),"http://localhost").Length>0,"empty filtered Excel report remains valid");
  Sql("UPDATE UsersMembers SET IsActive=0 WHERE ID=1");Reject(()=>HRRequestReports.Load(1,Filter()),"inactive administrator cannot export global data");Sql("UPDATE UsersMembers SET IsActive=1 WHERE ID=1");
  Console.WriteLine("Completed "+checks+" report checks.");
 }
}
