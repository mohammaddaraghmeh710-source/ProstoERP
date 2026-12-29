Imports System.Data
Imports System.Data.SqlClient
Imports System.IO
Imports System.Web
Imports System.Web.SessionState
Imports System.Web.UI
Imports System.Web.UI.WebControls
Imports System.Text

Public Class SupportEmployeePage
    Inherits PageBase
    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        If SessionManager.GetInstance.Users Is Nothing Then Response.Redirect("~/Login.aspx")
        SupportDeskScreen.Load(Me, False)
    End Sub
End Class

Public Class SupportCustomerPage
    Inherits CustomerPortalPage
    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        SupportDeskScreen.Load(Me, True)
    End Sub
End Class

Friend NotInheritable Partial Class SupportDeskScreen
    Private ReadOnly page As Page
    Private ReadOnly actor As SupportDeskData.Viewer
    Private ReadOnly route As String
    Private ReadOnly token As String
    Private ReadOnly output As New StringBuilder
    Private message As String

    Private Sub New(owner As Page, customer As Boolean)
        page = owner
        actor = SupportDeskData.Current()
        If actor.Customer <> customer Then Throw New HttpException(403, "لا تملك صلاحية الاطلاع.")
        route = If(customer, SupportDeskData.CustomerPage, SupportDeskData.EmployeePage)
        Dim key = "SupportDeskToken:" & actor.Customer.ToString() & ":" & actor.ID.ToString()
        If page.Session(key) Is Nothing Then page.Session(key) = Guid.NewGuid().ToString("N")
        token = CStr(page.Session(key))
    End Sub

    Friend Shared Sub Load(owner As Page, customer As Boolean)
        owner.Response.Cache.SetNoStore()
        owner.Form.Enctype = "multipart/form-data"
        Dim screen As New SupportDeskScreen(owner, customer)
        Dim content = DirectCast(owner.Master.FindControl("ContentPlaceHolder1").FindControl("SupportContent"), Literal)
        content.Text = screen.Render()
    End Sub

    Private Function Render() As String
        Dim mode = Q("view"), id = Num(Q("id")), action = F("supportAction")
        If page.Request.HttpMethod = "POST" AndAlso actor.Admin AndAlso F("supportFilter") <> "" Then
            Dim query = HttpUtility.UrlEncode(F("supportSearch").Substring(0, Math.Min(300, F("supportSearch").Length)))
            If F("supportFilter") = "catalog" AndAlso mode = "catalog" Then
                Dim topics = F("filterCatalog") = "topics", state = F("filterState")
                Redirect(CatalogQuery & "&catalog=" & If(topics, "topics", "types") & "&brand=" & Num(F("filterBrand")) &
                         "&type=" & If(topics, Num(F("filterType")), 0) & "&state=" & HttpUtility.UrlEncode(state) & "&q=" & query)
            ElseIf F("supportFilter") = "requests" AndAlso mode = "" AndAlso id = 0 Then
                Redirect(AdminListQuery(Q("source") = "customers", False) & "&brand=" & Num(F("filterBrand")) &
                         "&status=" & Math.Min(3, Num(F("filterStatus"))) & "&q=" & query)
            Else
                Throw New HttpException(400, "تصفية غير صالحة.")
            End If
            Return ""
        End If
        If page.Request.HttpMethod = "POST" AndAlso action <> "" Then
            If Not String.Equals(token, F("supportToken"), StringComparison.Ordinal) Then Throw New HttpException(403, "انتهت صلاحية النموذج.")
            Try
                Select Case action
                    Case "new"
                        If mode <> "new" Then Throw New HttpException(400, "طلب غير صحيح.")
                        Submit()
                    Case "reply", "close"
                        If id = 0 Then Throw New HttpException(400, "طلب غير صحيح.")
                        SupportDeskData.Reply(actor, id, Convert.FromBase64String(F("supportVersion")), F("supportReply"), action = "close")
                        Redirect("?id=" & id & "&" & AdminListQuery(Q("source") = "customers").Substring(1) &
                                 "&page=" & Math.Max(1, Num(Q("page"))) & "&saved=1")
                    Case "deleteCatalog"
                        If mode <> "catalog" Then Throw New HttpException(400, "طلب غير صحيح.")
                        SupportDeskData.DeleteCatalog(actor,IsTopicCatalog(),Num(F("supportDeleteID")))
                        Redirect(CatalogFilterQuery(IsTopicCatalog()) & "&removed=1")
                    Case "catalog"
                        If mode <> "catalog" Then Throw New HttpException(400, "طلب غير صحيح.")
                        Dim topics = IsTopicCatalog()
                        Dim order As Integer, typeId = If(topics, Num(F("supportType")), 0)
                        If Not Integer.TryParse(F("supportOrder"), order) Then Throw New ArgumentException("أدخل ترتيبًا صحيحًا.")
                        SupportDeskData.SaveCatalog(actor, topics, Num(F("supportEdit")), Num(F("supportBrand")), typeId,
                            F("supportAr"), F("supportEn"), order, F("supportActive") = "1")
                        Redirect(CatalogFilterQuery(topics) & "&page=" & Math.Max(1, Num(Q("page"))) & "&saved=1")
                    Case Else
                        Throw New HttpException(400, "طلب غير صحيح.")
                End Select
                Return ""
            Catch ex As Exception When TypeOf ex Is ArgumentException OrElse TypeOf ex Is FormatException OrElse TypeOf ex Is InvalidDataException OrElse (TypeOf ex Is SqlException AndAlso DirectCast(ex, SqlException).Number = 51530)
                message = If(TypeOf ex Is FormatException, "أعد فتح النموذج وحاول مجددًا.", ex.Message)
            End Try
        End If
        If actor.Admin AndAlso mode <> "new" Then
            output.Append("<div dir='rtl' class='container-xxl flex-grow-1 container-p-y crm-shell crm-types'>")
            If mode = "catalog" Then
                RenderAdminCatalog()
            ElseIf id > 0 Then
                RenderAdminDetail(id)
            Else
                RenderAdminRequests(Q("source") = "customers")
            End If
            Return output.Append("</div>").ToString()
        End If
        output.Append("<div dir='rtl'><h1 class='h4 mb-3'>الشكاوى والاقتراحات</h1>")
        If message IsNot Nothing Then output.Append("<div class='alert alert-danger' role='alert'>" & E(message) & "</div>")
        If mode = "catalog" Then
            Throw New HttpException(403, "هذه الصفحة متاحة لمدير النظام.")
        ElseIf mode = "new" Then
            RenderForm()
        ElseIf id > 0 Then
            RenderDetail(id)
        Else
            RenderList(actor.Customer)
        End If
        Return output.Append("</div>").ToString()
    End Function

    Private Sub Submit()
        If actor.Admin Then Throw New HttpException(403, "التقديم متاح للموظف والعميل.")
        Dim op As Guid, privacy = F("supportPrivacy")
        If Not Guid.TryParseExact(F("supportOperation"), "N", op) OrElse (privacy <> "hidden" AndAlso privacy <> "visible") Then Throw New ArgumentException("حدد خيار الهوية.")
        Dim staged As New List(Of String), attempted As Boolean = False
        Try
            Dim files = SupportAttachmentUpload.Save(page.Request.Files.GetMultiple("supportFiles"), staged)
            attempted = True
            Dim id = SupportDeskData.Submit(actor, op, Num(F("supportBrand")), Num(F("supportBranch")), Num(F("supportType")),
                Num(F("supportTopic")), F("supportTitle"), F("supportDetails"), privacy = "hidden", files)
            If id < 0 Then FileManagerStorage.RemoveUncommitted(staged)
            Redirect("?id=" & Math.Abs(id) & "&sent=1")
        Catch ex As Exception
            Dim sql = TryCast(ex, SqlException)
            If Not attempted OrElse TypeOf ex Is ArgumentException OrElse (sql IsNot Nothing AndAlso sql.Number = 51530) Then FileManagerStorage.RemoveUncommitted(staged)
            Throw
        End Try
    End Sub

    Private Sub Redirect(query As String)
        page.Response.Redirect(route & query, False)
        HttpContext.Current.ApplicationInstance.CompleteRequest()
    End Sub
    Private Function Q(name As String) As String
        Return If(page.Request.QueryString(name), "")
    End Function
    Private Function F(name As String) As String
        Return If(page.Request.Unvalidated.Form(name), "").Trim()
    End Function
    Friend Shared Function Num(value As String) As Integer
        Dim n As Integer
        Return If(Integer.TryParse(value, n) AndAlso n > 0, n, 0)
    End Function
    Private Shared Function E(value As Object) As String
        Return HttpUtility.HtmlEncode(Convert.ToString(value))
    End Function
    Private Function A(query As String, label As String, Optional css As String = "btn btn-label-secondary") As String
        Return "<a class='" & css & "' href='" & E(route & query) & "'>" & E(label) & "</a>"
    End Function
    Private Shared Function Hidden(name As String, value As Object) As String
        Return "<input type='hidden' name='" & name & "' value='" & E(value) & "'>"
    End Function
    Private Shared Function StartSelect(id As String, label As String, Optional required As Boolean = True) As String
        Return "<label class='form-label' for='" & id & "'>" & E(label) & "</label><select class='form-select' id='" & id & "' name='" & id & "'" &
            If(required, " data-feedback-required='1'", "") & ">"
    End Function
    Private Shared Function Opt(id As Object, title As Object, selected As Object, Optional metadata As String = "") As String
        Return "<option value='" & E(id) & "'" & metadata & If(Convert.ToString(id) = Convert.ToString(selected), " selected", "") & ">" & E(title) & "</option>"
    End Function
    Private Shared Function Input(id As String, label As String, value As String, limit As Integer, Optional direction As String = "auto") As String
        Return "<label class='form-label' for='" & id & "'>" & E(label) & "</label><input class='form-control' dir='" & direction & "' id='" & id & "' name='" & id &
            "' maxlength='" & limit & "' value='" & E(value) & "' data-feedback-required='1'>"
    End Function
    Private Shared Function Area(id As String, label As String, value As String, Optional required As Boolean = False) As String
        Return "<label class='form-label' for='" & id & "'>" & E(label) & "</label><textarea class='form-control' dir='auto' rows='5' maxlength='10000' id='" & id &
            "' name='" & id & "'" & If(required, " data-feedback-required='1'", "") & ">" & E(value) & "</textarea>"
    End Function
    Private Shared Function Button(action As String, label As String, Optional css As String = "btn btn-primary", Optional meta As String = "") As String
        Return "<button type='submit' class='" & css & "' name='supportAction' value='" & action & "'" & meta & ">" & E(label) & "</button>"
    End Function
    Private Shared Function Stamp(value As Object) As String
        Return E(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(CDate(value), DateTimeKind.Utc), TimeZoneInfo.FindSystemTimeZoneById("Jordan Standard Time")).ToString("yyyy/MM/dd HH:mm"))
    End Function
    Private Shared Function Badge(value As Object) As String
        Dim state = CInt(value)
        Return "<span class='badge bg-label-" & If(state = 1, "warning", If(state = 2, "success", "secondary")) & "'>" &
            If(state = 1, "جديد", If(state = 2, "تم الرد", "مغلق")) & "</span>"
    End Function
End Class

Public NotInheritable Class SupportAttachment
    Implements IHttpHandler, IReadOnlySessionState

    Public ReadOnly Property IsReusable As Boolean Implements IHttpHandler.IsReusable
        Get
            Return True
        End Get
    End Property

    Public Sub ProcessRequest(context As HttpContext) Implements IHttpHandler.ProcessRequest
        Dim response = context.Response
        response.Cache.SetNoStore()
        response.AddHeader("X-Content-Type-Options", "nosniff")
        Try
            If context.Request.HttpMethod <> "GET" Then Throw New HttpException(405, "استخدم GET.")
            Dim id = SupportDeskScreen.Num(context.Request.QueryString("id"))
            If id = 0 Then Throw New HttpException(404, "المرفق غير متاح.")
            Dim actor = SupportDeskData.Current(), rows = SupportDeskData.Attachments(actor, 0, id)
            If rows.Rows.Count <> 1 Then Throw New HttpException(404, "المرفق غير متاح.")
            Dim row = rows.Rows(0), physical = FileManagerStorage.PhysicalPath(FileManagerStorage.Feedback, CStr(row("StoragePath")))
            If Not File.Exists(physical) Then Throw New HttpException(404, "المرفق غير متاح.")
            SupportDeskData.RecordAccess(actor, CInt(row("RequestID")), 5)
            response.ContentType = "application/octet-stream"
            response.AddHeader("Content-Disposition", "attachment; filename*=UTF-8''" & Uri.EscapeDataString(CStr(row("DisplayName"))))
            response.TransmitFile(physical)
        Catch ex As HttpException
            response.StatusCode = ex.GetHttpCode()
            response.TrySkipIisCustomErrors = True
        End Try
    End Sub
End Class
