Imports System.IO
Imports System.IO.Compression
Imports System.Web
Imports System.Xml.Linq

Friend NotInheritable Class SupportAttachmentUpload
    Private Const MaxFileBytes As Integer = 10 * 1024 * 1024
    Friend Shared Function Save(posted As IList(Of HttpPostedFile), staged As List(Of String)) As XElement
        Dim files As New XElement("files")
        Dim active = posted.Where(Function(file) file IsNot Nothing AndAlso (file.ContentLength > 0 OrElse Not String.IsNullOrWhiteSpace(file.FileName))).ToArray()
        If active.Length > 5 Then Throw New ArgumentException("الحد الأقصى خمسة مرفقات.")
        For Each file In active
            If file.ContentLength <= 0 OrElse file.ContentLength > MaxFileBytes Then Throw New ArgumentException("الحد الأعلى لحجم الملف 10 ميجابايت.")
            Using stream As New MemoryStream()
                file.InputStream.CopyTo(stream)
                SaveFileBytes(file.FileName, stream.ToArray(), files, staged)
            End Using
        Next
        Return files
    End Function
    Private Shared Sub SaveFileBytes(originalName As String, bytes As Byte(), files As XElement, saved As List(Of String))
        If bytes Is Nothing OrElse bytes.Length=0 OrElse bytes.Length>MaxFileBytes Then Throw New ArgumentException("حجم المرفق غير صحيح؛ الحد الأعلى 10 ميجابايت.")
        Dim extension = Path.GetExtension(originalName).ToLowerInvariant()
        Dim types As New Dictionary(Of String, String) From {{".pdf", "application/pdf"}, {".doc", "application/msword"}, {".docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document"}, {".xls", "application/vnd.ms-excel"}, {".xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"}, {".jpg", "image/jpeg"}, {".jpeg", "image/jpeg"}, {".png", "image/png"}, {".gif", "image/gif"}}
        If Not types.ContainsKey(extension) Then Throw New ArgumentException("الملفات المسموحة: PDF وWord وExcel والصور JPG وPNG وGIF.")
        If types(extension).StartsWith("image/") Then
            Using input As New MemoryStream(bytes)
                Using source = System.Drawing.Image.FromStream(input, True, True)
                    If CLng(source.Width) * source.Height > 20000000 Then Throw New ArgumentException("أبعاد الصورة كبيرة جدًا.")
                    Using clean As New System.Drawing.Bitmap(source.Width, source.Height)
                        Using graphics = System.Drawing.Graphics.FromImage(clean)
                            graphics.DrawImage(source, 0, 0, source.Width, source.Height)
                        End Using
                        Using output As New MemoryStream()
                            clean.Save(output, System.Drawing.Imaging.ImageFormat.Png) : bytes = output.ToArray()
                        End Using
                    End Using
                End Using
            End Using
            extension = ".png"
        ElseIf extension = ".pdf" Then
            If bytes.Length < 5 OrElse System.Text.Encoding.ASCII.GetString(bytes, 0, 5) <> "%PDF-" Then Throw New ArgumentException("ملف PDF غير صالح.")
        ElseIf extension = ".docx" OrElse extension = ".xlsx" Then
            Using stream As New MemoryStream(bytes), archive As New ZipArchive(stream, ZipArchiveMode.Read)
                Dim entry = If(extension = ".docx", "word/document.xml", "xl/workbook.xml")
                If archive.GetEntry(entry) Is Nothing OrElse archive.GetEntry("[Content_Types].xml") Is Nothing Then Throw New ArgumentException("ملف Office غير صالح.")
                If archive.Entries.Any(Function(item) item.FullName.EndsWith("vbaProject.bin", StringComparison.OrdinalIgnoreCase)) Then Throw New ArgumentException("ملفات Office التي تحتوي على وحدات ماكرو غير مسموحة.")
            End Using
        Else
            Dim signature As Byte() = {&HD0, &HCF, &H11, &HE0, &HA1, &HB1, &H1A, &HE1}
            If bytes.Length < 8 OrElse Not bytes.Take(8).SequenceEqual(signature) Then Throw New ArgumentException("ملف Office غير صالح.")
        End If
        If bytes.Length > MaxFileBytes Then Throw New ArgumentException("حجم الصورة بعد المعالجة يتجاوز 10 ميجابايت.")
        Dim fileName = FileManagerStorage.CreatePath(FileManagerStorage.Feedback, extension)
        Using source As New MemoryStream(bytes, False)
            FileManagerStorage.Save(FileManagerStorage.Feedback, fileName, source, saved)
        End Using
        files.Add(New XElement("file", New XAttribute("name", fileName), New XAttribute("type", extension.TrimStart("."c)), New XAttribute("original", Path.GetFileName(originalName).Substring(0, Math.Min(255, Path.GetFileName(originalName).Length))), New XAttribute("size", bytes.LongLength)))
    End Sub
End Class
