using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Web;
using System.Web.Script.Serialization;
using CRM;
class WorkflowTests {
 static int checks;
 static void Assert(bool value,string text){if(!value)throw new Exception(text);checks++;Console.WriteLine("PASS "+text);}
 static HRWorkflowModel Model(string kind="vacation"){return new HRWorkflowModel{id=0,version=0,kind=kind,brand="1",name="Test workflow",notes="Notes",active=true,branches=new[]{"1"},types=new[]{"1"},rules=new List<HRWorkflowRule>{new HRWorkflowRule{role="4",steps=new List<HRWorkflowStep>{new HRWorkflowStep{kind="role",target="2"},new HRWorkflowStep{kind="hr",target="any"}}}}};}
 static void Reject(Action action,string text){try{action();}catch(ArgumentException){Assert(true,text);return;}catch(HttpException){Assert(true,text);return;}throw new Exception("Did not reject: "+text);}
 static int Scalar(string sql){using(var c=new SqlConnection(System.Configuration.ConfigurationManager.ConnectionStrings["Prosto_ERP_ConnectionConnection"].ConnectionString)){c.Open();return Convert.ToInt32(new SqlCommand(sql,c).ExecuteScalar());}}
 static void Main(){
  var s=new JavaScriptSerializer();var model=Model();var result=HRWorkflowData.Save(1,model);Assert(model.id>0&&model.version==1,"create vacation and assign ID/version");
  var json=s.Serialize(HRWorkflowData.Load(1,"vacation"));Assert(json.Contains("Test workflow")&&json.Contains("Notes")&&!json.Contains("Password"),"persisted list and minimal real lookup projection");
  model.name="Updated";model.notes="Updated notes";HRWorkflowData.Save(1,model);Assert(model.version==2&&Scalar("SELECT COUNT(*) FROM HR_Workflow_Audit")==2,"edit persists and records audit");
  var stale=Model();stale.id=model.id;stale.version=1;Reject(()=>HRWorkflowData.Save(1,stale),"stale edit rejected");
  Reject(()=>HRWorkflowData.Save(2,Model()),"nonadministrator cannot save");Reject(()=>HRWorkflowData.Load(2,"vacation"),"nonadministrator cannot read private lookups");
  Reject(()=>HRWorkflowData.Save(1,Model()),"active branch/type conflict rejected");
  var alternate=Model();alternate.branches=new[]{"01"};alternate.types=new[]{"01"};Reject(()=>HRWorkflowData.Save(1,alternate),"alternate numeric spellings cannot bypass conflicts");
  var leave=Model("leave");HRWorkflowData.Save(1,leave);Assert(leave.id!=model.id,"same branch and ID allowed in separate leave catalog");
  var draft=Model();draft.active=false;HRWorkflowData.Save(1,draft);Assert(draft.id>0,"overlapping inactive draft allowed");
  var cross=Model();cross.brand="2";Reject(()=>HRWorkflowData.Save(1,cross),"cross-brand branch rejected");
  var employee=Model();employee.active=false;employee.rules[0].steps[0]=new HRWorkflowStep{kind="employee",target="3"};Reject(()=>HRWorkflowData.Save(1,employee),"employee outside workflow brand rejected");
  employee.rules[0].steps[0].target="2";HRWorkflowData.Save(1,employee);Assert(employee.id>0,"specific employee in another branch of same brand saved");
  var bad=Model();bad.rules[0].steps[0].target="4";Reject(()=>HRWorkflowData.Save(1,bad),"requester role cannot approve itself");
  bad=Model();bad.rules[0].steps.RemoveAt(1);Reject(()=>HRWorkflowData.Save(1,bad),"HR terminal step required");
  bad=Model();bad.rules.Add(bad.rules[0]);Reject(()=>HRWorkflowData.Save(1,bad),"duplicate requester rules rejected");
  bad=Model();bad.types=new[]{"99"};Reject(()=>HRWorkflowData.Save(1,bad),"missing type rejected");
  bad=Model();bad.rules[0].steps.Insert(0,bad.rules[0].steps[0]);Reject(()=>HRWorkflowData.Save(1,bad),"duplicate approval steps rejected");
  bad=Model();bad.active=false;bad.kind="wrong";Reject(()=>HRWorkflowData.Save(1,bad),"invalid kind rejected");
  var cnString=System.Configuration.ConfigurationManager.ConnectionStrings["Prosto_ERP_ConnectionConnection"].ConnectionString;
  using(var c=new SqlConnection(cnString)){c.Open();using(var tx=c.BeginTransaction()){HRWorkflowData.SetIsHR(c,tx,1,2,true);tx.Rollback();}}
  Assert(!HRWorkflowData.IsHR(2),"employee flag participates in rollback");
  using(var c=new SqlConnection(cnString)){c.Open();using(var tx=c.BeginTransaction()){HRWorkflowData.SetIsHR(c,tx,1,2,true);tx.Commit();}}
  Assert(HRWorkflowData.IsHR(2)&&Scalar("SELECT COUNT(*) FROM HR_EmployeeFlag_Audit")==1,"employee HR flag and audit persist");
  var nohr=Model();nohr.brand="2";nohr.branches=new[]{"2"};Reject(()=>HRWorkflowData.Save(1,nohr),"active route requires available HR in brand");nohr.active=false;HRWorkflowData.Save(1,nohr);Assert(nohr.id>0,"draft can be saved pending HR assignment");
  Assert(Scalar("SELECT COUNT(*) FROM HR_Workflows")==5,"failed saves leave no partial workflow rows");
  Console.WriteLine("Completed "+checks+" checks.");
 }
}
