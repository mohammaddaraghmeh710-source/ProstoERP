Imports System.Data
Imports System.IO
Imports System.IO.Compression
Imports System.Linq
Imports System.Text
Imports System.Web
Imports System.Xml
Imports System.Xml.Linq

Public Class CorrespondenceDocxPreview
 Inherits PageBase
 Private Shared ReadOnly W As XNamespace="http://schemas.openxmlformats.org/wordprocessingml/2006/main"
 Private Shared ReadOnly R As XNamespace="http://schemas.openxmlformats.org/officeDocument/2006/relationships"
 Private Shared ReadOnly A As XNamespace="http://schemas.openxmlformats.org/drawingml/2006/main"
 Private archive As ZipArchive
 Private ReadOnly images As New Dictionary(Of String,String)(StringComparer.Ordinal)
 Protected Overrides Sub OnLoad(e As EventArgs)
  MyBase.OnLoad(e)
  Response.Cache.SetNoStore()
  Response.AddHeader("X-Content-Type-Options","nosniff")
  Response.AddHeader("X-Frame-Options","SAMEORIGIN")
  Try
   If Request.HttpMethod<>"GET" Then Throw New HttpException(405,"طلب غير مسموح")
   If SessionManager.GetInstance.Users Is Nothing Then Throw New HttpException(401,"يلزم تسجيل الدخول")
   Dim name=If(Request.QueryString("file"),""),fileID As Guid
   If Path.GetFileName(name)<>name OrElse Not name.EndsWith(".docx",StringComparison.OrdinalIgnoreCase) OrElse Not Guid.TryParse(Path.GetFileNameWithoutExtension(name),fileID) Then Throw New HttpException(404,"المرفق غير متاح")
   Dim rows=CorrespondenceData.Query("dbo.Correspondence_AttachmentAccess",CorrespondenceData.P("@Actor",SqlDbType.Int,SessionManager.GetInstance.Users.UserID),CorrespondenceData.P("@FileName",SqlDbType.NVarChar,name,255))
   If rows.Rows.Count=0 Then Throw New HttpException(404,"المرفق غير متاح")
   Dim file=Server.MapPath("~/FileManager/Correspondence/" & name)
   If Not IO.File.Exists(file) OrElse New FileInfo(file).Length>CorrespondenceData.MaxFileBytes Then Throw New HttpException(404,"المرفق غير متاح")
   If Request.QueryString("download")="1" Then
    Response.ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document"
    Response.AddHeader("Content-Disposition","attachment; filename=""" & name & """")
    Response.BinaryWrite(IO.File.ReadAllBytes(file))
   Else
    Response.ContentType="text/html; charset=utf-8"
    Response.AddHeader("Content-Security-Policy","default-src 'none'; img-src data:; style-src 'unsafe-inline'; base-uri 'none'; form-action 'none'; frame-ancestors 'self'")
    Using input=IO.File.OpenRead(file),zip As New ZipArchive(input,ZipArchiveMode.Read)
     archive=zip
     If zip.Entries.Count>1024 OrElse zip.Entries.Sum(Function(entry) entry.Length)>41943040 Then Throw New ArgumentException("حجم المستند بعد فك الضغط كبير")
     If zip.Entries.Any(Function(entry) entry.FullName.EndsWith("vbaProject.bin",StringComparison.OrdinalIgnoreCase)) Then Throw New ArgumentException("المستند يحتوي على وحدات ماكرو")
     Dim document=ReadXml("word/document.xml",10485760),relations=zip.GetEntry("word/_rels/document.xml.rels")
     If relations IsNot Nothing Then
      For Each relation In ReadXml(relations.FullName,2097152).Root.Elements()
       Dim target=CStr(relation.Attribute("Target")),id=CStr(relation.Attribute("Id"))
       If CStr(relation.Attribute("TargetMode"))<>"External" AndAlso target IsNot Nothing AndAlso target.StartsWith("media/",StringComparison.Ordinal) AndAlso Not target.Contains("..") AndAlso Not String.IsNullOrEmpty(id) Then images(id)="word/" & target
      Next
     End If
     Dim body=document.Root.Element(W+"body")
     If body Is Nothing Then Throw New ArgumentException("مستند Word غير صالح")
     Dim html=String.Concat(body.Elements().Select(Function(node) Block(node)))
     Response.Write("<!doctype html><html lang='ar'><head><meta charset='utf-8'><meta name='viewport' content='width=device-width,initial-scale=1'><title>معاينة Word</title><style>body{margin:0;background:#f3f4f6;color:#263445;font:15px/1.8 Tahoma,Arial,sans-serif}.toolbar{padding:.6rem 1rem;background:white;border-bottom:1px solid #d4d8dd;display:flex;justify-content:space-between;direction:rtl}.toolbar a{color:#5a8dee}main{background:white;max-width:52rem;margin:1rem auto;padding:2rem;overflow-wrap:anywhere;box-sizing:border-box}p{margin:.25rem 0 .75rem}table{border-collapse:collapse;max-width:100%;width:100%}td{border:1px solid #d4d8dd;padding:.4rem;vertical-align:top}img{max-width:100%;height:auto}h1,h2,h3,h4,h5,h6{line-height:1.5} @media(max-width:600px){main{margin:0;padding:1rem}}</style></head><body><div class='toolbar'><strong>Word · معاينة المستند</strong><a href='?download=1&amp;file=" & HttpUtility.UrlEncode(name) & "'>تحميل الملف</a></div><main>" & html & "</main></body></html>")
    End Using
   End If
  Catch ex As Exception
   Response.ClearContent()
   Dim http=TryCast(ex,HttpException)
   Response.StatusCode=If(http IsNot Nothing,http.GetHttpCode(),400)
   Response.TrySkipIisCustomErrors=True
   Response.ContentType="text/plain; charset=utf-8"
   Response.Write("تعذر عرض مستند Word. تحقق من صلاحية الملف أو حمّله من زر التحميل.")
  End Try
  Context.ApplicationInstance.CompleteRequest()
 End Sub
 Private Function ReadXml(name As String,maximum As Long) As XDocument
  Dim entry=archive.GetEntry(name)
  If entry Is Nothing OrElse entry.Length>maximum Then Throw New ArgumentException("مستند غير صالح")
  Using stream=entry.Open(),reader=XmlReader.Create(stream,New XmlReaderSettings With {.DtdProcessing=DtdProcessing.Prohibit,.XmlResolver=Nothing,.MaxCharactersInDocument=maximum})
   Return XDocument.Load(reader)
  End Using
 End Function
 Private Function Block(node As XElement) As String
  If node.Name=W+"p" Then
   Dim props=node.Element(W+"pPr"),style="",tag="p"
   If props IsNot Nothing Then
    Dim heading=props.Element(W+"pStyle"),align=props.Element(W+"jc")
    If heading IsNot Nothing Then
     Dim name=CStr(heading.Attribute(W+"val"))
     If name IsNot Nothing AndAlso System.Text.RegularExpressions.Regex.IsMatch(name,"^Heading[1-6]$",System.Text.RegularExpressions.RegexOptions.IgnoreCase) Then tag="h" & name.Substring(name.Length-1)
    End If
    If props.Element(W+"bidi") IsNot Nothing Then style="direction:rtl;"
    If align IsNot Nothing AndAlso {"left","right","center","both"}.Contains(CStr(align.Attribute(W+"val"))) Then style &= "text-align:" & If(CStr(align.Attribute(W+"val"))="both","justify",CStr(align.Attribute(W+"val"))) & ";"
   End If
   Dim text=String.Concat(node.Elements().Where(Function(child) child.Name<>W+"pPr").Select(Function(child) Inline(child)))
   If props IsNot Nothing AndAlso props.Element(W+"numPr") IsNot Nothing Then text="&#8226; " & text
   Return "<" & tag & " dir='auto' style='" & style & "'>" & If(text="","&nbsp;",text) & "</" & tag & ">"
  End If
  If node.Name=W+"tbl" Then Return "<table><tbody>" & String.Concat(node.Elements(W+"tr").Select(Function(row) "<tr>" & String.Concat(row.Elements(W+"tc").Select(Function(cell) "<td>" & String.Concat(cell.Elements().Select(Function(child) Block(child))) & "</td>")) & "</tr>")) & "</tbody></table>"
  Return String.Concat(node.Elements().Select(Function(child) Block(child)))
 End Function
 Private Function Inline(node As XElement) As String
  If node.Name=W+"t" Then Return HttpUtility.HtmlEncode(node.Value)
  If node.Name=W+"tab" Then Return "&emsp;"
  If node.Name=W+"br" OrElse node.Name=W+"cr" Then Return "<br>"
  If node.Name=W+"rPr" Then Return ""
  If node.Name=A+"blip" Then Return ImageHtml(CStr(node.Attribute(R+"embed")))
  Dim text=String.Concat(node.Elements().Select(Function(child) Inline(child)))
  If node.Name=W+"r" Then
   Dim props=node.Element(W+"rPr")
   If props IsNot Nothing Then
    If Enabled(props.Element(W+"b")) Then text="<strong>" & text & "</strong>"
    If Enabled(props.Element(W+"i")) Then text="<em>" & text & "</em>"
    If Enabled(props.Element(W+"u")) Then text="<u>" & text & "</u>"
   End If
  End If
  Return text
 End Function
 Private Shared Function Enabled(node As XElement) As Boolean
  Return node IsNot Nothing AndAlso Not {"0","false","none"}.Contains(CStr(node.Attribute(W+"val")))
 End Function
 Private Function ImageHtml(id As String) As String
  If id Is Nothing OrElse Not images.ContainsKey(id) Then Return ""
  Dim entry=archive.GetEntry(images(id))
  If entry Is Nothing OrElse entry.Length>2097152 Then Return "[صورة مرفقة بالمستند]"
  Using stream=entry.Open(),buffer As New MemoryStream()
   stream.CopyTo(buffer)
   Dim bytes=buffer.ToArray(),mime=""
   If bytes.Length>8 AndAlso bytes(0)=137 AndAlso bytes(1)=80 AndAlso bytes(2)=78 AndAlso bytes(3)=71 Then mime="image/png"
   If bytes.Length>3 AndAlso bytes(0)=255 AndAlso bytes(1)=216 AndAlso bytes(2)=255 Then mime="image/jpeg"
   If bytes.Length>6 AndAlso Encoding.ASCII.GetString(bytes,0,4)="GIF8" Then mime="image/gif"
   If mime="" Then Return "[صورة مرفقة بالمستند]"
   Return "<img alt='صورة من المستند' src='data:" & mime & ";base64," & Convert.ToBase64String(bytes) & "'>"
  End Using
 End Function
 Protected Overrides Sub Render(writer As System.Web.UI.HtmlTextWriter)
 End Sub
End Class
