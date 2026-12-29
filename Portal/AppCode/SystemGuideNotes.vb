Imports System.Data
Imports System.Data.SqlClient
Imports System.Linq
Imports System.Collections.Generic
Imports System.Web
Imports System.Web.Script.Serialization
Imports System.Web.UI

Public Class SystemGuideNotesPanel
    Inherits UserControl

    Protected ReadOnly Property AdminMode As Boolean
        Get
            Return SystemGuideNotes.IsAdmin()
        End Get
    End Property

    Protected ReadOnly Property NotesToken As String
        Get
            Return SystemGuideNotes.Token()
        End Get
    End Property

    Protected ReadOnly Property NotesEndpoint As String
        Get
            Return If(TypeOf Page Is SystemGuideLibraryPage, Request.Path & "?guideNotes=1", "/Modules/SystemGuides/Notes.aspx")
        End Get
    End Property
End Class

Public Class SystemGuideNotesPage
    Inherits Page
    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        If Not SystemGuideNotes.IsAdmin() Then Throw New HttpException(403, "غير مسموح.")
        SystemGuideNotes.Process(Context)
    End Sub
    Protected Overrides Sub Render(writer As HtmlTextWriter)
    End Sub
End Class

Public NotInheritable Class SystemGuideNotes
    Public Shared Function IsAdmin() As Boolean
        Dim employee = SessionManager.GetInstance.Users
        Return CustomerPortalData.Current Is Nothing AndAlso employee IsNot Nothing AndAlso employee.UserType = 1
    End Function

    Public Shared Function Token() As String
        Dim session = HttpContext.Current.Session
        If session("GuideNotesToken") Is Nothing Then session("GuideNotesToken") = Guid.NewGuid().ToString("N")
        Return CStr(session("GuideNotesToken"))
    End Function

    Public Shared Function CountFor(kind As String, id As Object) As Integer
        If Not IsAdmin() Then Return 0
        Dim context = HttpContext.Current
        Dim counts = TryCast(context.Items("GuideNoteCounts"), DataTable)
        If counts Is Nothing Then
            counts = InformationPagesData.Query("dbo.SystemGuide_NoteCounts", InformationPagesData.P("@Actor", SqlDbType.Int, SessionManager.GetInstance.Users.UserID))
            context.Items("GuideNoteCounts") = counts
        End If
        For Each row As DataRow In counts.Rows
            If CStr(row("Kind")) = kind AndAlso CInt(row("TargetID")) = CInt(id) Then Return CInt(row("NoteCount"))
        Next
        Return 0
    End Function

    Public Shared Sub Process(context As HttpContext)
        Dim request = context.Request, response = context.Response
        response.ContentType = "application/json; charset=utf-8"
        response.Cache.SetNoStore()
        response.AddHeader("X-Content-Type-Options", "nosniff")
        Try
            Dim admin = IsAdmin()
            If request.HttpMethod <> "GET" AndAlso request.HttpMethod <> "POST" Then Throw New HttpException(405, "طريقة الطلب غير مدعومة.")
            Dim kind = If(request("kind"), "")
            If Not {"category", "section", "guide"}.Contains(kind) Then Throw New HttpException(400, "العنصر غير صحيح.")
            Dim target As Integer
            If Not Integer.TryParse(request("target"), target) OrElse target <= 0 Then Throw New HttpException(400, "العنصر غير صحيح.")
            If request.HttpMethod = "POST" Then
                If Not String.Equals(request.Headers("X-Guide-Notes-Token"), TryCast(context.Session("GuideNotesToken"), String), StringComparison.Ordinal) OrElse context.Session("GuideNotesToken") Is Nothing Then Throw New HttpException(403, "حدّث الصفحة وأعد المحاولة.")
                If admin Then
                    Dim id As Integer, state As Byte
                    If Not Integer.TryParse(request.Form("id"), id) OrElse Not Byte.TryParse(request.Form("state"), state) Then Throw New HttpException(400, "الإجراء غير صحيح.")
                    ' Bind the action to the same target displayed in the modal.
                    Dim rows = InformationPagesData.Query("dbo.SystemGuide_NoteList", ActorParameter(), InformationPagesData.P("@Kind", SqlDbType.VarChar, kind), InformationPagesData.P("@TargetID", SqlDbType.Int, target))
                    If Not rows.AsEnumerable().Any(Function(row) CInt(row("ID")) = id) Then Throw New HttpException(404, "الملاحظة غير متاحة.")
                    InformationPagesData.Query("dbo.SystemGuide_NoteAction", ActorParameter(), InformationPagesData.P("@ID", SqlDbType.Int, id), InformationPagesData.P("@State", SqlDbType.TinyInt, state))
                Else
                    ' Notes are plain text, rendered with textContent in the client.
                    Dim body = If(request.Unvalidated.Form("body"), "").Trim(), requestId As Guid
                    If body.Length = 0 OrElse body.Length > 2000 OrElse Not Guid.TryParse(request.Form("requestId"), requestId) Then Throw New HttpException(400, "أدخل ملاحظة لا تتجاوز 2000 حرف.")
                    Dim parameters As New List(Of SqlParameter) From {
                        InformationPagesData.P("@Kind", SqlDbType.VarChar, kind), InformationPagesData.P("@TargetID", SqlDbType.Int, target),
                        InformationPagesData.P("@Body", SqlDbType.NVarChar, body, 2000), InformationPagesData.P("@RequestID", SqlDbType.UniqueIdentifier, requestId)}
                    If CustomerPortalData.Current IsNot Nothing Then
                        CustomerPortalData.CustomerQuery("dbo.SystemGuide_NoteCreate", parameters.ToArray())
                    Else
                        Dim employee = SessionManager.GetInstance.Users
                        If employee Is Nothing Then Throw New HttpException(401, "سجّل الدخول مجددًا.")
                        parameters.Add(ActorParameter())
                        InformationPagesData.Query("dbo.SystemGuide_NoteCreate", parameters.ToArray())
                    End If
                End If
            ElseIf Not admin Then
                Throw New HttpException(403, "غير مسموح.")
            End If
            Dim result As Object = New With {.ok = True}
            If admin Then
                Dim rows = InformationPagesData.Query("dbo.SystemGuide_NoteList", ActorParameter(), InformationPagesData.P("@Kind", SqlDbType.VarChar, kind), InformationPagesData.P("@TargetID", SqlDbType.Int, target))
                Dim counts = InformationPagesData.Query("dbo.SystemGuide_NoteCounts", ActorParameter())
                result = New With {.ok = True, .rows = ContentManagementData.Records(rows), .counts = ContentManagementData.Records(counts)}
            End If
            response.Write((New JavaScriptSerializer()).Serialize(result))
        Catch ex As Exception
            Dim sql = TryCast(ex, SqlException), http = TryCast(ex, HttpException)
            response.StatusCode = If(http IsNot Nothing, http.GetHttpCode(), If(sql IsNot Nothing AndAlso {51604, 51911}.Contains(sql.Number), 403, 500))
            response.TrySkipIisCustomErrors = True
            Dim message = If(http IsNot Nothing, http.Message, If(response.StatusCode = 403, "العنصر غير متاح لحسابك.", "تعذر تنفيذ العملية. أعد المحاولة."))
            response.Write((New JavaScriptSerializer()).Serialize(New With {.ok = False, .message = message}))
        End Try
        context.ApplicationInstance.CompleteRequest()
    End Sub

    Private Shared Function ActorParameter() As SqlParameter
        Return InformationPagesData.P("@Actor", SqlDbType.Int, SessionManager.GetInstance.Users.UserID)
    End Function
End Class
