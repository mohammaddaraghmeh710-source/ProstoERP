Imports System.Data
Imports System.Data.SqlClient
Imports System.Globalization
Imports System.Web
Imports System.Xml
Imports System.Xml.Linq
Imports System.Linq
Imports System.Text.RegularExpressions

Public NotInheritable Class InformationPagesData
    Private Const EditorNumber As String = "(?:\d{1,4}(?:\.\d{1,20})?|\.\d{1,20})"
    Private Const EditorLength As String = EditorNumber & "(?:px|pt|em|rem|%|cm|mm|in|pc)?"
    Private Const EditorBorderWidth As String = "(?:" & EditorLength & "|thin|medium|thick)"
    Private Const EditorColor As String = "(?:#[a-f0-9]{3,8}|[a-z]{1,25}|(?:rgb|hsl)a?\([\d\s.,%]+\))"
    Public Shared Function Query(procedure As String, ParamArray parameters As SqlParameter()) As DataTable
        Using cn As New SqlConnection(Global.System.Configuration.ConfigurationManager.ConnectionStrings("Prosto_ERP_ConnectionConnection").ConnectionString), cmd As New SqlCommand(procedure, cn)
            cmd.CommandType = CommandType.StoredProcedure
            cmd.Parameters.AddRange(parameters)
            Dim result As New DataTable()
            cn.Open()
            Using reader = cmd.ExecuteReader()
                result.Load(reader)
            End Using
            Return result
        End Using
    End Function

    Public Shared Function P(name As String, kind As SqlDbType, value As Object, Optional size As Integer = 0) As SqlParameter
        Dim parameter As New SqlParameter(name, kind)
        If size <> 0 Then parameter.Size = size
        parameter.Value = If(value, DBNull.Value)
        Return parameter
    End Function

    Public Shared Function LocalDate(value As Object, Optional input As Boolean = False) As String
        If value Is Nothing OrElse IsDBNull(value) Then Return If(input, "", "—")
        Dim utc = DateTime.SpecifyKind(CDate(value), DateTimeKind.Utc)
        Return TimeZoneInfo.ConvertTimeFromUtc(utc, TimeZoneInfo.FindSystemTimeZoneById("Jordan Standard Time")).ToString(If(input, "yyyy-MM-ddTHH:mm", "yyyy/MM/dd HH:mm"), CultureInfo.InvariantCulture)
    End Function

    Public Shared Function ParseDate(value As String) As DateTime
        Dim local As DateTime
        If Not DateTime.TryParseExact(value, "yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, local) Then Throw New ArgumentException("أدخل تاريخ البداية والنهاية مع الوقت.")
        Return TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), TimeZoneInfo.FindSystemTimeZoneById("Jordan Standard Time"))
    End Function

    Public Shared Function AudienceText(value As Object) As String
        Select Case Convert.ToString(value)
            Case "customers" : Return "العملاء"
            Case "all" : Return "الموظفون والعملاء"
            Case Else : Return "الموظفون"
        End Select
    End Function
    Public Shared Function StatusText(value As Object) As String
        Select Case Convert.ToString(value)
            Case "draft" : Return "مسودة"
            Case "scheduled" : Return "مجدولة"
            Case "expired" : Return "منتهية"
            Case "deleted" : Return "محذوفة"
            Case Else : Return "منشورة"
        End Select
    End Function

    Public Shared Function ActionText(value As Object) As String
        Select Case Convert.ToString(value)
            Case "create" : Return "إنشاء"
            Case "update" : Return "تعديل"
            Case "delete" : Return "حذف منطقي"
            Case "view" : Return "زيارة"
            Case "preview" : Return "معاينة مدير النظام"
            Case "access" : Return "تعديل صلاحيات الاطلاع"
            Case "restore" : Return "استرجاع إصدار سابق"
            Case Else : Return ""
        End Select
    End Function

    Public Shared Function RequiredText(value As String, maximum As Integer, label As String) As String
        value = If(value, "").Trim()
        If value.Length = 0 OrElse value.Length > maximum Then Throw New ArgumentException(label & ": مطلوب، والحد الأقصى " & maximum.ToString() & " حرف.")
        Return value
    End Function

    ' Normalize HTML void elements for the XML parser, then rebuild a small allowlist.
    ' No raw attribute or tag from the source is copied into the returned HTML.
    Public Shared Function CleanHtml(value As String) As String
        Return CleanEditorHtml(RequiredText(value, 100000, "التفاصيل"), False, Nothing)
    End Function

    Friend Shared Function CleanInformationHtml(value As String) As String
        Dim html = CleanGuideHtml(value)
        If String.IsNullOrWhiteSpace(html) Then Throw New ArgumentException("أدخل التفاصيل باللغتين.")
        Return html
    End Function

    Friend Shared Function CleanGuideHtml(value As String, Optional imageSource As Func(Of String, String) = Nothing) As String
        If String.IsNullOrWhiteSpace(value) Then Return ""
        Return CleanEditorHtml(value.Trim(), True, imageSource)
    End Function

    Private Shared Function CleanEditorHtml(value As String, guideContent As Boolean, imageSource As Func(Of String, String)) As String
        value = Regex.Replace(value, "&(?:#[0-9]+|#x[0-9a-fA-F]+|[a-zA-Z][a-zA-Z0-9]+);", Function(m) HttpUtility.HtmlEncode(HttpUtility.HtmlDecode(m.Value)))
        value = Regex.Replace(value, "<(img|input|col|br|hr)(?=[\s/>])((?:""[^""]*""|'[^']*'|[^""'<>])*?)(?<!/)>",
                              "<$1$2 />", RegexOptions.IgnoreCase)
        Dim settings As New XmlReaderSettings With {.DtdProcessing = DtdProcessing.Prohibit, .XmlResolver = Nothing, .MaxCharactersInDocument = If(guideContent, 0L, 150000L)}
        Try
            Using input As New IO.StringReader("<root>" & value & "</root>"), reader = XmlReader.Create(input, settings)
                Dim root = XElement.Load(reader, LoadOptions.PreserveWhitespace)
                Dim result = String.Concat(root.Nodes().Select(Function(node) RenderNode(node, 0, guideContent, imageSource)))
                If guideContent AndAlso result.IndexOf("<img ", StringComparison.Ordinal) >= 0 Then Return result
                Dim text = HttpUtility.HtmlDecode(Regex.Replace(result, "<[^>]*>", ""))
                If String.IsNullOrWhiteSpace(text) Then
                    If guideContent Then Return ""
                    Throw New ArgumentException("أدخل نص التفاصيل باللغتين.")
                End If
                Return result
            End Using
        Catch ex As XmlException
            Throw New ArgumentException("تنسيق التفاصيل غير صالح. أعد لصق النص داخل المحرر باستخدام لصق كنص عادي.")
        End Try
    End Function

    Private Shared Function RenderNode(node As XNode, depth As Integer, guideContent As Boolean, imageSource As Func(Of String, String)) As String
        If depth > 40 Then Throw New ArgumentException("تنسيق التفاصيل متداخل أكثر من المسموح.")
        Dim text = TryCast(node, XText)
        If text IsNot Nothing Then Return HttpUtility.HtmlEncode(text.Value)
        Dim element = TryCast(node, XElement)
        If element Is Nothing Then Return ""
        Dim tag = element.Name.LocalName.ToLowerInvariant()
        Dim tableLayoutElement = guideContent AndAlso {"table", "thead", "tbody", "tfoot", "tr", "th", "td", "colgroup", "col"}.Contains(tag)
        If element.Name.NamespaceName <> "" OrElse {"script", "style", "iframe", "object", "embed", "svg", "math", "form"}.Contains(tag) Then Return ""
        If tag = "input" Then
            Dim label = element.Parent
            If label Is Nothing OrElse label.Name <> "label" OrElse CStr(label.Attribute("class")) <> "todo-list__label" OrElse
                Not element.Ancestors("ul").Any(Function(list) CStr(list.Attribute("class")) = "todo-list") OrElse
                CStr(element.Attribute("type")) <> "checkbox" Then Return ""
            Return "<input type=""checkbox"" disabled=""disabled""" & If(element.Attribute("checked") IsNot Nothing, " checked=""checked""", "") & " />"
        End If
        If tag = "table" OrElse tag = "td" OrElse tag = "th" Then
            Dim table = If(tag = "table", element, element.Ancestors().FirstOrDefault(Function(parent) String.Equals(parent.Name.LocalName, "table", StringComparison.OrdinalIgnoreCase)))
            Dim borderWidth As Integer
            If table IsNot Nothing AndAlso Integer.TryParse(CStr(table.Attribute("border")), borderWidth) AndAlso borderWidth >= 0 AndAlso borderWidth <= 100 Then
                Dim style = If(CStr(element.Attribute("style")), "")
                Dim explicitBorder = Regex.IsMatch(style, "(^|;)\s*border\s*:", RegexOptions.IgnoreCase) OrElse
                    {"width", "style", "color"}.All(Function(part) Regex.IsMatch(style, "(^|;)\s*border-" & part & "\s*:", RegexOptions.IgnoreCase))
                If Not explicitBorder OrElse Regex.IsMatch(style, "(^|;)\s*border\s*:\s*inherit\s*(;|$)", RegexOptions.IgnoreCase) Then
                    Dim defaults = "border:" & borderWidth.ToString(CultureInfo.InvariantCulture) & "px solid #333333;"
                    If tag <> "table" Then
                        Dim borderStyle = "solid", borderColor = "#333333"
                        Dim tableBorder = Regex.Match(If(CStr(table.Attribute("style")), ""), "(?:^|;)\s*border\s*:\s*([^;]+)", RegexOptions.IgnoreCase)
                        If tableBorder.Success Then
                            Dim styleMatch = Regex.Match(tableBorder.Groups(1).Value, "\b(none|hidden|solid|dashed|dotted|double|groove|ridge|inset|outset)\b", RegexOptions.IgnoreCase)
                            Dim colorMatch = Regex.Match(tableBorder.Groups(1).Value, "(" & EditorColor & ")\s*$", RegexOptions.IgnoreCase)
                            If styleMatch.Success Then borderStyle = styleMatch.Value
                            If colorMatch.Success Then borderColor = colorMatch.Groups(1).Value
                        End If
                        defaults = "border-width:" & borderWidth.ToString(CultureInfo.InvariantCulture) & "px;border-style:" & borderStyle & ";border-color:" & borderColor & ";"
                    End If
                    style = Regex.Replace(style, "(^|;)\s*border\s*:\s*inherit\s*(;|$)", "$1", RegexOptions.IgnoreCase)
                    element.SetAttributeValue("style", defaults & style)
                End If
            End If
        End If
        Dim children = String.Concat(element.Nodes().Select(Function(child) RenderNode(child, depth + 1, guideContent, imageSource)))
        If Not {"p", "div", "span", "br", "hr", "img", "strong", "b", "em", "i", "u", "s", "sub", "sup", "h1", "h2", "h3", "h4", "h5", "h6", "ul", "ol", "li", "blockquote", "pre", "code", "a", "table", "thead", "tbody", "tfoot", "tr", "th", "td", "caption", "colgroup", "col", "figure", "figcaption", "mark", "label"}.Contains(tag) Then Return children
        If tag = "label" AndAlso CStr(element.Attribute("class")) <> "todo-list__label" Then Return children
        Dim attributes As New Text.StringBuilder()
        Dim hasImageSource As Boolean = False
        For Each attr In element.Attributes()
            If attr.Name.NamespaceName <> "" Then Continue For
            Dim name = attr.Name.LocalName.ToLowerInvariant(), value = attr.Value
            Dim allowed As Boolean = False
            If name = "class" Then allowed = SafeEditorClasses(tag, value)
            If name = "dir" Then allowed = {"rtl", "ltr", "auto"}.Contains(value)
            If tableLayoutElement AndAlso name = "bgcolor" Then allowed = Regex.IsMatch(value, "\A" & EditorColor & "\z", RegexOptions.IgnoreCase)
            If name = "title" Then allowed = True
            If tag = "table" AndAlso name = "summary" Then allowed = value.Length <= 2000
            If name = "lang" Then allowed = Regex.IsMatch(value, "\A[a-zA-Z]{2,8}(-[a-zA-Z0-9]{1,8})*\z")
            If tag = "a" AndAlso (name = "id" OrElse name = "name") Then allowed = Regex.IsMatch(value, "\A[\p{L}\p{N}_-]{1,100}\z")
            If tag = "img" AndAlso name = "alt" Then allowed = True
            If {"img", "table", "td", "th", "col"}.Contains(tag) AndAlso {"width", "height", "border", "cellpadding", "cellspacing"}.Contains(name) Then
                allowed = Regex.IsMatch(value, "\A\d{1,4}%?\z")
            End If
            If (tag = "ol" AndAlso name = "start") OrElse (tag = "li" AndAlso name = "value") Then allowed = Regex.IsMatch(value, "\A-?\d{1,6}\z")
            If tag = "ol" AndAlso name = "type" Then allowed = {"1", "a", "A", "i", "I"}.Contains(value)
            If tag = "ol" AndAlso name = "reversed" Then
                value = "reversed"
                allowed = True
            End If
            If tag = "th" AndAlso name = "scope" Then allowed = {"row", "col", "rowgroup", "colgroup"}.Contains(value)
            If tag = "table" AndAlso name = "role" Then allowed = value = "presentation"
            If (tag = "td" OrElse tag = "th") AndAlso (name = "colspan" OrElse name = "rowspan") Then
                Dim number As Integer
                allowed = Integer.TryParse(value, number) AndAlso number > 0 AndAlso number <= 50
            End If
            If name = "style" Then
                Dim styles As New List(Of String)()
                For Each declaration In value.Split(";"c)
                    Dim parts = declaration.Split(":"c)
                    If parts.Length <> 2 Then Continue For
                    Dim key = parts(0).Trim().ToLowerInvariant(), setting = parts(1).Trim().ToLowerInvariant()
                    ' Word commonly writes solid cell fills as background shorthand.
                    If tableLayoutElement AndAlso key = "background" AndAlso SafeEditorStyle("background-color", setting) Then key = "background-color"
                    If (key = "text-align" AndAlso {"left", "right", "center", "justify", "start", "end"}.Contains(setting)) OrElse
                            (key = "direction" AndAlso {"rtl", "ltr"}.Contains(setting)) OrElse
                            (tableLayoutElement AndAlso key = "table-layout" AndAlso {"fixed", "auto"}.Contains(setting)) OrElse
                            (tableLayoutElement AndAlso key = "empty-cells" AndAlso {"show", "hide"}.Contains(setting)) OrElse
                            (tag = "span" AndAlso element.Parent IsNot Nothing AndAlso CStr(element.Parent.Attribute("class")) = "page-break" AndAlso key = "display" AndAlso setting = "none") OrElse
                            SafeEditorStyle(key, setting) Then styles.Add(key & ":" & setting)
                Next
                value = String.Join(";", styles) : allowed = value.Length > 0
            End If
            If (tag = "a" AndAlso name = "href") OrElse (tag = "img" AndAlso name = "src") Then
                If guideContent AndAlso tag = "img" Then
                    Dim embedded = value.StartsWith("data:", StringComparison.OrdinalIgnoreCase)
                    allowed = If(embedded, SafeEmbeddedGuideImage(value), SafeEditorUrl(value, False, False) OrElse
                        Regex.IsMatch(value, "\AMedia\.aspx\?id=[0-9]+(?:&preview=1)?\z", RegexOptions.IgnoreCase))
                    If allowed AndAlso Not embedded AndAlso imageSource IsNot Nothing Then value = imageSource(value)
                    hasImageSource = allowed
                Else
                    allowed = SafeEditorUrl(value, tag = "a", True)
                End If
            End If
            If allowed Then attributes.Append(" " & name & "=""" & HttpUtility.HtmlAttributeEncode(value) & """")
        Next
        If tag = "img" AndAlso guideContent Then
            If Not hasImageSource Then Return ""
            If imageSource IsNot Nothing Then attributes.Append(" loading=""lazy"" decoding=""async""")
        End If
        If tag = "img" OrElse tag = "col" Then Return "<" & tag & attributes.ToString() & " />"
        If tag = "br" OrElse tag = "hr" Then Return "<" & tag & " />"
        Return "<" & tag & attributes.ToString() & ">" & children & "</" & tag & ">"
    End Function

    Private Shared Function SafeEditorUrl(value As String, allowMail As Boolean, allowFragment As Boolean) As Boolean
        Dim uri As Uri = Nothing
        Return Not value.Any(Function(c) Char.IsControl(c)) AndAlso Not value.Contains("\") AndAlso
            ((value.StartsWith("/") AndAlso Not value.StartsWith("//")) OrElse (allowFragment AndAlso value.StartsWith("#")) OrElse
             (Uri.TryCreate(value, UriKind.Absolute, uri) AndAlso
              (uri.Scheme = "http" OrElse uri.Scheme = "https" OrElse (allowMail AndAlso uri.Scheme = "mailto"))))
    End Function

    Private Shared Function SafeEmbeddedGuideImage(value As String) As Boolean
        Dim comma = value.IndexOf(","c, 0, Math.Min(value.Length, 28))
        If comma < 0 Then Return False
        Dim format = value.Substring(0, comma).ToLowerInvariant()
        If Not {"data:image/png;base64", "data:image/jpeg;base64", "data:image/gif;base64", "data:image/webp;base64"}.Contains(format) Then Return False
        Dim start = comma + 1, length = value.Length - start
        If length < 16 OrElse length Mod 4 <> 0 Then Return False
        Dim finish = value.Length
        If value(finish - 1) = "="c Then finish -= 1
        If value(finish - 1) = "="c Then finish -= 1
        For index = start To finish - 1
            Dim c = value(index)
            If Not ((c >= "A"c AndAlso c <= "Z"c) OrElse (c >= "a"c AndAlso c <= "z"c) OrElse
                    (c >= "0"c AndAlso c <= "9"c) OrElse c = "+"c OrElse c = "/"c) Then Return False
        Next
        Dim header = Convert.FromBase64String(value.Substring(start, 16))
        Select Case format
            Case "data:image/png;base64"
                Return header.Take(8).SequenceEqual(New Byte() {137, 80, 78, 71, 13, 10, 26, 10})
            Case "data:image/jpeg;base64"
                Return header(0) = &HFF AndAlso header(1) = &HD8 AndAlso header(2) = &HFF
            Case "data:image/gif;base64"
                Dim signature = Text.Encoding.ASCII.GetString(header, 0, 6)
                Return signature = "GIF87a" OrElse signature = "GIF89a"
            Case "data:image/webp;base64"
                Return header.Length = 12 AndAlso Text.Encoding.ASCII.GetString(header, 0, 4) = "RIFF" AndAlso
                    Text.Encoding.ASCII.GetString(header, 8, 4) = "WEBP"
        End Select
        Return False
    End Function

    Private Shared Function SafeEditorClasses(tag As String, value As String) As Boolean
        Dim classes = value.Split(New Char() {" "c}, StringSplitOptions.RemoveEmptyEntries)
        If classes.Length = 0 Then Return False
        Select Case tag
            Case "figure", "span"
                Dim imageClasses = {"image", "image-inline", "image_resized", "image-style-side", "image-style-align-left", "image-style-align-right",
                                    "image-style-block-align-left", "image-style-block-align-right", "image-style-align-center"}
                Dim tableClasses = {"table", "content-table", "layout-table", "table-style-align-left", "table-style-align-center",
                                    "table-style-align-right", "table-style-block-align-left", "table-style-block-align-right"}
                Return (tag = "figure" AndAlso classes.Contains("table") AndAlso classes.All(Function(name) tableClasses.Contains(name))) OrElse
                    (tag = "span" AndAlso value = "todo-list__label__description") OrElse
                    classes.All(Function(name) imageClasses.Contains(name))
            Case "table"
                Return classes.All(Function(name) {"table", "layout-table", "content-table", "ck-table-resized"}.Contains(name))
            Case "mark"
                Return {"marker-yellow", "marker-green", "marker-pink", "marker-blue", "pen-red", "pen-green"}.Contains(value)
            Case "ul"
                Return value = "todo-list"
            Case "label"
                Return value = "todo-list__label"
            Case "div"
                Return value = "page-break"
            Case "p"
                Return {"guide-lead", "guide-callout"}.Contains(value)
            Case "code"
                Return Regex.IsMatch(value, "\Alanguage-[a-zA-Z0-9_+\-#]{1,32}\z")
            Case Else
                Return False
        End Select
    End Function

    Private Shared Function SafeEditorStyle(key As String, value As String) As Boolean
        Select Case key
            Case "border-color"
                Return Regex.IsMatch(value, "\A" & EditorColor & "(?:\s+" & EditorColor & "){0,3}\z")
            Case "color", "background-color", "border-top-color", "border-right-color", "border-bottom-color", "border-left-color"
                Return Regex.IsMatch(value, "\A" & EditorColor & "\z")
            Case "font-family"
                Return value.Length <= 200 AndAlso Regex.IsMatch(value, "\A[\p{L}\p{N}\p{M}\s,'""._+&()\-]+\z")
            Case "font-size", "width", "height", "padding-top", "padding-right", "padding-bottom", "padding-left"
                Return Regex.IsMatch(value, "\A" & EditorLength & "\z")
            Case "padding"
                Return Regex.IsMatch(value, "\A" & EditorLength & "(?:\s+" & EditorLength & "){0,3}\z")
            Case "margin", "margin-left", "margin-right", "margin-top", "margin-bottom", "margin-inline-start", "margin-inline-end"
                Dim marginPart = "(?:auto|" & EditorLength & ")"
                Return Regex.IsMatch(value, "\A" & marginPart & "(?:\s+" & marginPart & "){0,3}\z")
            Case "text-indent"
                Return Regex.IsMatch(value, "\A-?" & EditorLength & "\z")
            Case "line-height"
                Return value = "normal" OrElse Regex.IsMatch(value, "\A" & EditorLength & "\z")
            Case "font-weight"
                Return Regex.IsMatch(value, "\A(normal|bold|[1-9]00)\z")
            Case "font-style"
                Return {"normal", "italic"}.Contains(value)
            Case "text-decoration"
                Return {"none", "underline", "line-through", "underline line-through", "line-through underline"}.Contains(value)
            Case "vertical-align"
                Return {"top", "middle", "bottom", "baseline", "sub", "super"}.Contains(value)
            Case "float"
                Return {"left", "right", "none"}.Contains(value)
            Case "border-collapse"
                Return {"collapse", "separate"}.Contains(value)
            Case "border", "border-top", "border-right", "border-bottom", "border-left"
                Return value = "inherit" OrElse Regex.IsMatch(value, "\A(?:(?:" & EditorBorderWidth & "|" & EditorColor & ")(?:\s+|$)){1,3}\z")
            Case "border-width", "border-top-width", "border-right-width", "border-bottom-width", "border-left-width", "border-spacing"
                Return Regex.IsMatch(value, "\A" & EditorBorderWidth & "(?:\s+" & EditorBorderWidth & "){0,3}\z")
            Case "border-style", "border-top-style", "border-right-style", "border-bottom-style", "border-left-style"
                Return Regex.IsMatch(value, "\A(none|hidden|solid|dashed|dotted|double|groove|ridge|inset|outset)(\s+(none|hidden|solid|dashed|dotted|double|groove|ridge|inset|outset)){0,3}\z")
            Case "list-style-type"
                Return {"disc", "circle", "square", "decimal", "decimal-leading-zero", "lower-alpha", "upper-alpha", "lower-latin", "upper-latin", "lower-roman", "upper-roman"}.Contains(value)
            Case "page-break-after"
                Return value = "always"
        End Select
        Return False
    End Function
End Class
