Public Class Add_News
    Inherits PageBase

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        Response.Redirect("/Modules/News/Manage_News.aspx?editor=0")
    End Sub
End Class
