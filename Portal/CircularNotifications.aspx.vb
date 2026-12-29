Imports System.Data
Imports System.Web
Imports System.Data.SqlClient
Imports System.Web.Script.Serialization
Public Class CircularNotifications
 Inherits System.Web.UI.Page
 Protected Overrides Sub OnLoad(e As EventArgs)
  MyBase.OnLoad(e) : Response.ContentType="application/json; charset=utf-8" : Response.Cache.SetNoStore() : Response.AddHeader("X-Content-Type-Options","nosniff")
  Try
   If Request.HttpMethod<>"GET" Then Throw New HttpException(405,"استخدم GET.")
   Dim customer=CustomerPortalData.Current IsNot Nothing, rows As DataTable
   If customer Then
    rows=CustomerPortalData.CustomerQuery("dbo.Customer_CircularNotifications")
   Else
    If SessionManager.GetInstance.Users Is Nothing Then Throw New HttpException(401,"سجّل الدخول مجددًا.")
    rows=CircularsData.Query("dbo.Circular_Notifications",CircularsData.P("@Actor",SqlDbType.Int,SessionManager.GetInstance.Users.UserID)).Tables(0)
   End If
   Dim feedback = SupportDeskData.Notices(SupportDeskData.Current())
   Dim correspondence As New DataTable(),unreadCorrespondence As Integer=0
   If Not customer AndAlso FeedbackInstalled("dbo.Correspondence_PortalNotices") Then correspondence=CorrespondenceData.Query("dbo.Correspondence_PortalNotices",CorrespondenceData.P("@Actor",SqlDbType.Int,SessionManager.GetInstance.Users.UserID))
   If Not customer Then
    Using db As New Prosto_ERP_ClassLibrary.Prosto_ERP_DataClassesDataContext()
     unreadCorrespondence=CInt(db.Select_Correspondence_UnreadCount(SessionManager.GetInstance.Users.UserID).First().UnreadThreads)
    End Using
   End If
   Dim hr As New DataTable()
   If Not customer Then hr=HRRequestData.Notices(SessionManager.GetInstance.Users.UserID)
   Dim guideNotes As New DataTable()
   If SystemGuideNotes.IsAdmin() AndAlso FeedbackInstalled("dbo.SystemGuide_NoteList") Then
    guideNotes=InformationPagesData.Query("dbo.SystemGuide_NoteList",InformationPagesData.P("@Actor",SqlDbType.Int,SessionManager.GetInstance.Users.UserID))
   End If
   Response.Write((New JavaScriptSerializer()).Serialize(New With {.guideNotes=ContentManagementData.Records(guideNotes),.hr=ContentManagementData.Records(hr),.customer=customer,.rows=ContentManagementData.Records(rows),.feedback=ContentManagementData.Records(feedback),.correspondence=ContentManagementData.Records(correspondence),.unreadCorrespondence=unreadCorrespondence}))
  Catch ex As Exception
   Dim http=TryCast(ex,HttpException),sql=TryCast(ex,SqlException)
   Response.StatusCode=If(http IsNot Nothing,http.GetHttpCode(),If(sql IsNot Nothing AndAlso sql.Number=51911,401,If(sql IsNot Nothing AndAlso (sql.Number=51500 OrElse sql.Number=51801),403,500))) : Response.TrySkipIisCustomErrors=True
   Response.Write("{""rows"":[]}")
  End Try
  Context.ApplicationInstance.CompleteRequest()
 End Sub
 Private Shared Function FeedbackInstalled(procedure As String) As Boolean
  Using cn As New SqlConnection(Global.System.Configuration.ConfigurationManager.ConnectionStrings("Prosto_ERP_ConnectionConnection").ConnectionString),cmd As New SqlCommand("SELECT CASE WHEN OBJECT_ID(@Procedure,'P') IS NULL THEN 0 ELSE 1 END",cn)
   cmd.Parameters.AddWithValue("@Procedure",procedure) : cn.Open() : Return CInt(cmd.ExecuteScalar())=1
  End Using
 End Function
 Protected Overrides Sub Render(writer As System.Web.UI.HtmlTextWriter)
 End Sub
End Class
