Imports System.Web
Imports System.Web.Script.Serialization
Imports System.IO

Public Class HRWorkflowAjax
    Inherits PageBase
    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        Response.ContentType = "application/json; charset=utf-8"
        Response.Cache.SetCacheability(HttpCacheability.NoCache) : Response.Cache.SetNoStore()
        Response.AddHeader("X-Content-Type-Options", "nosniff")
        Dim serializer As New JavaScriptSerializer With {.MaxJsonLength = 500000}
        Try
            If SessionManager.GetInstance.Users Is Nothing Then Throw New HttpException(401, "يلزم تسجيل الدخول.")
            If Request.HttpMethod <> "POST" Then Throw New HttpException(405, "طلب غير مسموح.")
            Dim token = TryCast(Session("HRWorkflowCSRF"), String)
            If String.IsNullOrEmpty(token) OrElse Request.Headers("X-HR-CSRF") <> token Then Throw New HttpException(403, "انتهت صلاحية النموذج؛ أعد تحميل الصفحة.")
            If Request.ContentLength > 250000 OrElse Not Request.ContentType.StartsWith("application/json", StringComparison.OrdinalIgnoreCase) Then Throw New ArgumentException("بيانات الطلب غير صحيحة.")
            Dim raw As String
            Using reader As New StreamReader(Request.InputStream)
                raw = reader.ReadToEnd()
            End Using
            If raw.Length > 250000 Then Throw New ArgumentException("بيانات الطلب كبيرة جدًا.")
            Dim model = serializer.Deserialize(Of HRWorkflowModel)(raw)
            Response.Write(serializer.Serialize(HRWorkflowData.Save(SessionManager.GetInstance.Users.UserID, model, Request.QueryString("preview") = "1")))
        Catch ex As Exception
            Dim http = TryCast(ex, HttpException)
            Response.StatusCode = If(http IsNot Nothing, http.GetHttpCode(), If(TypeOf ex Is ArgumentException, 422, 500))
            Response.TrySkipIisCustomErrors = True
            Response.Write(serializer.Serialize(New With {.message = If(http IsNot Nothing OrElse TypeOf ex Is ArgumentException, ex.Message, "تعذر حفظ المسار. حاول مجددًا.")}))
            If Response.StatusCode = 500 Then System.Diagnostics.Trace.TraceError("HR workflow save: {0}", ex.GetType().Name)
        End Try
        Context.ApplicationInstance.CompleteRequest()
    End Sub
End Class
