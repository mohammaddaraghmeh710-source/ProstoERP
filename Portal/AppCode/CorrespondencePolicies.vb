Imports System.Data
Imports System.Linq
Imports System.Web
Imports System.Web.Script.Serialization
Imports System.Web.SessionState

Public Class CorrespondencePolicies
    Inherits PageBase
    Protected Property Allowed As Boolean
    Protected Overrides Sub OnInit(e As EventArgs)
        MyBase.OnInit(e)
        If SessionManager.GetInstance.Users Is Nothing Then Response.Redirect("/Login.aspx") : Return
        Response.Cache.SetNoStore()
        Try
            ContentManagementData.RequireAdmin(SessionManager.GetInstance.Users.UserID)
            Allowed = True
        Catch ex As HttpException When ex.GetHttpCode() = 403
            Response.StatusCode = 403
            Response.TrySkipIisCustomErrors = True
            Return
        End Try
        If Session("CorrespondencePolicyToken") Is Nothing Then Session("CorrespondencePolicyToken") = Guid.NewGuid().ToString("N")
    End Sub
End Class

Public Class CorrespondencePolicyHandler
    Implements IHttpHandler, IRequiresSessionState

    Public ReadOnly Property IsReusable As Boolean Implements IHttpHandler.IsReusable
        Get
            Return False
        End Get
    End Property

    Public Sub ProcessRequest(ctx As HttpContext) Implements IHttpHandler.ProcessRequest
        Dim req = ctx.Request, res = ctx.Response
        res.Cache.SetNoStore()
        res.ContentType = "application/json"
        res.TrySkipIisCustomErrors = True
        Dim serializer As New JavaScriptSerializer With {.MaxJsonLength = 8388608}
        Try
            Dim user = SessionManager.GetInstance.Users
            Dim token = TryCast(ctx.Session("CorrespondencePolicyToken"), String)
            If user Is Nothing OrElse req.HttpMethod <> "POST" OrElse String.IsNullOrEmpty(token) OrElse token <> req.Headers("X-Policy-Token") Then Throw New HttpException(403, "غير مسموح")
            ContentManagementData.RequireAdmin(user.UserID)
            Dim command = req.Form("op")
            If Not {"brands","defaults","load","people","preview","save","copy","reset","audit"}.Contains(command) Then Throw New ArgumentException()
            Dim brand, revision, source As Integer
            Integer.TryParse(req.Form("brand"), brand)
            Integer.TryParse(req.Form("revision"), revision)
            Integer.TryParse(req.Form("source"), source)
            Dim config = req.Form("config")
            If command = "save" OrElse command = "preview" OrElse command = "copy" Then
                If String.IsNullOrEmpty(config) OrElse config.Length > 4096 Then Throw New ArgumentException()
                Dim draft = serializer.Deserialize(Of PolicyDraft)(config)
                If draft.roles Is Nothing OrElse draft.roles.Length <> 5 OrElse draft.notices < 0 OrElse draft.notices > 1023 Then Throw New ArgumentException()
                For Each role In draft.roles
                    If role.scopes Is Nothing OrElse role.scopes.Length <> 6 OrElse role.scopes.Any(Function(n) n < 0 OrElse n > 5) OrElse role.flags < 0 OrElse role.flags > 255 OrElse role.id < 2 OrElse role.id > 6 Then Throw New ArgumentException()
                    If command <> "preview" AndAlso (role.flags And 1) = 1 AndAlso Not role.scopes.Any(Function(n) n > 0) Then Throw New ArgumentException()
                Next
                If draft.roles.Select(Function(r) r.id).Distinct().Count() <> 5 Then Throw New ArgumentException()
                config = serializer.Serialize(draft)
            Else
                config = Nothing
            End If
            Dim rows = CorrespondenceData.Query("dbo.Correspondence_Policies",
                CorrespondenceData.P("@Actor", SqlDbType.Int, user.UserID),
                CorrespondenceData.P("@Operation", SqlDbType.VarChar, command, 12),
                CorrespondenceData.P("@Brand", SqlDbType.Int, brand),
                CorrespondenceData.P("@Source", SqlDbType.Int, source),
                CorrespondenceData.P("@Revision", SqlDbType.Int, revision),
                CorrespondenceData.P("@Config", SqlDbType.NVarChar, config, -1))
            res.Write(serializer.Serialize(ContentManagementData.Records(rows)))
        Catch ex As Exception
            res.StatusCode = If(TypeOf ex Is HttpException, 403, 400)
            Dim msg = "تعذر إتمام العملية. راجع الصلاحيات وحدّث الصفحة عند انتهاء الجلسة."
            If TypeOf ex Is SqlClient.SqlException AndAlso DirectCast(ex, SqlClient.SqlException).Number = 51400 Then msg = ex.Message
            System.Diagnostics.Trace.TraceError("Correspondence policy: {0}", ex)
            res.Write(serializer.Serialize(New With {.message=msg}))
        End Try
    End Sub

    Public Class PolicyDraft
        Public Property roles As RolePolicy()
        Public Property notices As Integer
    End Class
    Public Class RolePolicy
        Public Property id As Integer
        Public Property flags As Integer
        Public Property scopes As Integer()
    End Class
End Class
