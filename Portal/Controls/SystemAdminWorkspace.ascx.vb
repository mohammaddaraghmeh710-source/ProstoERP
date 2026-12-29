Imports System.Linq
Imports System.Web.UI
Imports System.Web.UI.WebControls
Public Class SystemAdminWorkspace
 Inherits UserControl
 Protected WithEvents reloadAdmin As Button
 Protected WithEvents loadHistory As Button
 Private moduleInfo As SystemAdministrationUI.ModuleDefinition
 Protected Property ConfigurationJson As String="{}"
 Protected Overrides Sub OnInit(e As EventArgs)
  MyBase.OnInit(e)
  moduleInfo=SystemAdministrationUI.Definition(Page)
  Dim styles=Page.Master.FindControl("systemAdminStyles")
  If styles IsNot Nothing Then styles.Visible=moduleInfo IsNot Nothing
  If moduleInfo Is Nothing Then Visible=False : Return
 End Sub
 Protected Overrides Sub OnLoad(e As EventArgs)
  MyBase.OnLoad(e)
  If moduleInfo Is Nothing Then Return
  ScriptManager.GetCurrent(Page).RegisterAsyncPostBackControl(reloadAdmin)
  ScriptManager.GetCurrent(Page).RegisterAsyncPostBackControl(loadHistory)
  Dim key="SystemAdminPage:" & moduleInfo.Manage,token=TryCast(Session(key),String)
  If token Is Nothing Then token=Guid.NewGuid().ToString("N") : Session(key)=token
  Session("SystemAdminEditor:" & token)=moduleInfo.Manage
  If SystemAdministrationUI.IsEditor(Page) Then
   Dim timer=TryCast(Page.Master.FindControl("tmCorrespondenceCount"),Timer)
   If timer IsNot Nothing Then timer.Enabled=False
  End If
  ConfigurationJson=SystemAdministrationUI.Json(New With {.title=moduleInfo.Title,.manage=moduleInfo.Manage,.add=moduleInfo.Add,.edit=moduleInfo.Edit,.special=moduleInfo.Special,.editor=SystemAdministrationUI.IsEditor(Page),.token=token})
  If Page.Title="" Then Page.Title=moduleInfo.Title
 End Sub
 Protected Sub Reload_Click(sender As Object,e As EventArgs)
  SystemAdministrationUI.Refresh(Page)
  Dim content=Page.Master.FindControl("ContentPlaceHolder1"),panel=TryCast(content.FindControl("systemAdminPanel"),UpdatePanel)
  If panel IsNot Nothing Then panel.Update()
 End Sub
 Protected Sub History_Click(sender As Object,e As EventArgs)
  ContentManagementData.RequireAdmin(SessionManager.GetInstance.Users.UserID)
  If moduleInfo Is Nothing OrElse moduleInfo.Special<>"" OrElse SystemAdministrationUI.IsEditor(Page) Then Return
  Dim entity=moduleInfo.Manage.Split("/"c)(2)
  If entity="Users" Then entity="UsersMembers"
  Using db As New Prosto_ERP_ClassLibrary.Prosto_ERP_DataClassesDataContext()
   Dim data=db.ExecuteQuery(Of HistoryRow)("SELECT TOP(100) e.RecordID id,e.Operation action,COALESCE(u.FullName_Ar,CONVERT(nvarchar(20),e.ActorID)) actor,CONVERT(varchar(33),e.OccurredUtc,126)+'Z' [when] FROM dbo.SystemAdminEvents e LEFT JOIN dbo.UsersMembers u ON u.ID=e.ActorID WHERE e.Entity={0} ORDER BY e.EventID DESC",entity).ToList()
   ScriptManager.RegisterStartupScript(Page,Page.GetType(),"history","AdminForms.history(" & SystemAdministrationUI.Json(data) & ");",True)
  End Using
 End Sub
 Public Class HistoryRow
  Public Property id As Integer
  Public Property action As String
  Public Property actor As String
  Public Property [when] As String
 End Class
 Private Sub RegisterCommands(root As Control, manager As ScriptManager)
  If root Is Nothing Then Return
  For Each child As Control In root.Controls
   If TypeOf child Is LinkButton Then manager.RegisterAsyncPostBackControl(child)
   RegisterCommands(child,manager)
  Next
 End Sub
 Protected Overrides Sub OnPreRender(e As EventArgs)
  MyBase.OnPreRender(e)
  If moduleInfo Is Nothing Then Return
  Dim manager=ScriptManager.GetCurrent(Page)
  RegisterCommands(Page.Master.FindControl("ContentPlaceHolder1"),manager)
  Dim target=If(Page.Request.Form("__EVENTTARGET"),"")
  If manager.IsInAsyncPostBack AndAlso Not target.Contains("ContentPlaceHolder1") AndAlso Not target.Contains("reloadAdmin") Then Return
  If manager.IsInAsyncPostBack AndAlso target.Contains("ContentPlaceHolder1") Then
   Dim content=Page.Master.FindControl("ContentPlaceHolder1"),panel=TryCast(content.FindControl("systemAdminPanel"),UpdatePanel)
   If panel IsNot Nothing Then panel.Update()
  End If
  AdminScope.Bind(Page)
  Dim script="if(window.SystemAdministration){"
  If Not SystemAdministrationUI.IsEditor(Page) Then script &= "SystemAdministration.setCounts(" & SystemAdministrationUI.Json(SystemAdministrationUI.Statistics(Page)) & ");"
  script &= "SystemAdministration.initialize();}"
  ScriptManager.RegisterStartupScript(Page,Page.GetType(),"system-admin-initialize",script,True)
 End Sub
End Class
