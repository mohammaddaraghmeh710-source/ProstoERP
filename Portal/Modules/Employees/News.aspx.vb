Imports System.Web.UI.WebControls
Public Class EmployeeNewsList
 Inherits PageBase
 Protected newsFeed As System.Web.UI.UserControl
 
 Protected Overrides Sub OnLoad(e As EventArgs)
  MyBase.OnLoad(e)
  If SessionManager.GetInstance.Users Is Nothing Then
   Response.Redirect("~/Login.aspx",False) : Context.ApplicationInstance.CompleteRequest() : Return
  End If
  EmployeePortalHome.BindNews(newsFeed,NewsData.EmployeeItems(),False)
 End Sub
End Class
