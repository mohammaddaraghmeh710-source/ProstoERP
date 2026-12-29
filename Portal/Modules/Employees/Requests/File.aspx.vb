Imports System.Web
Imports System.IO
Imports System.Text.RegularExpressions
Public Class HRRequestFilePage
    Inherits PageBase
    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        Response.Cache.SetNoStore()
        If SessionManager.GetInstance.Users Is Nothing Then Throw New HttpException(401, "سجّل الدخول مجددًا.")
        Dim id As Integer
        If Not Integer.TryParse(Request.QueryString("id"), id) Then Throw New HttpException(404, "المرفق غير متاح.")
        Dim row = ReadRecord(SessionManager.GetInstance.Users.UserID, id), stored = CStr(row("StoredName"))
        If Not Regex.IsMatch(stored, "\A[a-f0-9]{32}\.(pdf|png)\z") Then Throw New HttpException(404, "المرفق غير متاح.")
        Dim path = Server.MapPath("~/FileManager/HRRequests/" & stored)
        If Not System.IO.File.Exists(path) Then Throw New HttpException(404, "المرفق غير متاح.")
        Response.ContentType = CStr(row("Mime")) : Response.AddHeader("X-Content-Type-Options", "nosniff")
        Response.AddHeader("Content-Security-Policy", "sandbox")
        Response.AddHeader("Content-Disposition", "attachment; filename*=UTF-8''" & Uri.EscapeDataString(CStr(row("OriginalName"))))
        Response.TransmitFile(path) : Context.ApplicationInstance.CompleteRequest()
    End Sub
    Protected Overridable Function ReadRecord(actor As Integer, id As Integer) As System.Data.DataRow
        Return HRRequestData.FileRecord(actor, id)
    End Function
    Protected Overrides Sub Render(writer As System.Web.UI.HtmlTextWriter)
    End Sub
End Class
