Imports System.Data
Imports System.Globalization
Imports System.Web
Imports System.Web.UI.WebControls

Public Class HRReportPage
    Inherits PageBase
    Private Function C(Of T As System.Web.UI.Control)(id As String) As T
        Return DirectCast(Master.FindControl("ContentPlaceHolder1").FindControl(id), T)
    End Function
    Private ReadOnly Property Actor As Integer
        Get
            Return SessionManager.GetInstance.Users.UserID
        End Get
    End Property
    Private ReadOnly Property Kind As String
        Get
            Return If(Request.Path.IndexOf("Vacation", StringComparison.OrdinalIgnoreCase) >= 0, "vacation", "leave")
        End Get
    End Property
    Private Property PageIndex As Integer
        Get
            Return If(ViewState("ReportPage") Is Nothing, 0, CInt(ViewState("ReportPage")))
        End Get
        Set(value As Integer)
            ViewState("ReportPage") = value
        End Set
    End Property
    Protected Overrides Sub OnInit(e As EventArgs)
        MyBase.OnInit(e)
        If SessionManager.GetInstance.Users Is Nothing Then Response.Redirect("~/Login.aspx")
        HRRequestReports.RequireAdmin(Actor)
        ViewStateUserKey = Session.SessionID
        Response.Cache.SetNoStore()
    End Sub
    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        If Not IsPostBack Then
            Try
                Dim options = HRRequestReports.Options(Actor, Kind)
                For Each pair In New Dictionary(Of String, String) From {{"employee", "Employees"}, {"branch", "Branches"}, {"requestType", "Types"}}
                    Dim selectBox = C(Of DropDownList)(pair.Key)
                    selectBox.DataSource = options.Tables(pair.Value) : selectBox.DataValueField = "ID" : selectBox.DataTextField = "Name" : selectBox.DataBind()
                    selectBox.Items.Insert(0, New ListItem("الكل", "0"))
                Next
                BindData()
                Dim requestId As Integer
                If Integer.TryParse(Request.QueryString("waiting"), requestId) AndAlso requestId > 0 Then Detail_Command(Me, New CommandEventArgs("detail", requestId))
            Catch ex As Exception
                ShowError(ex)
            End Try
        End If
    End Sub
    Private Function Filters() As HRReportFilter
        Return New HRReportFilter With {.Kind = Kind, .EmployeeID = Integer.Parse(C(Of DropDownList)("employee").SelectedValue), .BranchID = Integer.Parse(C(Of DropDownList)("branch").SelectedValue), .TypeID = Integer.Parse(C(Of DropDownList)("requestType").SelectedValue), .Status = C(Of DropDownList)("status").SelectedValue, .DateBasis = C(Of DropDownList)("dateBasis").SelectedValue, .FromDate = C(Of TextBox)("fromDate").Text, .ToDate = C(Of TextBox)("toDate").Text}
    End Function
    Private Sub BindData()
        Dim ds = HRRequestReports.Load(Actor, Filters(), PageIndex), counts = ds.Tables("Counts").Rows(0)
        C(Of ListView)("rows").DataSource = ds.Tables("Requests") : C(Of ListView)("rows").DataBind()
        For Each key In {"Total", "Pending", "Approved", "Rejected"}
            C(Of Literal)("count" & key).Text = CInt(counts(key)).ToString(CultureInfo.InvariantCulture)
        Next
        C(Of Literal)("resultCount").Text = "إجمالي النتائج: " & counts("Total") & " — الصفحة " & (PageIndex + 1)
        C(Of Panel)("empty").Visible = ds.Tables("Requests").Rows.Count = 0
        C(Of Button)("previous").Enabled = PageIndex > 0
        C(Of Button)("next").Enabled = (CLng(PageIndex) + 1) * 50 < CInt(counts("Total"))
        C(Of Literal)("message").Text = ""
    End Sub
    Private Sub ShowError(ex As Exception)
        Dim message = If(TypeOf ex Is ArgumentException, ex.Message, "تعذر تحميل التقرير. حدّث الصفحة وحاول مجددًا.")
        C(Of Literal)("message").Text = "<div class='alert alert-danger' role='alert'>" & HttpUtility.HtmlEncode(message) & "</div>"
        If Not TypeOf ex Is ArgumentException Then System.Diagnostics.Trace.TraceError("HR report: {0}", ex.GetType().Name)
    End Sub
    Protected Sub Search_Click(sender As Object, e As EventArgs)
        Try
            PageIndex = 0 : BindData()
        Catch ex As Exception
            ShowError(ex)
        End Try
    End Sub
    Protected Sub Reset_Click(sender As Object, e As EventArgs)
        Response.Redirect(Request.Path)
    End Sub
    Protected Sub Previous_Click(sender As Object, e As EventArgs)
        Try
            PageIndex = Math.Max(0, PageIndex - 1) : BindData()
        Catch ex As Exception
            ShowError(ex)
        End Try
    End Sub
    Protected Sub Next_Click(sender As Object, e As EventArgs)
        Try
            PageIndex += 1 : BindData()
        Catch ex As Exception
            ShowError(ex)
        End Try
    End Sub
    Protected Sub Detail_Command(sender As Object, e As CommandEventArgs)
        Try
            Dim id As Integer
            If Not Integer.TryParse(Convert.ToString(e.CommandArgument), id) OrElse id <= 0 Then Throw New ArgumentException("رقم الطلب غير صحيح.")
            Dim ds = HRRequestReports.Load(Actor, New HRReportFilter With {.Kind = Kind, .RequestID = id})
            If ds.Tables("Requests").Rows.Count <> 1 Then Throw New ArgumentException("الطلب غير متاح في هذا التقرير.")
            Dim retryButton = C(Of Button)("retryRouting")
            retryButton.Visible = ds.Tables("Steps").Select("Decision='waiting'").Length > 0
            retryButton.CommandArgument = id.ToString(CultureInfo.InvariantCulture)
            C(Of Literal)("detail").Text = HRRequestReports.Details(ds, ds.Tables("Requests").Rows(0), "")
            System.Web.UI.ScriptManager.RegisterStartupScript(Me, Me.GetType(), "hr-report-detail", "document.addEventListener('DOMContentLoaded',function(){bootstrap.Modal.getOrCreateInstance(document.getElementById('reportDetail')).show();},{once:true});", True)
        Catch ex As Exception
            ShowError(ex)
        End Try
    End Sub
    Protected Sub RetryRouting_Command(sender As Object, e As CommandEventArgs)
        Try
            HRRequestData.RetryWaiting(Actor, Integer.Parse(CStr(e.CommandArgument), CultureInfo.InvariantCulture), Kind)
            BindData()
            C(Of Literal)("message").Text = "<div role='status' class='alert alert-success'>أُعيد توجيه الطلب إلى المسؤول المتاح في المرحلة نفسها.</div>"
        Catch ex As Exception
            ShowError(ex)
        End Try
    End Sub
    Private Sub Output(format As String)
        Dim filter = Filters(), values = HttpUtility.ParseQueryString("")
        values("kind") = filter.Kind : values("employee") = filter.EmployeeID.ToString(CultureInfo.InvariantCulture) : values("branch") = filter.BranchID.ToString(CultureInfo.InvariantCulture) : values("type") = filter.TypeID.ToString(CultureInfo.InvariantCulture)
        values("status") = filter.Status : values("basis") = filter.DateBasis : values("from") = filter.FromDate : values("to") = filter.ToDate : values("format") = format
        Response.Redirect("ReportOutput.aspx?" & values.ToString())
    End Sub
    Protected Sub Export_Click(sender As Object, e As EventArgs)
        Output("excel")
    End Sub
    Protected Sub Print_Click(sender As Object, e As EventArgs)
        Output("print")
    End Sub
End Class

Public Class HRReportOutput
    Inherits PageBase
    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        Response.Cache.SetNoStore() : Response.AddHeader("X-Content-Type-Options", "nosniff")
        Try
            If SessionManager.GetInstance.Users Is Nothing Then Throw New HttpException(401, "سجّل الدخول مجددًا.")
            Dim actor = SessionManager.GetInstance.Users.UserID
            HRRequestReports.RequireAdmin(actor)
            If Request.HttpMethod <> "GET" Then Throw New HttpException(405, "استخدم GET.")
            Dim filter As New HRReportFilter With {.Kind = Request.QueryString("kind"), .EmployeeID = Number("employee"), .BranchID = Number("branch"), .TypeID = Number("type"), .Status = If(Request.QueryString("status"), ""), .DateBasis = If(Request.QueryString("basis"), "period"), .FromDate = Request.QueryString("from"), .ToDate = Request.QueryString("to")}
            Dim format = Request.QueryString("format")
            If format <> "excel" AndAlso format <> "print" Then Throw New ArgumentException("صيغة التقرير غير صحيحة.")
            Dim ds = HRRequestReports.Load(actor, filter), baseUrl = Request.Url.GetLeftPart(UriPartial.Authority)
            If format = "excel" Then
                Dim bytes = HRRequestReports.Excel(ds, baseUrl)
                Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
                Response.AddHeader("Content-Disposition", "attachment; filename=HR-" & filter.Kind & "-report.xlsx")
                Response.BinaryWrite(bytes)
            Else
                Response.ContentType = "text/html; charset=utf-8"
                Response.Write(HRRequestReports.Print(ds, filter, baseUrl))
            End If
        Catch ex As Exception
            Response.Clear() : Response.Cache.SetNoStore()
            Dim http = TryCast(ex, HttpException)
            Response.StatusCode = If(http IsNot Nothing, http.GetHttpCode(), If(TypeOf ex Is ArgumentException, 422, 500))
            Response.TrySkipIisCustomErrors = True : Response.ContentType = "text/html; charset=utf-8"
            Response.Write("<!doctype html><html lang='ar' dir='rtl'><meta charset='utf-8'><p>" & HttpUtility.HtmlEncode(If(http IsNot Nothing OrElse TypeOf ex Is ArgumentException, ex.Message, "تعذر تجهيز التقرير. حاول مجددًا.")) & "</p></html>")
        End Try
        Context.ApplicationInstance.CompleteRequest()
    End Sub
    Private Function Number(name As String) As Integer
        Dim value As Integer
        If Request.QueryString(name) Is Nothing Then Return 0
        If Not Integer.TryParse(Request.QueryString(name), value) OrElse value < 0 Then Throw New ArgumentException("قيمة تصفية غير صحيحة.")
        Return value
    End Function
    Protected Overrides Sub Render(writer As System.Web.UI.HtmlTextWriter)
    End Sub
End Class

Public Class HRReportFilePage
    Inherits HRRequestFilePage
    Protected Overrides Function ReadRecord(actor As Integer, id As Integer) As DataRow
        Return HRRequestReports.FileRecord(actor, id)
    End Function
End Class
