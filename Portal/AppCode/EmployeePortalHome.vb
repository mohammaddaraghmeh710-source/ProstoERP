Imports System.Data
Imports System.Web
Imports System.Linq
Imports System.Web.UI
Imports System.Web.UI.WebControls

Public Class EmployeePortalHome
 Inherits PageBase
 Protected litName As Literal, litEmployeeNo As Literal, litOrganization As Literal, litMessage As Literal
 Protected litBranch As Literal, litDepartment As Literal
 Protected employeeImage As Image
 Protected newsFeed As UserControl
 Protected Overrides Sub OnLoad(e As EventArgs)
  MyBase.OnLoad(e)
  If SessionManager.GetInstance.Users Is Nothing Then
   Response.Redirect("~/Login.aspx",False)
   Context.ApplicationInstance.CompleteRequest()
   Return
  End If
  Dim homeContent=TryCast(Master.FindControl("ContentPlaceHolder1").FindControl("employeeHomeContent"),Panel)
  If homeContent IsNot Nothing Then
   homeContent.Visible=SessionManager.GetInstance.Users.UserType<>1
   If Not homeContent.Visible Then Return
  End If
  Dim actor=SessionManager.GetInstance.Users.UserID,employee=actor
  If Request.QueryString("EmployeeID") IsNot Nothing AndAlso (Not Integer.TryParse(Request.QueryString("EmployeeID"),employee) OrElse employee<=0) Then Throw New HttpException(400,"رقم الموظف غير صالح")
  If employee<>actor AndAlso SessionManager.GetInstance.Users.UserType<>1 Then Throw New HttpException(403,"غير مسموح")
  Response.Cache.SetNoStore()
  Dim row=PortalSqlData.Query("dbo.EmployeePortal_Profile",PortalSqlData.Parameter("@Actor",SqlDbType.Int,actor),PortalSqlData.Parameter("@Employee",SqlDbType.Int,employee)).Rows.Item(0)
  litName.Text=Convert.ToString(row("FullName_Ar")) : litEmployeeNo.Text=Convert.ToString(row("Employee_Number"))
  litOrganization.Text=String.Join(" · ",New String(){Convert.ToString(row("BrandName")),Convert.ToString(row("JobTitleName"))}.Where(Function(v) Not String.IsNullOrWhiteSpace(v)))
  litBranch.Text=If(String.IsNullOrWhiteSpace(Convert.ToString(row("BranchName"))),"غير محدّد",Convert.ToString(row("BranchName")))
  litDepartment.Text=If(String.IsNullOrWhiteSpace(Convert.ToString(row("DepartmentName"))),"غير محدّد",Convert.ToString(row("DepartmentName")))
  Dim image=Convert.ToString(row("User_Image"))
  If Not image.StartsWith("/") AndAlso Not image.StartsWith("~/") Then image=""
  If image.Contains("..") OrElse image.StartsWith("//") OrElse image.Contains("\") Then image=""
  employeeImage.ImageUrl=If(image<>"",image,If(Convert.ToString(row("Gender"))="2","/assets/img/Prosto/avatar-female.png","/assets/img/Prosto/avatar-male.png"))
  BindNews(newsFeed,NewsData.EmployeeItems(),False,3)
 End Sub
 Public Shared Sub BindNews(feed As UserControl,data As DataTable,customer As Boolean, Optional limit As Integer=0)
  Dim rows=data.Copy()
  If limit>0 Then
   rows.DefaultView.Sort="[Date] DESC, PID DESC"
   rows=rows.DefaultView.ToTable()
   While rows.Rows.Count>limit : rows.Rows.RemoveAt(rows.Rows.Count-1) : End While
  End If
  For Each name In New String(){"SafeTitle","SafeBrief","SafeImage","SafeDate","DetailUrl"}
   rows.Columns.Add(name,GetType(String))
  Next
  If Not rows.Columns.Contains("Brand_Name") Then rows.Columns.Add("Brand_Name",GetType(String))
  For Each row As DataRow In rows.Rows
   row("SafeTitle")=If(String.IsNullOrWhiteSpace(Convert.ToString(row("Title_AR"))),Convert.ToString(row("Title_En")),Convert.ToString(row("Title_AR")))
   row("SafeBrief")=If(String.IsNullOrWhiteSpace(Convert.ToString(row("Brief_Ar"))),Convert.ToString(row("Brief_En")),Convert.ToString(row("Brief_Ar")))
   row("SafeImage")=NewsData.CustomerImage(row("Image")) : row("SafeDate")=NewsData.CustomerDate(row("Date"))
   row("DetailUrl")=If(customer,"/CustomerPortal/NewsDetail.aspx?id=","/Modules/Employees/NewsDetail.aspx?id=") & CInt(row("PID")).ToString()
  Next
  Dim items=DirectCast(feed.FindControl("items"),Repeater)
  items.DataSource=rows : items.DataBind()
  DirectCast(feed.FindControl("empty"),Panel).Visible=rows.Rows.Count=0
 End Sub
End Class
