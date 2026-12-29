Public Class Edit_News
    Inherits PageBase

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        Dim pid As Integer
        If Not Integer.TryParse(Request.QueryString("PID"), pid) OrElse pid <= 0 Then pid = 0
        Response.Redirect(If(pid > 0, "/Modules/News/Manage_News.aspx?editor=" & pid.ToString(Globalization.CultureInfo.InvariantCulture), "/Modules/News/Manage_News.aspx"))
    End Sub
End Class
