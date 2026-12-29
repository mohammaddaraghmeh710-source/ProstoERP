Imports System.Web
Imports System.Web.Script.Serialization
Imports System.IO
Imports System.Linq
Imports System.Security.Cryptography

Public Class HRRequestAjax
    Inherits PageBase
    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        Response.ContentType = "application/json; charset=utf-8" : Response.Cache.SetNoStore()
        Response.AddHeader("X-Content-Type-Options", "nosniff")
        Dim serializer As New JavaScriptSerializer With {.MaxJsonLength = 500000}, staged As New Collections.Generic.List(Of HRRequestFile), committed As Boolean = False
        Try
            If SessionManager.GetInstance.Users Is Nothing Then Throw New HttpException(401, "سجّل الدخول مجددًا.")
            If Request.HttpMethod <> "POST" Then Throw New HttpException(405, "استخدم POST.")
            Dim token = TryCast(Session("HRRequestCSRF"), String)
            If String.IsNullOrEmpty(token) OrElse Request.Headers("X-HR-Request-CSRF") <> token Then Throw New HttpException(403, "انتهت صلاحية النموذج؛ أعد تحميل الصفحة.")
            If Request.ContentLength > 11534336 Then Throw New ArgumentException("المرفقات تتجاوز الحجم المسموح.")
            Dim raw = Request.Form("payload")
            If String.IsNullOrEmpty(raw) OrElse raw.Length > 50000 Then Throw New ArgumentException("بيانات الطلب غير صحيحة.")
            Dim actor = SessionManager.GetInstance.Users.UserID, action = Request.QueryString("action"), result As Object
            Dim fields = serializer.Deserialize(Of Collections.Generic.Dictionary(Of String, Object))(raw)
            Select Case action
                Case "submit"
                    If Request.Files.Count > 5 Then Throw New ArgumentException("يسمح بخمسة مرفقات فقط.")
                    For index As Integer = 0 To Request.Files.Count - 1
                        staged.Add(Stage(Request.Files(index)))
                    Next
                    Dim id = HRRequestData.Submit(actor, serializer.Deserialize(Of HRRequestInput)(raw), staged, committed)
                    result = New With {.id = id}
                Case "list"
                    result = HRRequestData.Listing(actor, Convert.ToString(fields("kind")), Convert.ToBoolean(fields("queue")), Convert.ToInt32(fields("page")), Convert.ToString(fields("search")), Convert.ToString(fields("status")), Convert.ToString(fields("from")), Convert.ToString(fields("to")))
                Case "detail"
                    result = HRRequestData.Detail(actor, Convert.ToInt32(fields("id")))
                Case "decide"
                    HRRequestData.Decide(actor, Convert.ToInt32(fields("id")), Convert.ToInt32(fields("version")), Convert.ToString(fields("decision")), Convert.ToString(fields("comment")))
                    result = New With {.saved = True}
                Case Else
                    Throw New HttpException(400, "طلب غير صحيح.")
            End Select
            Response.Write(serializer.Serialize(result))
        Catch ex As Exception
            Dim http = TryCast(ex, HttpException)
            Response.StatusCode = If(http IsNot Nothing, http.GetHttpCode(), If(TypeOf ex Is ArgumentException OrElse TypeOf ex Is FormatException OrElse TypeOf ex Is Collections.Generic.KeyNotFoundException, 422, 500))
            Response.TrySkipIisCustomErrors = True
            Response.Write(serializer.Serialize(New With {.message = If(http IsNot Nothing OrElse TypeOf ex Is ArgumentException, ex.Message, "تعذر تنفيذ العملية؛ حدّث البيانات وحاول مجددًا.")}))
            If Response.StatusCode = 500 Then System.Diagnostics.Trace.TraceError("HR request: {0}", ex.GetType().Name)
        Finally
            If Not committed Then
                For Each file In staged
                    Try
                        System.IO.File.Delete(Server.MapPath("~/FileManager/HRRequests/" & file.storedName))
                    Catch ex As IOException
                        System.Diagnostics.Trace.TraceError("HR request staged file cleanup failed.")
                    End Try
                Next
            End If
        End Try
        Context.ApplicationInstance.CompleteRequest()
    End Sub
    Private Function Stage(upload As HttpPostedFile) As HRRequestFile
        If upload Is Nothing OrElse upload.ContentLength <= 0 OrElse upload.ContentLength > 5242880 Then Throw New ArgumentException("كل مرفق يجب أن يكون ملفًا صالحًا لا يتجاوز 5 ميجابايت.")
        Dim extension = Path.GetExtension(upload.FileName).ToLowerInvariant(), bytes As Byte(), mime As String
        Using stream As New MemoryStream()
            upload.InputStream.CopyTo(stream) : bytes = stream.ToArray()
        End Using
        If extension = ".pdf" Then
            If bytes.Length < 8 OrElse Text.Encoding.ASCII.GetString(bytes, 0, 5) <> "%PDF-" Then Throw New ArgumentException("ملف PDF غير صحيح.")
            mime = "application/pdf"
        ElseIf {".png", ".jpg", ".jpeg"}.Contains(extension) Then
            Try
                Using stream As New MemoryStream(bytes), image = Drawing.Image.FromStream(stream, True, True)
                    If image.Width > 8000 OrElse image.Height > 8000 OrElse CLng(image.Width) * image.Height > 24000000 Then Throw New ArgumentException("أبعاد الصورة كبيرة جدًا.")
                    Using clean As New Drawing.Bitmap(image.Width, image.Height), graphics = Drawing.Graphics.FromImage(clean), output As New MemoryStream()
                        graphics.DrawImage(image, 0, 0, image.Width, image.Height) : clean.Save(output, Drawing.Imaging.ImageFormat.Png) : bytes = output.ToArray()
                    End Using
                End Using
            Catch ex As ArgumentException
                Throw New ArgumentException("الصورة غير صحيحة.")
            End Try
            extension = ".png" : mime = "image/png"
        Else
            Throw New ArgumentException("يسمح بملفات PDF وصور PNG وJPEG فقط.")
        End If
        If bytes.Length > 5242880 Then Throw New ArgumentException("حجم المرفق كبير بعد المعالجة.")
        Dim record As New HRRequestFile With {.originalName = Path.GetFileName(upload.FileName), .storedName = Guid.NewGuid().ToString("N") & extension, .mime = mime, .length = bytes.Length}
        If record.originalName.Length > 200 Then Throw New ArgumentException("اسم المرفق طويل.")
        Using sha = SHA256.Create()
            record.hash = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant()
        End Using
        Dim folder = Server.MapPath("~/FileManager/HRRequests/")
        Directory.CreateDirectory(folder)
        System.IO.File.WriteAllBytes(Path.Combine(folder, record.storedName), bytes)
        Return record
    End Function
    Protected Overrides Sub Render(writer As System.Web.UI.HtmlTextWriter)
    End Sub
End Class
