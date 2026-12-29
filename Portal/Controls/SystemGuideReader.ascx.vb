Imports System.Data
Imports System.Data.SqlClient
Imports System.Linq
Imports System.Web
Imports System.Web.UI
Imports System.Web.UI.WebControls
Imports System.Text.RegularExpressions

Public Class SystemGuideReader
    Inherits UserControl

    Protected WithEvents heading, subtitle, rootCount, childCount, guideCount As Literal
    Protected WithEvents goBack As HyperLink
    Protected WithEvents catalog, detail, emptyCatalog, emptySections As Panel
    Protected WithEvents cards, sections As Repeater
    Protected WithEvents readerHeader As System.Web.UI.HtmlControls.HtmlGenericControl
    Protected WithEvents catalogStatistics As System.Web.UI.HtmlControls.HtmlGenericControl
    Protected WithEvents searchResults As Panel
    Protected WithEvents searchRows As Repeater
    Protected WithEvents searchSummary As Literal

    Protected ReadOnly Property IsLibrary As Boolean
        Get
            Return TypeOf Page Is SystemGuideLibraryPage
        End Get
    End Property

    Private ReadOnly Property IsCustomer As Boolean
        Get
            Return TypeOf Page Is CustomerPortalPage OrElse (IsLibrary AndAlso CustomerPortalData.Current IsNot Nothing)
        End Get
    End Property

    Private ReadOnly Property RequiresReaderLevels As Boolean
        Get
            Dim employee = SessionManager.GetInstance.Users
            Return IsCustomer OrElse employee Is Nothing OrElse employee.UserType <> 1
        End Get
    End Property

    Public ReadOnly Property LibraryBackUrl As String
        Get
            If Not IsLibrary Then Return Nothing
            If Not String.IsNullOrWhiteSpace(Request.QueryString("q")) Then Return CategoryLink(Nothing)
            Return goBack.NavigateUrl
        End Get
    End Property

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        readerHeader.Visible = Not IsLibrary
        Dim query = If(Request.QueryString("q"), "").Trim()
        If IsLibrary AndAlso query.Length > 0 Then
            BindSearch(query)
            Return
        End If
        Dim guideId = SystemGuideReaderData.ReadId(Request, "id")
        Dim sectionId = If(IsLibrary, SystemGuideReaderData.ReadId(Request, "section"), Nothing)
        If sectionId.HasValue AndAlso Not guideId.HasValue Then Throw New HttpException(404, "القسم غير متاح.")
        If guideId.HasValue Then
            BindGuide(guideId.Value, sectionId)
        Else
            BindCatalog(SystemGuideReaderData.ReadId(Request, "category"))
        End If
    End Sub

    Private Sub BindSearch(query As String)
        searchResults.Visible = True
        If query.Length > 150 Then
            searchSummary.Text = "أدخل كلمة بحث لا تتجاوز 150 حرفًا."
            Return
        End If
        Dim terms = NormalizeSearch(query).Split(" "c).Where(Function(term) term.Length > 0).Distinct().ToArray()
        If terms.Length = 0 Then
            searchSummary.Text = "أدخل كلمة بحث لا تتجاوز 150 حرفًا."
            Return
        End If
        Dim searchTerm = terms.OrderByDescending(Function(term) term.Length).First()
        Dim searchData As DataTable
        Try
            searchData = SystemGuideReaderData.Read(IsCustomer, requireLevels:=True, searchLibrary:=True, searchTerm:=searchTerm)
        Catch ex As SqlException When ex.Number = 8144 OrElse ex.Number = 8145
            ' Older database versions support library search without the candidate filter.
            searchData = SystemGuideReaderData.Read(IsCustomer, requireLevels:=True, searchLibrary:=True)
        End Try
        Dim rows = searchData.AsEnumerable().ToArray()
        Dim byKey = rows.ToDictionary(Function(row) CStr(row("Kind")) & ":" & CInt(row("ID")))
        Dim results As New List(Of Object)
        For Each row In rows
            Dim kind = CStr(row("Kind"))
            Dim id = CInt(row("ID"))
            Dim ar = Convert.ToString(row("NameAr"))
            Dim en = Convert.ToString(row("NameEn"))
            Dim body = PlainSearchText(row("DetailsAr")) & " " & PlainSearchText(row("DetailsEn"))
            Dim searchable = NormalizeSearch(ar & " " & en & " " & body)
            If Not terms.All(Function(term) searchable.Contains(term)) Then Continue For
            Dim path As New List(Of String)
            Dim node = row
            While Not node.IsNull("ParentID")
                Dim parentKind = If(CStr(node("Kind")) = "section", "guide", "category")
                Dim parent As DataRow = Nothing
                If Not byKey.TryGetValue(parentKind & ":" & CInt(node("ParentID")), parent) Then Exit While
                path.Insert(0, CStr(parent("NameAr")))
                node = parent
            End While
            Dim url = Request.Path & If(kind = "category", "?category=" & id,
                If(kind = "guide", "?id=" & id, "?id=" & Convert.ToString(row("ParentID")) & "&section=" & id))
            Dim plain = body.Trim()
            Dim normalizedBody = NormalizeSearch(plain)
            Dim position = terms.Select(Function(term) normalizedBody.IndexOf(term, StringComparison.Ordinal)).
                Where(Function(index) index >= 0).DefaultIfEmpty(0).Min()
            Dim start = Math.Max(0, Math.Min(position, plain.Length) - 45)
            Dim excerpt = plain.Substring(start, Math.Min(180, plain.Length - start))
            If start > 0 Then excerpt = "…" & excerpt
            If plain.Length - start > 180 Then excerpt &= "…"
            results.Add(New With {.Title = ar, .English = en, .Path = String.Join(" › ", path), .Url = url, .Excerpt = excerpt})
        Next
        searchSummary.Text = If(results.Count = 0, "لا توجد نتائج مطابقة.", "عدد النتائج: " & results.Count)
        searchRows.DataSource = results
        searchRows.DataBind()
    End Sub

    Private Shared Function PlainSearchText(value As Object) As String
        Dim html = Convert.ToString(value)
        Return Regex.Replace(HttpUtility.HtmlDecode(Regex.Replace(html, "<[^>]+>", " ")), "\s+", " ").Trim()
    End Function

    Private Shared Function NormalizeSearch(value As String) As String
        Dim clean = Regex.Replace(value.Normalize().ToLowerInvariant(), "[\u064b-\u065f\u0670\u0640]", "")
        clean = Regex.Replace(clean, "[أإآٱ]", "ا").Replace("ى", "ي")
        Return Regex.Replace(clean, "\s+", " ").Trim()
    End Function

    Private Sub BindCatalog(categoryId As Integer?)
        Dim rows = SystemGuideReaderData.Read(IsCustomer, categoryId:=categoryId, requireLevels:=RequiresReaderLevels)
        If categoryId.HasValue Then
            Dim current = rows.Select("Kind = 'current'").FirstOrDefault()
            If current Is Nothing Then Throw New HttpException(404, "التصنيف غير متاح.")
            heading.Text = CStr(current("NameAr"))
            subtitle.Text = CStr(current("NameEn"))
            goBack.NavigateUrl = CategoryLink(current.Field(Of Integer?)("ParentID"))
            goBack.Visible = True
        Else
            heading.Text = "دليل العمل"
        End If
        Dim employee = SessionManager.GetInstance.Users
        catalogStatistics.Visible = Not IsLibrary AndAlso Not IsCustomer AndAlso employee IsNot Nothing AndAlso employee.UserType = 1
        If catalogStatistics.Visible Then
            Dim stats = rows.Select("Kind = 'stats'").Single()
            rootCount.Text = Convert.ToString(stats("RootCount"))
            childCount.Text = Convert.ToString(stats("ChildCount"))
            guideCount.Text = Convert.ToString(stats("GuideCount"))
        End If
        Dim entries As New DataView(rows, "Kind IN ('category', 'guide')", "Kind, SortOrder, ID", DataViewRowState.CurrentRows)
        cards.DataSource = entries
        cards.DataBind()
        cards.Visible = entries.Count > 0
        emptyCatalog.Visible = entries.Count = 0
        catalog.Visible = True
    End Sub

    Private Sub BindGuide(guideId As Integer, sectionId As Integer?)
        Dim rows = SystemGuideReaderData.Read(IsCustomer, guideId:=guideId, requireLevels:=RequiresReaderLevels,
                                             sectionId:=sectionId)
        Dim guide = rows.Select("Kind = 'guide'").FirstOrDefault()
        If guide Is Nothing Then Throw New HttpException(404, "دليل العمل غير متاح.")
        heading.Text = CStr(guide("NameAr"))
        subtitle.Text = CStr(guide("NameEn"))
        goBack.NavigateUrl = CategoryLink(CInt(guide("ParentID")))
        goBack.Visible = True

        Dim permittedSections = rows.Select("Kind = 'section'", "SortOrder, ID")

        If sectionId.HasValue Then
            permittedSections = permittedSections.Where(Function(row) CInt(row("ID")) = sectionId.Value).ToArray()
            If permittedSections.Length = 0 Then Throw New HttpException(404, "القسم غير متاح.")
            heading.Text = CStr(permittedSections(0)("NameAr"))
            subtitle.Text = CStr(permittedSections(0)("NameEn"))
            goBack.NavigateUrl = Request.Path & "?id=" & guideId
        End If

        Dim media = rows.AsEnumerable().Where(Function(row) CStr(row("Kind")) = "media").ToLookup(Function(row) CInt(row("ParentID")))
        Dim records = rows.Clone()
        records.Columns("DetailsAr").ReadOnly = False
        records.Columns("DetailsEn").ReadOnly = False
        For Each row As DataRow In permittedSections
            records.ImportRow(row)
        Next
        records.Columns.Add("Attachments", GetType(Object))
        For Each row As DataRow In records.Rows
            row("DetailsAr") = RenderSectionDetails(row("DetailsAr"))
            row("DetailsEn") = RenderSectionDetails(row("DetailsEn"))
            row("Attachments") = media(CInt(row("ID"))).Select(Function(file) New With {
                .Kind = If(CStr(file("MediaType")).StartsWith("video/", StringComparison.Ordinal), "video", "image"),
                .Name = Convert.ToString(file("NameAr")),
                .Url = MediaLink(file("ID"))
            }).ToArray()
        Next
        sections.DataSource = records
        sections.DataBind()
        emptySections.Visible = records.Rows.Count = 0
        detail.Visible = True
    End Sub

    Private Function RenderSectionDetails(value As Object) As String
        Dim content = Convert.ToString(value)
        Try
            Return InformationPagesData.CleanGuideHtml(content, AddressOf ReaderImageSource)
        Catch ex As ArgumentException
            Return HttpUtility.HtmlEncode(PlainSearchText(content))
        End Try
    End Function

    Private Function ReaderImageSource(source As String) As String
        Dim adminMediaPath = ResolveUrl("~/Modules/SystemGuides/Media.aspx")
        If source.StartsWith("Media.aspx?", StringComparison.OrdinalIgnoreCase) Then
            source = adminMediaPath & source.Substring("Media.aspx".Length)
        End If

        Dim imageUrl As Uri = Nothing
        Dim pageUrl = Request.Url
        If Uri.TryCreate(pageUrl, source, imageUrl) AndAlso
            String.Equals(imageUrl.Authority, pageUrl.Authority, StringComparison.OrdinalIgnoreCase) AndAlso
            String.Equals(imageUrl.AbsolutePath, adminMediaPath, StringComparison.OrdinalIgnoreCase) Then
            Dim id As Integer
            If Integer.TryParse(HttpUtility.ParseQueryString(imageUrl.Query)("id"), id) AndAlso id > 0 Then
                Return ResolveUrl(MediaLink(id)) & "&preview=1"
            End If
        End If
        Return source
    End Function

    Private Function CategoryLink(id As Integer?) As String
        Return Request.Path & If(id.HasValue, "?category=" & id.GetValueOrDefault(), "")
    End Function

    Protected Function CardLink(kind As Object, id As Object) As String
        Return If(CStr(kind) = "category", CategoryLink(CInt(id)), Request.Path & "?id=" & CInt(id))
    End Function

    Protected Function MediaLink(id As Object) As String
        If IsLibrary Then Return "Library.aspx?media=" & CInt(id)
        Return If(TypeOf Page Is CustomerPortalPage, "GuideMedia.aspx", "ReadMedia.aspx") & "?id=" & CInt(id)
    End Function

    Protected Function CardColor(index As Integer) As String
        Return New String() {"primary", "success", "info", "warning"}(index Mod 4)
    End Function
End Class

Public Class SystemGuideLibraryPage
    Inherits Page

    Protected ReadOnly Property PortalHomeUrl As String
        Get
            Return ResolveUrl(If(CustomerPortalData.Current IsNot Nothing, "~/CustomerPortal/Dashboard.aspx", "~/Modules/Employees/Dashboard.aspx"))
        End Get
    End Property

    Protected ReadOnly Property AccountName As String
        Get
            Dim customer = CustomerPortalData.Current
            If customer IsNot Nothing Then Return customer.Name
            Dim employee = SessionManager.GetInstance.Users
            Return If(String.IsNullOrWhiteSpace(employee.NameAr), employee.Username, employee.NameAr)
        End Get
    End Property

    Private mediaResponse As Boolean

    Protected Overrides Sub OnInit(e As EventArgs)
        Dim customer = CustomerPortalData.Current
        Dim employee = SessionManager.GetInstance.Users
        If customer Is Nothing AndAlso (employee Is Nothing OrElse employee.UserType = 7) Then
            Response.Redirect("~/Login.aspx", True)
            Return
        End If
        If customer Is Nothing AndAlso employee.UserType = 1 Then Throw New HttpException(403, "هذه الصفحة مخصصة للموظفين والعملاء.")

        Response.Cache.SetCacheability(HttpCacheability.NoCache)
        Response.Cache.SetNoStore()
        ViewStateUserKey = Session.SessionID
        If Request.QueryString("guideNotes") = "1" Then
            mediaResponse = True
            Controls.Clear()
            SystemGuideNotes.Process(Context)
            Return
        End If
        Dim mediaId = SystemGuideReaderData.ReadId(Request, "media")
        If mediaId.HasValue Then
            Dim rows = SystemGuideReaderData.Read(customer IsNot Nothing, mediaId:=mediaId.Value, requireLevels:=True, mediaRequest:=Request)
            If rows.Rows.Count = 0 Then Throw New HttpException(404, "الملف غير متاح.")
            mediaResponse = True
            Controls.Clear()
            SystemGuideMedia.WriteMedia(Request, Response, rows.Rows(0))
            Context.ApplicationInstance.CompleteRequest()
        End If
        MyBase.OnInit(e)
    End Sub

    Protected Overrides Sub Render(writer As HtmlTextWriter)
        If Not mediaResponse Then MyBase.Render(writer)
    End Sub

    Protected Sub Logout_Click(sender As Object, e As EventArgs)
        Dim customer = CustomerPortalData.Current IsNot Nothing
        CustomerPortalData.Current = Nothing
        SessionManager.GetInstance.Users = Nothing
        Session.Clear()
        Session.Abandon()
        Response.Redirect(If(customer, "~/Login.aspx?kind=customer", "~/Login.aspx"), True)
    End Sub
End Class

Public NotInheritable Class SystemGuideReaderData
    Public Shared Function ReadId(request As HttpRequest, key As String) As Integer?
        Dim raw = request.QueryString(key)
        If raw Is Nothing Then Return Nothing
        Dim value As Integer
        If Not Integer.TryParse(raw, value) OrElse value <= 0 Then Throw New HttpException(404, "الرابط غير متاح.")
        Return value
    End Function

    Public Shared Function Read(customer As Boolean, Optional categoryId As Integer? = Nothing,
                                Optional guideId As Integer? = Nothing, Optional mediaId As Integer? = Nothing,
                                Optional requireLevels As Boolean = False, Optional searchLibrary As Boolean = False,
                                Optional sectionId As Integer? = Nothing, Optional sectionList As Boolean = False,
                                Optional mediaRequest As HttpRequest = Nothing, Optional searchTerm As String = Nothing) As DataTable
        Dim parameters As New List(Of SqlParameter) From {
            InformationPagesData.P("@CategoryID", SqlDbType.Int, categoryId),
            InformationPagesData.P("@GuideID", SqlDbType.Int, guideId),
            InformationPagesData.P("@MediaID", SqlDbType.Int, mediaId)}
        If mediaRequest IsNot Nothing Then parameters.AddRange(SystemGuideMedia.MediaRangeParameters(mediaRequest))
        If requireLevels Then parameters.Add(InformationPagesData.P("@RequireLevels", SqlDbType.Bit, True))
        If searchLibrary Then
            parameters.Add(InformationPagesData.P("@SearchLibrary", SqlDbType.Bit, True))
            If searchTerm IsNot Nothing Then parameters.Add(PortalSqlData.Parameter("@SearchTerm", SqlDbType.NVarChar, searchTerm, 150))
        End If
        If sectionId.HasValue Then parameters.Add(InformationPagesData.P("@SectionID", SqlDbType.Int, sectionId.Value))
        If sectionList Then parameters.Add(InformationPagesData.P("@SectionList", SqlDbType.Bit, True))
        Try
            If customer Then Return CustomerPortalData.CustomerQuery("dbo.SystemGuide_Read", parameters.ToArray())
            parameters.Add(InformationPagesData.P("@Actor", SqlDbType.Int, SessionManager.GetInstance.Users.UserID))
            Return InformationPagesData.Query("dbo.SystemGuide_Read", parameters.ToArray())
        Catch ex As SqlException When ex.Number = 51911 OrElse ex.Number = 51912 OrElse ex.Number = 51604
            Throw New HttpException(404, "دليل العمل غير متاح.", ex)
        End Try
    End Function
End Class

Public Class EmployeeSystemGuideReadMedia
    Inherits InformationPagesPage

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        Dim id = SystemGuideReaderData.ReadId(Request, "id")
        If Not id.HasValue Then Throw New HttpException(404, "الملف غير متاح.")
        Dim rows = SystemGuideReaderData.Read(False, mediaId:=id.Value, requireLevels:=Not IsAdministrator, mediaRequest:=Request)
        If rows.Rows.Count = 0 Then Throw New HttpException(404, "الملف غير متاح.")
        SystemGuideMedia.WriteMedia(Request, Response, rows.Rows(0))
    End Sub
End Class

Public Class CustomerSystemGuideReadMedia
    Inherits CustomerPortalPage

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        Dim id = SystemGuideReaderData.ReadId(Request, "id")
        If Not id.HasValue Then Throw New HttpException(404, "الملف غير متاح.")
        Dim rows = SystemGuideReaderData.Read(True, mediaId:=id.Value, requireLevels:=True, mediaRequest:=Request)
        If rows.Rows.Count = 0 Then Throw New HttpException(404, "الملف غير متاح.")
        SystemGuideMedia.WriteMedia(Request, Response, rows.Rows(0))
    End Sub
End Class
