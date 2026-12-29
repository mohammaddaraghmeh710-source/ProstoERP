Imports System.Data
Imports System.Data.SqlClient
Imports System.IO
Imports System.Linq
Imports System.Text
Imports System.Web
Imports System.Web.UI.WebControls
Imports System.Xml.Linq

Public Class SystemGuideSections
    Inherits InformationPagesPage

    Protected WithEvents guideName, guideNameEn, guideOrder, message, editorMessage, sectionEditorTitle As Literal
    Protected WithEvents backLink, addSection, levelLink As HyperLink
    Protected WithEvents emptySections, sectionEditor, sectionNavigation As Panel
    Protected WithEvents sections, sectionIndex, editableImages, editableVideos As Repeater
    Protected WithEvents deleteSectionId As HiddenField
    Protected WithEvents titleAr, titleEn, detailsAr, detailsEn, sectionOrder As TextBox
    Protected WithEvents images, videos As FileUpload

    Protected Overrides Sub OnInit(e As EventArgs)
        MyBase.OnInit(e)
        RequireAdmin()
        ContentManagementData.RequireAdmin(Actor)
    End Sub

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        Dim guide = InformationPagesData.Query("dbo.SystemGuide_Get", InformationPagesData.P("@ID", SqlDbType.Int, PageID))
        If guide.Rows.Count = 0 Then Throw New HttpException(404, "دليل العمل غير موجود.")
        guideName.Text = CStr(guide.Rows(0)("NameAr"))
        guideNameEn.Text = CStr(guide.Rows(0)("NameEn"))
        guideOrder.Text = Convert.ToString(guide.Rows(0)("SortOrder"), Global.System.Globalization.CultureInfo.InvariantCulture)
        backLink.NavigateUrl = "Manage.aspx?category=" & CInt(guide.Rows(0)("CategoryID"))
        levelLink.NavigateUrl = "Levels.aspx?kind=guide&target=" & PageID
        addSection.NavigateUrl = "Sections.aspx?id=" & PageID & "&add=1"
        sectionEditor.Attributes.Remove("data-open-editor")
        If IsPostBack Then Return
        If Request.QueryString("editor") = "1" AndAlso Request.QueryString("edit") IsNot Nothing Then
            Response.Cache.SetNoStore()
            emptySections.Visible = False
        Else
            BindSections()
        End If
        If Request.QueryString("edit") IsNot Nothing Then LoadSection(QueryNumber("edit"))
        If Request.QueryString("add") = "1" Then sectionEditor.Attributes("data-open-editor") = "true"
        Select Case Request.QueryString("saved")
            Case "1"
                message.Text = "<div class=""alert alert-success"" role=""status"">تم حفظ القسم.</div>"
            Case "deleted"
                message.Text = "<div class=""alert alert-success"" role=""status"">تم حذف القسم.</div>"
        End Select
    End Sub

    Private Sub BindSections()
        Dim records = InformationPagesData.Query("dbo.SystemGuide_Sections", InformationPagesData.P("@GuideID", SqlDbType.Int, PageID))
        Dim files = InformationPagesData.Query("dbo.SystemGuide_SectionMedia", InformationPagesData.P("@GuideID", SqlDbType.Int, PageID))
        Dim bySection = files.AsEnumerable().ToLookup(Function(row) row.Field(Of Integer)("SectionID"))
        records.Columns.Add("Images", GetType(Object))
        records.Columns.Add("Videos", GetType(Object))
        records.Columns.Add("HasImages", GetType(Boolean))
        records.Columns.Add("HasVideos", GetType(Boolean))
        For Each row As DataRow In records.Rows
            row("DetailsAr") = InformationPagesData.CleanGuideHtml(CStr(row("DetailsAr")))
            row("DetailsEn") = InformationPagesData.CleanGuideHtml(CStr(row("DetailsEn")))
            Dim attachments = bySection(row.Field(Of Integer)("ID"))
            Dim imageRows = attachments.Where(Function(file) file.Field(Of String)("MediaType").StartsWith("image/", StringComparison.Ordinal)).ToArray()
            Dim videoRows = attachments.Where(Function(file) file.Field(Of String)("MediaType").StartsWith("video/", StringComparison.Ordinal)).ToArray()
            row("Images") = imageRows
            row("Videos") = videoRows
            row("HasImages") = imageRows.Length > 0
            row("HasVideos") = videoRows.Length > 0
        Next
        sections.DataSource = records
        sections.DataBind()
        sectionIndex.DataSource = records
        sectionIndex.DataBind()
        sectionNavigation.Visible = records.Rows.Count > 0
        emptySections.Visible = records.Rows.Count = 0
    End Sub

    Private Sub LoadSection(id As Integer)
        Dim records = InformationPagesData.Query("dbo.SystemGuide_GetSection",
            InformationPagesData.P("@GuideID", SqlDbType.Int, PageID),
            InformationPagesData.P("@ID", SqlDbType.Int, id))
        If records.Rows.Count = 0 Then Throw New HttpException(404, "القسم غير موجود في هذا الدليل.")
        Dim record = records.Rows(0)
        ViewState("EditSectionID") = id
        titleAr.Text = CStr(record("TitleAr"))
        titleEn.Text = CStr(record("TitleEn"))
        sectionOrder.Text = Convert.ToString(record("SortOrder"), Global.System.Globalization.CultureInfo.InvariantCulture)
        Dim media = InformationPagesData.Query("dbo.SystemGuide_SectionMedia",
            InformationPagesData.P("@GuideID", SqlDbType.Int, PageID),
            InformationPagesData.P("@SectionID", SqlDbType.Int, id))
        editableImages.DataSource = New DataView(media, "MediaType LIKE 'image/%'", "SortOrder, ID", DataViewRowState.CurrentRows)
        editableImages.DataBind()
        editableVideos.DataSource = New DataView(media, "MediaType LIKE 'video/%'", "SortOrder, ID", DataViewRowState.CurrentRows)
        editableVideos.DataBind()
        detailsAr.Text = InformationPagesData.CleanGuideHtml(CStr(record("DetailsAr")))
        detailsEn.Text = InformationPagesData.CleanGuideHtml(CStr(record("DetailsEn")))
        sectionEditorTitle.Text = "تعديل القسم"
        sectionEditor.Attributes("data-open-editor") = "true"
    End Sub

    Protected Sub DeleteSection_Click(sender As Object, e As EventArgs)
        Try
            Dim id As Integer
            If Not Integer.TryParse(deleteSectionId.Value, id) OrElse id <= 0 Then Throw New ArgumentException("اختر القسم المراد حذفه.")
            InformationPagesData.Query("dbo.SystemGuide_DeleteSection",
                InformationPagesData.P("@Actor", SqlDbType.Int, Actor),
                InformationPagesData.P("@GuideID", SqlDbType.Int, PageID),
                InformationPagesData.P("@ID", SqlDbType.Int, id))
        Catch ex As Exception
            ShowError(message, ex)
            BindSections()
            Return
        End Try
        Response.Redirect("Sections.aspx?id=" & PageID & "&saved=deleted", False)
        Context.ApplicationInstance.CompleteRequest()
    End Sub

    Protected Function CreationLevels() As String
        Return SystemGuideCreation.RenderLevels(Actor)
    End Function

    Protected Sub SaveSection_Click(sender As Object, e As EventArgs)
        Dim storedPaths As New List(Of String)
        Try
            Dim sortOrder As Integer
            If Not Integer.TryParse(sectionOrder.Text, sortOrder) OrElse sortOrder < 0 Then Throw New ArgumentException("أدخل ترتيبًا صحيحًا للقسم.")
            Dim arabicTitle =  titleAr.Text.Trim(), englishTitle = titleEn.Text.Trim()
            If arabicTitle.Length = 0 OrElse englishTitle.Length = 0 OrElse arabicTitle.Length > 200 OrElse englishTitle.Length > 200 Then Throw New ArgumentException("أدخل عنوان القسم بالعربية والإنجليزية، بحد أقصى 200 حرف لكل عنوان.")
            Dim arabicDetails = CleanRequiredDetails(detailsAr.Text)
            Dim englishDetails = InformationPagesData.CleanGuideHtml(detailsEn.Text)
            Dim uploads = New SystemGuideUploads(images.PostedFiles, videos.PostedFiles)

            Dim editId = Convert.ToInt32(ViewState("EditSectionID"))
            Dim levels = If(editId > 0, Nothing, SystemGuideCreation.ReadLevels(Request))
            Dim changes = ReadMediaChanges()
            Dim procedure = If(editId > 0, "dbo.SystemGuide_UpdateSection", "dbo.SystemGuide_CreateSection")
            Using connection As New SqlConnection(Global.System.Configuration.ConfigurationManager.ConnectionStrings("Prosto_ERP_ConnectionConnection").ConnectionString)
                connection.Open()
                Using transaction = connection.BeginTransaction(), command As New SqlCommand(procedure, connection, transaction)
                    command.CommandType = CommandType.StoredProcedure
                    command.Parameters.AddRange({
                        InformationPagesData.P("@Actor", SqlDbType.Int, Actor),
                        InformationPagesData.P("@GuideID", SqlDbType.Int, PageID),
                        InformationPagesData.P("@TitleAr", SqlDbType.NVarChar, arabicTitle, 200),
                        InformationPagesData.P("@TitleEn", SqlDbType.NVarChar, englishTitle, 200),
                        InformationPagesData.P("@DetailsAr", SqlDbType.NVarChar, arabicDetails, -1),
                        InformationPagesData.P("@DetailsEn", SqlDbType.NVarChar, englishDetails, -1),
                        InformationPagesData.P("@SortOrder", SqlDbType.Int, sortOrder)})
                    If editId > 0 Then command.Parameters.Add(InformationPagesData.P("@ID", SqlDbType.Int, editId))
                    Dim sectionId As Integer
                    Try
                        sectionId = Convert.ToInt32(command.ExecuteScalar())
                    Catch ex As SqlException When (ex.Number = 8144 OrElse ex.Number = 8145) AndAlso
                        ex.Procedure.EndsWith(procedure.Substring(4), StringComparison.OrdinalIgnoreCase)
                        If sortOrder <> 0 Then
                            Throw New ArgumentException("نسخة قاعدة البيانات الحالية لا تدعم تحديد ترتيب القسم. يلزم تحديث إجراءات دليل العمل لحفظ الترتيب.", ex)
                        End If
                        command.Parameters.RemoveAt("@SortOrder")
                        sectionId = Convert.ToInt32(command.ExecuteScalar())
                    End Try
                    If sectionId <= 0 Then Throw New InvalidOperationException("The section procedure did not return a valid section ID.")
                    If editId = 0 Then SystemGuideCreation.SaveLevels(connection, transaction, Actor, "section", sectionId, levels)
                    If editId > 0 AndAlso changes.HasElements Then
                        Using mediaCommand As New SqlCommand("dbo.SystemGuide_UpdateSectionMedia", connection, transaction)
                            mediaCommand.CommandType = CommandType.StoredProcedure
                            mediaCommand.Parameters.AddRange({
                                InformationPagesData.P("@Actor", SqlDbType.Int, Actor),
                                InformationPagesData.P("@GuideID", SqlDbType.Int, PageID),
                                InformationPagesData.P("@SectionID", SqlDbType.Int, sectionId),
                                InformationPagesData.P("@Changes", SqlDbType.Xml, changes.ToString(SaveOptions.DisableFormatting))})
                            mediaCommand.ExecuteNonQuery()
                        End Using
                    End If
                    uploads.Save(connection, transaction, PageID, sectionId, storedPaths)
                    transaction.Commit()
                End Using
            End Using
        Catch ex As Exception
            SystemGuideUploads.RemoveUncommitted(storedPaths)
            sectionEditor.Attributes("data-open-editor") = "true"
            ShowError(editorMessage, ex)
            Return
        End Try
        Response.Redirect("Sections.aspx?id=" & PageID & "&saved=1", False)
        Context.ApplicationInstance.CompleteRequest()
    End Sub

    Private Function ReadMediaChanges() As XElement
        Dim changes As New XElement("media")
        For Each item As RepeaterItem In editableImages.Items.Cast(Of RepeaterItem)().Concat(editableVideos.Items.Cast(Of RepeaterItem)())
            Dim id As Integer, position As Integer
            Dim remove = DirectCast(item.FindControl("removeMedia"), CheckBox).Checked
            If Not Integer.TryParse(DirectCast(item.FindControl("mediaId"), HiddenField).Value, id) OrElse id <= 0 Then Throw New ArgumentException("المرفق غير صالح.")
            If Not remove AndAlso (Not Integer.TryParse(DirectCast(item.FindControl("mediaOrder"), TextBox).Text, position) OrElse position < 0) Then Throw New ArgumentException("أدخل ترتيبًا صحيحًا لكل مرفق.")
            changes.Add(New XElement("file", New XAttribute("id", id), New XAttribute("sort", position), New XAttribute("remove", If(remove, 1, 0))))
        Next
        Return changes
    End Function

    Friend Shared Function CleanRequiredDetails(value As String) As String
        Dim content = InformationPagesData.CleanGuideHtml(value)
        If content.Length = 0 Then Throw New ArgumentException("أدخل تفاصيل القسم بالعربية.")
        Return content
    End Function

End Class

Friend NotInheritable Class SystemGuideUploads
    Private ReadOnly uploads As HttpPostedFile()
    Private ReadOnly types As String()

    Friend Sub New(imageFiles As IEnumerable(Of HttpPostedFile), videoFiles As IEnumerable(Of HttpPostedFile))
        Dim imageUploads = imageFiles.Where(Function(upload) upload.ContentLength > 0).ToArray()
        uploads = imageUploads.Concat(videoFiles.Where(Function(upload) upload.ContentLength > 0)).ToArray()
        If uploads.Length > 10 OrElse uploads.Sum(Function(upload) CLng(upload.ContentLength)) > 50L * 1024 * 1024 Then Throw New ArgumentException("الحد الأقصى 10 ملفات بإجمالي 50 ميغابايت.")
        types = uploads.Select(Function(upload) ReadMediaType(upload)).ToArray()
        If types.Take(imageUploads.Length).Any(Function(kind) Not kind.StartsWith("image/", StringComparison.Ordinal)) OrElse
           types.Skip(imageUploads.Length).Any(Function(kind) Not kind.StartsWith("video/", StringComparison.Ordinal)) Then
            Throw New ArgumentException("استخدم حقل الصور للصور وحقل الفيديوهات للفيديو.")
        End If
    End Sub

    Friend Sub Save(connection As SqlConnection, transaction As SqlTransaction, guideId As Integer, sectionId As Integer, storedPaths As List(Of String))
        Dim extensions As New Dictionary(Of String, String) From {{"image/jpeg", ".jpg"}, {"image/png", ".png"}, {"video/mp4", ".mp4"}, {"video/webm", ".webm"}}
        For index = 0 To uploads.Length - 1
            Dim upload = uploads(index)
            SaveFile(connection, transaction, guideId, sectionId, upload.InputStream, Path.GetFileName(upload.FileName),
                     types(index), extensions(types(index)), storedPaths)
        Next
    End Sub

    Private Shared Sub SaveFile(connection As SqlConnection, transaction As SqlTransaction, guideId As Integer, sectionId As Integer,
                                     source As Stream, originalName As String, mediaType As String, extension As String,
                                     storedPaths As List(Of String))
        Dim key = Guid.NewGuid().ToString("N")
        Dim relativePath = FileManagerStorage.CreatePath(FileManagerStorage.Guides, extension, key)
        FileManagerStorage.Save(FileManagerStorage.Guides, relativePath, source, storedPaths)
        Using attachment As New SqlCommand("dbo.SystemGuide_AddSectionMediaFile", connection, transaction)
            attachment.CommandType = CommandType.StoredProcedure
            attachment.Parameters.AddRange({
                InformationPagesData.P("@GuideID", SqlDbType.Int, guideId),
                InformationPagesData.P("@SectionID", SqlDbType.Int, sectionId),
                InformationPagesData.P("@FileName", SqlDbType.NVarChar, originalName, 255),
                InformationPagesData.P("@MediaType", SqlDbType.VarChar, mediaType, 30),
                InformationPagesData.P("@StorageKey", SqlDbType.Char, key, 32),
                InformationPagesData.P("@StoragePath", SqlDbType.NVarChar, relativePath, 260)})
            attachment.ExecuteNonQuery()
        End Using
    End Sub

    Friend Shared Sub RemoveUncommitted(paths As IEnumerable(Of String))
        FileManagerStorage.RemoveUncommitted(paths)
    End Sub

    Private Shared Function ReadMediaType(upload As HttpPostedFile) As String
        Dim fileName = Path.GetFileName(upload.FileName)
        If String.IsNullOrWhiteSpace(fileName) OrElse fileName.Length > 255 Then Throw New ArgumentException("اسم الملف غير صالح.")
        Dim header As Byte()
        Using reader As New BinaryReader(upload.InputStream, Encoding.UTF8, True)
            header = reader.ReadBytes(12)
        End Using
        upload.InputStream.Position = 0
        If header.Length = 12 Then
            Select Case Path.GetExtension(fileName).ToLowerInvariant()
                Case ".jpg", ".jpeg"
                    If header(0) = &HFF AndAlso header(1) = &HD8 AndAlso header(2) = &HFF Then Return "image/jpeg"
                Case ".png"
                    If header.Take(8).SequenceEqual(New Byte() {137, 80, 78, 71, 13, 10, 26, 10}) Then Return "image/png"
                Case ".mp4"
                    If Encoding.ASCII.GetString(header, 4, 4) = "ftyp" Then Return "video/mp4"
                Case ".webm"
                    If header.Take(4).SequenceEqual(New Byte() {&H1A, &H45, &HDF, &HA3}) Then Return "video/webm"
            End Select
        End If
        Throw New ArgumentException("أرفق صور JPEG أو PNG أو فيديوهات MP4 أو WebM صالحة.")
    End Function
End Class
