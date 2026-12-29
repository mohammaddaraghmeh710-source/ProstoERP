using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Script.Serialization;
using CRM;
using System.Web.UI.WebControls;
class RequestTests {
 static int checks;static JavaScriptSerializer json=new JavaScriptSerializer();
 static string Connection {get{return System.Configuration.ConfigurationManager.ConnectionStrings["Prosto_ERP_ConnectionConnection"].ConnectionString;}}
 static object Scalar(string sql){using(var c=new SqlConnection(Connection)){c.Open();return new SqlCommand(sql,c).ExecuteScalar();}}
 static void Sql(string sql){using(var c=new SqlConnection(Connection)){c.Open();new SqlCommand(sql,c).ExecuteNonQuery();}}
 static void Assert(bool ok,string text){if(!ok)throw new Exception(text);checks++;Console.WriteLine("PASS "+text);}
 static void Reject(Action action,string text){try{action();}catch(ArgumentException){Assert(true,text);return;}catch(HttpException){Assert(true,text);return;}throw new Exception("Not rejected: "+text);}
 static HRRequestInput Input(string kind="vacation"){var date=HRRequestData.Today().AddDays(2).ToString("yyyy-MM-dd");return new HRRequestInput{kind=kind,typeID=1,startDate=date,endDate=HRRequestData.Today().AddDays(4).ToString("yyyy-MM-dd"),leaveDate=date,startTime="10:00",endTime="12:00",alternateID=5,reason="Synthetic request",notes="Test notes",phone="",submissionKey=Guid.NewGuid().ToString()};}
 static int Submit(int actor,HRRequestInput input){bool created=false;return HRRequestData.Submit(actor,input,new List<HRRequestFile>(),ref created);}
 static Dictionary<string,object> Dict(object value){return json.Deserialize<Dictionary<string,object>>(json.Serialize(value));}
 static string Status(int id){return Convert.ToString(Scalar("SELECT Status FROM HR_Requests WHERE ID="+id));}
 static HRWorkflowModel Path(string kind,string role="4", params HRWorkflowStep[] steps){return new HRWorkflowModel{kind=kind,brand="1",name="Synthetic route",notes="",active=true,branches=new[]{"1"},types=new[]{"1"},rules=new List<HRWorkflowRule>{new HRWorkflowRule{role=role,steps=steps.ToList()}}};}
 static DropDownList Option(string value){
  var control=new DropDownList();control.Items.Add(value);return control;
 }
 static HRPolicyFields Editor(){
  return new HRPolicyFields{Brand=Option("1"),Bucket=Option("default"),Alternate=Option("optional"),Holidays=Option("1"),Attachment=Option("0"),Cancellation=Option("0"),Advance=new TextBox{Text="0"},PastLimit=new TextBox()};
 }
 static void DepartmentTests(){
  Sql(@"INSERT Users_Types VALUES(6,'Department manager',6,1,0);
    INSERT Departments VALUES(10,'Kitchen'),(11,'Delivery');
    UPDATE UsersMembers SET Department_ID=10 WHERE ID IN(2,7);
    INSERT UsersMembers(ID,FullName_Ar,Employee_Number,Brand_ID,Branch_ID,Department_ID,Shif_ID,Type,IsActive,IsDeleted) VALUES
     (110,'Kitchen manager',219,1,1,10,10,6,1,0),(11,'Other department',263,1,1,11,10,6,1,0),
     (12,'Other branch',325,1,3,10,10,6,1,0),(13,'Inactive manager',341,1,1,10,10,6,0,0);
    INSERT HR_Vacations_Types(ID,Name_AR,Name_En,Core_ID,Sort_Order,Is_Active,Is_Deleted,BrandID) VALUES(3,'QA Vacation','QA Vacation',103,3,1,0,1);
    INSERT HR_Leaves_Types(ID,Name_AR,Name_En,Core_ID,Sort_Order,Is_Active,Is_Deleted,BrandID) VALUES(3,'QA Leave','QA Leave',203,3,1,0,1);");
  foreach(var kind in new[]{"vacation","leave"}){
   var path=Path(kind,"4",new HRWorkflowStep{kind="role",target="6"},new HRWorkflowStep{kind="role",target="2"},new HRWorkflowStep{kind="hr",target="any"});
   path.types=new[]{"3"};
   Sql("UPDATE UsersMembers SET Department_ID=NULL WHERE ID=2");
   Reject(()=>HRWorkflowData.Save(1,path),kind+" no department blocks activation");
   Sql("UPDATE UsersMembers SET Department_ID=10 WHERE ID=2");
   HRWorkflowData.Save(1,path);
   var actors=new[]{110,4,9};
   for(int stop=0;stop<=3;stop++){
    var input=Input(kind);input.typeID=3;input.reason="QA "+kind+" rejection stage "+stop;
    var id=Submit(2,input);var filter=" WHERE RequestID="+id;
    Assert(Convert.ToInt32(Scalar("SELECT COUNT(*) FROM HR_Request_Recipients"+filter+" AND StepNo=1"))==1&&Convert.ToInt32(Scalar("SELECT UserID FROM HR_Request_Recipients"+filter+" AND StepNo=1"))==110,"only active department manager in matching branch");
    foreach(int other in new[]{11,12,13})Reject(()=>HRRequestData.Detail(other,id),"other department/branch/inactive denied");
    if(stop==0){
     Reject(()=>HRRequestData.Detail(4,id),"later stage cannot open details before its turn");
     Reject(()=>HRRequestData.Decide(110,id,1,"cancelled","QA"),"unsupported cancellation cannot be submitted as approval");
    }
    Reject(()=>HRRequestData.Decide(4,id,1,"rejected","Early"),"branch cannot reject early");
    Reject(()=>HRRequestData.Decide(2,id,1,"approved","Self"),"applicant cannot approve");
    for(int step=1;step<=3;step++){
     int actor=actors[step-1];
     Assert(Convert.ToInt32(Scalar("SELECT COUNT(*) FROM HR_Request_Notices"+filter+" AND Event='action' AND ReadUtc IS NULL AND ToUserID="+actor))==1,"current approver notified");
     if(stop==0 && step==1){
     Sql("UPDATE UsersMembers SET Department_ID=11 WHERE ID=110");
     Reject(()=>HRRequestData.Detail(110,id),"transferred manager cannot view pending details");
     Reject(()=>HRRequestData.Decide(110,id,1,"approved","QA"),"transferred manager cannot approve");
     Reject(()=>HRRequestData.Decide(110,id,1,"rejected","QA"),"transferred manager cannot reject");
     Assert(Convert.ToInt32(Scalar("SELECT COUNT(*) FROM HR_Request_Actions"+filter))==0,"unauthorized attempt leaves request unchanged");
     Sql("UPDATE UsersMembers SET Department_ID=10 WHERE ID=110");
     }
     Assert((bool)Dict(HRRequestData.Detail(actor,id))["canAct"],"current stage is actionable");
     Reject(()=>HRRequestData.Decide(actor,id,step,"rejected","  "),"blank rejection refused");
     bool reject=step==stop;
     HRRequestData.Decide(actor,id,step,reject?"rejected":"approved",reject?"QA reason":"QA approved");
     Reject(()=>HRRequestData.Decide(actor,id,step,"approved","Duplicate"),"repeat decision refused");
     if(reject||step==3)break;
     Assert(Status(id)=="pending","intermediate approval stays pending");
    }
    string expected=stop==0?"approved":"rejected";
    Assert(Status(id)==expected&&Convert.ToInt32(Scalar("SELECT COUNT(*) FROM HR_Request_Actions"+filter))==(stop==0?3:stop),kind+" final status "+expected+" stop="+stop);
    Assert(Convert.ToInt32(Scalar("SELECT COUNT(*) FROM HR_Request_Notices"+filter+" AND ReadUtc IS NULL"))==1&&Convert.ToInt32(Scalar("SELECT COUNT(*) FROM HR_Request_Notices"+filter+" AND ToUserID=2 AND Event='"+expected+"'"))==1,"only applicant notified on closure");
    Assert(Convert.ToInt32(Scalar("SELECT COUNT(*) FROM HR_Request_Notices"+filter+" AND Event='action' AND Version>"+(stop==0?3:stop)))==0,"no later routing after rejection");
    if(stop>0)Assert(json.Serialize(HRRequestData.Detail(2,id)).Contains("QA reason"),"reason visible to applicant");
    Reject(()=>HRRequestData.Decide(9,id,(stop==0?3:stop)+1,"approved","Late"),"closed request immutable");
   }
   // Approved absences only affect new arrivals. Use the real submit and decide paths.
   var hrOnly = new HRWorkflowStep{kind="hr",target="any"};
   path.rules.Add(new HRWorkflowRule{role="6",steps=new List<HRWorkflowStep>{hrOnly}});
   HRWorkflowData.Save(1,path);
   var duty=Input(kind);duty.typeID=3;
   var outstanding=Submit(2,duty);
   Assert((int)Dict(HRRequestData.Bootstrap(110,kind))["pendingDuties"]>0,"manager sees outstanding work before submitting");
   var absence=Input(kind);absence.typeID=3;
   var absenceID=Submit(110,absence);
   Reject(()=>HRRequestData.Decide(9,absenceID,1,"approved",""),kind+" unresolved work prevents final approval");
   Assert(Status(absenceID)=="pending","failed clearance leaves request pending");
   HRRequestData.Decide(110,outstanding,1,"approved","");
   HRRequestData.Decide(9,absenceID,1,"approved","");
   var before=Input(kind);before.typeID=3;var beforeID=Submit(2,before);
   Assert((bool)Dict(HRRequestData.Detail(110,beforeID))["canAct"],"future approved absence does not skip");
   var today=HRRequestData.Today().ToString("yyyyMMdd");
   Sql("UPDATE HR_Requests SET StartsAt=DATEADD(day,-1,'"+today+"'), EndsAt="+(kind=="vacation"?"'"+today+"'":"DATEADD(day,1,'"+today+"')")+" WHERE ID="+absenceID);
   Assert((bool)Dict(HRRequestData.Detail(110,beforeID))["canAct"],kind+" arrival before absence remains assigned");
   var during=Input(kind);during.typeID=3;var duringID=Submit(2,during);
   Assert(Convert.ToInt32(Scalar("SELECT CurrentStep FROM HR_Requests WHERE ID="+duringID))==2,kind+" absence skips department on arrival");
   Assert(Convert.ToInt32(Scalar("SELECT COUNT(*) FROM HR_Request_Notices WHERE RequestID="+duringID+" AND ToUserID=110"))==0,"no notice to skipped manager");
   Reject(()=>HRRequestData.Decide(110,duringID,1,"approved",""),"skipped manager cannot decide");
   Assert((bool)Dict(HRRequestData.Detail(4,duringID))["canAct"],"next manager receives request");
   var report=HRRequestReports.Load(1,new HRReportFilter{Kind=kind,RequestID=duringID});
   Assert((string)report.Tables["Steps"].Rows[0]["Decision"]=="skipped","report identifies skipped step");
   HRRequestData.Decide(4,duringID,1,"approved","");
   HRRequestData.Decide(9,duringID,2,"approved","");
   Assert(Status(duringID)=="approved","explicit final action after skip");
   path.rules[0].steps[0].skipAbsent=false;HRWorkflowData.Save(1,path);
   var noSkip=Input(kind);noSkip.typeID=3;var held=Submit(2,noSkip);
   Assert(Convert.ToInt32(Scalar("SELECT COUNT(*) FROM HR_Request_Routing WHERE Outcome='waiting' AND RequestID="+held))==1,"disabled skip waits");
   Sql("UPDATE HR_Requests SET ApplicantID=4 WHERE ID="+absenceID);
   HRRequestData.RetryWaiting(1,held,kind);
   HRRequestData.Decide(110,beforeID,1,"approved","");
   Assert(Convert.ToInt32(Scalar("SELECT CurrentStep FROM HR_Requests WHERE ID="+beforeID))==3,"branch absent at handoff is skipped");
   Sql("UPDATE HR_Requests SET ApplicantID=110,StartsAt=DATEADD(day,-3,'"+today+"'),EndsAt=DATEADD(day,-2,'"+today+"') WHERE ID="+absenceID);
   HRRequestData.Decide(110,held,2,"approved","");
   Assert(Convert.ToInt32(Scalar("SELECT CurrentStep FROM HR_Requests WHERE ID="+held))==2,"retry sends to same stage only");
   path.rules[0].steps[0]=new HRWorkflowStep{kind="employee",target="2"};HRWorkflowData.Save(1,path);
   var ownStep=Input(kind);ownStep.typeID=3;var ownID=Submit(2,ownStep);
   Assert(Convert.ToInt32(Scalar("SELECT CurrentStep FROM HR_Requests WHERE ID="+ownID))==2,"skip explicitly assigned applicant");
   var dept = new HRWorkflowStep{kind="role",target="6",skipMissing=true};
   path.rules[0].steps[0]=dept;HRWorkflowData.Save(1,path);
   Sql("UPDATE UsersMembers SET Department_ID=NULL WHERE ID=2");
   var unassigned=Input(kind);unassigned.typeID=3;var skipID=Submit(2,unassigned);
   Assert(Convert.ToInt32(Scalar("SELECT CurrentStep FROM HR_Requests WHERE ID="+skipID))==2,"explicit missing manager policy");
   Sql("UPDATE UsersMembers SET Department_ID=10 WHERE ID=2;UPDATE UsersMembers SET IsActive=0 WHERE ID=110");
   var disabled=Input(kind);disabled.typeID=3;
   Reject(()=>Submit(2,disabled),"missing manager setting does not authorize disabled manager bypass");
   dept.skipMissing=false;dept.skipUnavailable=true;HRWorkflowData.Save(1,path);
   var disabledID=Submit(2,disabled);
   Assert(Convert.ToInt32(Scalar("SELECT CurrentStep FROM HR_Requests WHERE ID="+disabledID))==2,"explicit unavailable manager policy");
   Sql("UPDATE UsersMembers SET IsActive=1 WHERE ID=110");
   path.active=false;HRWorkflowData.Save(1,path);
  }
 }
 static void Main(){
  Assert(HRRequestData.Balance("vacation")==10&&HRRequestData.Balance("leave")==7,"temporary balances are fixed ten days and seven hours");
  Assert(Convert.ToInt32(Scalar("SELECT COUNT(*) FROM HR_Vacations_Types WHERE AllowPastDate=1 OR AllowInsufficientBalance=1"))==0,"new type policies default to no");
  using(var c=new SqlConnection(Connection)){c.Open();using(var tx=c.BeginTransaction()){HRRequestData.SavePolicies(c,tx,1,"vacation",1,true,true,Editor(),true);tx.Rollback();}}
  Assert(!(bool)HRRequestData.TypePolicies("vacation",1)["AllowPastDate"],"catalog policy changes share editor transaction rollback");
  Reject(()=>{using(var c=new SqlConnection(Connection)){c.Open();using(var tx=c.BeginTransaction()){HRRequestData.SavePolicies(c,tx,2,"vacation",1,true,true,Editor(),true);}}},"nonadministrator cannot change catalog policies");
  Assert(HRRequestData.Catalog("vacation","",null).Columns.Contains("AllowInsufficientBalance"),"catalog list exposes persisted policy fields");
  var role=new HRWorkflowStep{kind="role",target="3"};var branch=new HRWorkflowStep{kind="role",target="2"};var hr=new HRWorkflowStep{kind="hr",target="any"};
  var path=Path("vacation","4",role,branch,hr);HRWorkflowData.Save(1,path);
  var leavePath=Path("leave","4",new HRWorkflowStep{kind="employee",target="5"},hr);HRWorkflowData.Save(1,leavePath);
  Assert(json.Serialize(HRRequestData.Bootstrap(2,"vacation")).Contains("Test vacation"),"request bootstrap loads real catalogs/profile/alternates");
  var input=Input();var id=Submit(2,input);Assert(Convert.ToDecimal(Scalar("SELECT Duration FROM HR_Requests WHERE ID="+id))==3,"inclusive vacation dates count three calendar days");
  Assert(HRRequestData.Notices(3).Rows.Count==1&&HRRequestData.Notices(4).Rows.Count==0,"only first-stage recipients receive action notice");
  Assert(Convert.ToInt32(Scalar("SELECT COUNT(*) FROM HR_Request_Recipients WHERE RequestID="+id+" AND StepNo=1 AND UserID=8"))==0,"shift manager from other shift is excluded");
  Assert(Submit(2,input)==id,"duplicate submission key replays exact request without duplicates");input.reason="Changed";Reject(()=>Submit(2,input),"changed payload cannot reuse submission key");
  Reject(()=>HRRequestData.Detail(6,id),"unrelated employee cannot read request");Reject(()=>HRRequestData.Decide(4,id,1,"approved",""),"later stage cannot approve early");Reject(()=>HRRequestData.Decide(2,id,1,"approved",""),"applicant cannot approve organizational stage");
  HRRequestData.Detail(3,id);Assert(HRRequestData.Notices(3).Rows.Count==0,"authorized detail acknowledges own exact-version notice");
  HRRequestData.Decide(3,id,1,"approved","Shift approved");Assert(Status(id)=="pending"&&HRRequestData.Notices(4).Rows.Count==1,"first approval advances to branch manager and notifies recipient");
  Reject(()=>HRRequestData.Decide(3,id,1,"approved",""),"stale duplicate decision rejected");
  HRRequestData.Decide(4,id,2,"approved","");Assert(HRRequestData.Notices(7).Rows.Count==1,"HR group is notified after branch approval");
  HRRequestData.Decide(7,id,3,"approved","Final");Assert(Status(id)=="approved"&&HRRequestData.Notices(2).Rows.Count==1,"final approval closes request and notifies applicant");
  Reject(()=>HRRequestData.Decide(9,id,3,"rejected","Late"),"another HR cannot act after final decision");Assert(HRRequestData.Notices(9).Rows.Count==0,"resolved action notices clear for every group member");
  Assert(HRRequestData.Balance("vacation")==10,"approval does not deduct temporary balance");
  var rejected=Submit(2,Input());Reject(()=>HRRequestData.Decide(3,rejected,1,"rejected",""),"rejection requires reason");HRRequestData.Decide(3,rejected,1,"rejected","Reason");Assert(Status(rejected)=="rejected"&&Convert.ToInt32(Scalar("SELECT COUNT(*) FROM HR_Request_Actions WHERE RequestID="+rejected))==1,"first rejection closes request without further routing");
  var past=Input();past.startDate=HRRequestData.Today().AddDays(-2).ToString("yyyy-MM-dd");past.endDate=HRRequestData.Today().ToString("yyyy-MM-dd");Reject(()=>Submit(2,past),"past date denied by default");
  var longRequest=Input();longRequest.endDate=HRRequestData.Today().AddDays(12).ToString("yyyy-MM-dd");Reject(()=>Submit(2,longRequest),"vacation beyond ten days denied by default");
  var reversed=Input();reversed.endDate=HRRequestData.Today().ToString("yyyy-MM-dd");Reject(()=>Submit(2,reversed),"end before start rejected");
  var leave=Input("leave");var leaveId=Submit(2,leave);Assert(Convert.ToDecimal(Scalar("SELECT Duration FROM HR_Requests WHERE ID="+leaveId))==2,"leave ten to twelve counts two hours");
  var longLeave=Input("leave");longLeave.startTime="08:00";longLeave.endTime="16:00";Reject(()=>Submit(2,longLeave),"leave beyond seven hours denied by default");
  var reverseLeave=Input("leave");reverseLeave.endTime="09:00";Reject(()=>Submit(2,reverseLeave),"return time before departure rejected");
  var equal=Input("leave");equal.endTime="10:00";Reject(()=>Submit(2,equal),"zero-duration leave rejected");
  HRRequestData.Decide(5,leaveId,1,"approved","");Assert(Convert.ToInt32(Scalar("SELECT CurrentStep FROM HR_Requests WHERE ID="+leaveId))==2,"specific employee in another branch can approve");
  Sql("UPDATE HR_Vacations_Types SET AllowPastDate=1,AllowInsufficientBalance=1 WHERE ID=1");Assert(Submit(2,past)>0&&Submit(2,longRequest)>0,"type policies can allow past dates and insufficient balance");
  Sql("UPDATE HR_Vacations_Types SET Max_Value=1 WHERE ID=1");Reject(()=>Submit(2,Input()),"catalog maximum still enforced");Sql("UPDATE HR_Vacations_Types SET Max_Value=NULL,AllowPastDate=0,AllowInsufficientBalance=0 WHERE ID=1");
  var missing=Input();missing.typeID=2;Reject(()=>Submit(2,missing),"missing matching workflow prevents submission");Reject(()=>Submit(6,Input()),"missing branch route prevents submission");
  Sql("UPDATE UsersMembers SET IsActive=0 WHERE ID=3");Reject(()=>Submit(2,Input()),"unavailable required manager prevents submission");Sql("UPDATE UsersMembers SET IsActive=1 WHERE ID=3");
  // Requests retain all original steps even after their configurable path changes.
  var frozen=Submit(2,Input());path.rules[0].steps=new List<HRWorkflowStep>{new HRWorkflowStep{kind="employee",target="5"},hr};HRWorkflowData.Save(1,path);
  Assert(Convert.ToInt32(Scalar("SELECT COUNT(*) FROM HR_Request_Steps WHERE RequestID="+frozen))==3,"existing request route snapshot survives path edits");
  var own=Submit(7,Input());Reject(()=>HRRequestData.Decide(7,own,1,"approved",""),"HR cannot act on own request");
  HRRequestData.Decide(5,own,1,"approved","");
  Assert(!(bool)Dict(HRRequestData.Detail(7,own))["canAct"],"HR self exception removed after independent approval");
  Reject(()=>HRRequestData.Decide(7,own,2,"approved",""),"HR cannot approve own final stage");
  Reject(()=>HRRequestData.Decide(7,own,2,"rejected","test"),"HR cannot reject own final stage");
  Assert((bool)Dict(HRRequestData.Detail(9,own))["canAct"],"other HR remains eligible");
  path.rules[0].steps=new List<HRWorkflowStep>{hr};HRWorkflowData.Save(1,path);var direct=Submit(7,Input());Reject(()=>HRRequestData.Decide(7,direct,1,"approved",""),"direct HR-only route never allows applicant self approval");
  var blocked=Submit(2,Input("leave"));Sql("UPDATE UsersMembers SET IsHR=0 WHERE ID IN(7,9)");
  HRRequestData.Decide(5,blocked,1,"approved","");
  Assert(Status(blocked)=="pending" && HRRequestData.Notices(1).Rows.Cast<DataRow>().Any(x=>(int)x["ID"]==blocked && (string)x["EventType"]=="waiting"),"unavailable final stage alerts admin without automatic approval");
  Reject(()=>HRRequestData.RetryWaiting(2,blocked,"leave"),"only administrator can retry");
  Reject(()=>HRRequestData.RetryWaiting(1,blocked,"leave"),"cannot retry without HR");
  Sql("UPDATE UsersMembers SET IsHR=1 WHERE ID IN(7,9)");
  HRRequestData.RetryWaiting(1,blocked,"leave");
  Assert((bool)Dict(HRRequestData.Detail(9,blocked))["canAct"] && HRRequestData.Notices(1).Rows.Count==0,"retry resumes blocked stage and clears alert");
  Reject(()=>HRRequestData.RetryWaiting(1,blocked,"leave"),"retry cannot reassign a pending request");
  HRRequestData.Decide(9,blocked,3,"approved","");
  var fileRequest=Input();var files=new List<HRRequestFile>{new HRRequestFile{originalName="test.pdf",storedName=new string('a',32)+".pdf",mime="application/pdf",length=30,hash=new string('b',64)}};bool fileCreated=false;var withFile=HRRequestData.Submit(2,fileRequest,files,ref fileCreated);files[0].storedName=new string('c',32)+".pdf";Assert(HRRequestData.Submit(2,fileRequest,files,ref fileCreated)==withFile&&!fileCreated,"file metadata replay ignores generated storage name");var fileId=Convert.ToInt32(Scalar("SELECT ID FROM HR_Request_Files WHERE RequestID="+withFile));Assert(HRRequestData.FileRecord(2,fileId)!=null,"applicant can access own request attachment metadata");Reject(()=>HRRequestData.FileRecord(6,fileId),"unrelated employee cannot download attachment");
  Sql("UPDATE UsersMembers SET IsActive=0 WHERE ID=2");Reject(()=>HRRequestData.Detail(2,id),"inactive account cannot read history");Sql("UPDATE UsersMembers SET IsActive=1 WHERE ID=2");
  Assert((int)Dict(HRRequestData.Listing(2,"vacation",false,0,"","","",""))["total"]>0,"owned tracking returns persisted requests");
  Assert((int)Dict(HRRequestData.Listing(6,"vacation",false,0,"","","",""))["total"]==0,"tracking never leaks other applicants");
  // Two members of the current HR pool race: exactly one decision must commit.
  var race=Submit(2,Input());int won=0;Parallel.Invoke(()=>{try{HRRequestData.Decide(7,race,1,"approved","");System.Threading.Interlocked.Increment(ref won);}catch(HttpException){}},()=>{try{HRRequestData.Decide(9,race,1,"approved","");System.Threading.Interlocked.Increment(ref won);}catch(HttpException){}});Assert(won==1&&Convert.ToInt32(Scalar("SELECT COUNT(*) FROM HR_Request_Actions WHERE RequestID="+race))==1,"concurrent HR actions commit exactly once");
  DepartmentTests();
  Console.WriteLine("Completed "+checks+" request checks.");
 }
}
