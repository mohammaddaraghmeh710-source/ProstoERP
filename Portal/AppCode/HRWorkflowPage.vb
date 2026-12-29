Imports System.Web
Imports System.Web.Script.Serialization

Public Class HRWorkflowPage
    Inherits PageBase
    Public Property BootstrapJson As String = "{}"
    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        Response.Cache.SetCacheability(HttpCacheability.NoCache) : Response.Cache.SetNoStore()
        If SessionManager.GetInstance.Users Is Nothing Then
            Response.Redirect("~/Login.aspx") : Return
        End If
        Dim actor = SessionManager.GetInstance.Users.UserID
        ContentManagementData.RequireAdmin(actor)
        If Session("HRWorkflowCSRF") Is Nothing Then Session("HRWorkflowCSRF") = Guid.NewGuid().ToString("N")
        Dim kind = If(Request.Path.IndexOf("Vacation", StringComparison.OrdinalIgnoreCase) >= 0, "vacation", "leave")
        Dim workflowId As Integer
        If VirtualPathUtility.GetFileName(Request.Path).StartsWith("Add", StringComparison.OrdinalIgnoreCase) AndAlso
            Integer.TryParse(Request.QueryString("id"), workflowId) AndAlso workflowId > 0 Then
            Title = If(kind = "vacation", "تعديل مسار الإجازات", "تعديل مسار المغادرات") & " | مدير النظام"
        End If
        BootstrapJson = (New JavaScriptSerializer With {.MaxJsonLength = 5000000}).Serialize(New With {.csrf = CStr(Session("HRWorkflowCSRF")), .data = HRWorkflowData.Load(actor, kind)}).Replace("<", "\u003c").Replace(">", "\u003e").Replace("&", "\u0026")
    End Sub
End Class
