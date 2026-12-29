Imports System.Data
Imports System.IO
Imports System.Web
Imports System.Web.SessionState

Public NotInheritable Class NewsInlineImage
    Implements IHttpHandler, IReadOnlySessionState

    Friend Shared Function Url(relativePath As String) As String
        Return VirtualPathUtility.ToAbsolute("~/NewsInlineImage.ashx") & "?path=" & relativePath
    End Function

    ' Resolve links saved by older builds. New editor content is stored directly in the rich text.
    Friend Shared Function RenderDetails(details As String, id As Integer) As String
        If details.IndexOf("NewsInlineImage.ashx?path=", StringComparison.Ordinal) < 0 Then Return NewsData.CleanDetails(details)
        Return InformationPagesData.CleanGuideHtml(details, Function(source) ForReader(source, id))
    End Function

    Private Shared Function ForReader(source As String, id As Integer) As String
        Dim prefix = VirtualPathUtility.ToAbsolute("~/NewsInlineImage.ashx") & "?path="
        If source.StartsWith(prefix, StringComparison.Ordinal) Then
            Dim relativePath = source.Substring(prefix.Length)
            If FileManagerStorage.IsPath(FileManagerStorage.NewsContent, relativePath) Then
                Return source & "&id=" & id.ToString(Global.System.Globalization.CultureInfo.InvariantCulture)
            End If
        End If
        Return source
    End Function

    Public ReadOnly Property IsReusable As Boolean Implements IHttpHandler.IsReusable
        Get
            Return True
        End Get
    End Property

    Public Sub ProcessRequest(context As HttpContext) Implements IHttpHandler.ProcessRequest
        Dim request = context.Request, response = context.Response
        response.Cache.SetNoStore()
        response.AddHeader("X-Content-Type-Options", "nosniff")
        Try
            If request.HttpMethod <> "GET" AndAlso request.HttpMethod <> "HEAD" Then Throw New HttpException(405, "طلب غير مسموح.")
            Dim relativePath = request.QueryString("path")
            Dim filePath = FileManagerStorage.PhysicalPath(FileManagerStorage.NewsContent, relativePath)
            Dim customer = CustomerPortalData.Current, user = SessionManager.GetInstance.Users
            If customer Is Nothing AndAlso user IsNot Nothing AndAlso user.UserType = 1 Then
                ContentManagementData.RequireAdmin(user.UserID)
            Else
                Dim id As Integer
                If Not Integer.TryParse(request.QueryString("id"), id) OrElse id <= 0 OrElse
                    (customer Is Nothing AndAlso (user Is Nothing OrElse user.UserType = 7)) Then Throw Missing()
                Dim marker = "src=""" & Url(relativePath) & """"
                If Not ContentManagementData.CanReadNewsImage(id, marker, If(user Is Nothing, 0, user.UserID), customer) Then Throw Missing()
            End If

            Dim info As New FileInfo(filePath)
            If Not info.Exists Then Throw Missing()
            Select Case info.Extension
                Case ".jpg" : response.ContentType = "image/jpeg"
                Case ".png" : response.ContentType = "image/png"
                Case ".gif" : response.ContentType = "image/gif"
                Case ".webp" : response.ContentType = "image/webp"
                Case Else : Throw Missing()
            End Select
            response.AddHeader("Content-Length", info.Length.ToString(Global.System.Globalization.CultureInfo.InvariantCulture))
            If request.HttpMethod = "GET" Then response.TransmitFile(filePath)
        Catch ex As HttpException
            response.StatusCode = ex.GetHttpCode()
            response.TrySkipIisCustomErrors = True
        Catch ex As System.Data.SqlClient.SqlException
            response.StatusCode = If({51704, 51911, 51912, 51950}.Contains(ex.Number), 404, 500)
            response.TrySkipIisCustomErrors = True
        End Try
    End Sub

    Private Shared Function Missing() As HttpException
        Return New HttpException(404, "الصورة غير متاحة.")
    End Function
End Class
