Public Class MyProfile
 Inherits PageBase
 Protected Overrides Sub OnLoad(e As EventArgs)
  MyBase.OnLoad(e)
  Dim user = SessionManager.GetInstance.Users
  If user Is Nothing Then Return
  Dim employee = user.UserID
  If Request.QueryString("EmployeeID") IsNot Nothing AndAlso (Not Integer.TryParse(Request.QueryString("EmployeeID"), employee) OrElse employee <= 0) Then Throw New System.Web.HttpException(400, "رقم الموظف غير صالح")
  If employee <> user.UserID AndAlso user.UserType <> 1 Then Throw New System.Web.HttpException(403, "غير مسموح")
  Response.Cache.SetNoStore()
  Response.Redirect("~/Modules/Employees/HRProfile.aspx?EmployeeID=" & employee.ToString(System.Globalization.CultureInfo.InvariantCulture), False)
  Context.ApplicationInstance.CompleteRequest()
 End Sub
End Class
