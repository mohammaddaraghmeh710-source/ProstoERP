Imports System.Web
Imports System.Web.Script.Serialization
Public Class HRRequestPage
    Inherits PageBase
    Public Property BootstrapJson As String = "{}"
    Protected Overrides Sub OnInit(e As EventArgs)
        MyBase.OnInit(e)
        If SessionManager.GetInstance.Users Is Nothing Then Response.Redirect("~/Login.aspx")
        ViewStateUserKey = Session.SessionID
    End Sub
    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        Response.Cache.SetCacheability(HttpCacheability.NoCache) : Response.Cache.SetNoStore()
        If Session("HRRequestCSRF") Is Nothing Then Session("HRRequestCSRF") = Guid.NewGuid().ToString("N")
        Dim kind = If(Request.Path.IndexOf("Vacation", StringComparison.OrdinalIgnoreCase) >= 0, "vacation", "leave")
        BootstrapJson = (New JavaScriptSerializer With {.MaxJsonLength = 3000000}).Serialize(New With {.csrf = CStr(Session("HRRequestCSRF")), .key = Guid.NewGuid().ToString("D"), .data = HRRequestData.Bootstrap(SessionManager.GetInstance.Users.UserID, kind)}).Replace("<", "\u003c").Replace(">", "\u003e").Replace("&", "\u0026")
    End Sub
End Class
