Imports System.Data.SqlClient
Imports System.Data
Imports System.Web
Imports System.Web.UI.WebControls

Public Class SystemGuides
    Inherits InformationPagesPage

    Protected WithEvents message, editorMessage, editorTitle, pageTitle As Literal
    Protected WithEvents categories, guides As Repeater
    Protected WithEvents categoryEditor, emptyCategories, categoryCards, categorySearch, guideList As Panel
    Protected WithEvents categoryAr, categoryEn, categoryOrder As TextBox
    Protected WithEvents brandField As Panel
    Protected WithEvents initialDetailsAr, initialDetailsEn As TextBox
    Protected WithEvents initialImages, initialVideos As FileUpload
    Protected WithEvents categoryBrand As DropDownList

    Protected WithEvents deleteCategoryId, deleteGuideId As HiddenField
    Protected WithEvents addCategory, addGuideEmpty As Button
    Protected WithEvents labelAr, labelEn As Label
    Protected WithEvents parentLink As HyperLink
    Protected CurrentCategory As Integer?

    Protected Overrides Sub OnInit(e As EventArgs)
        MyBase.OnInit(e)
        RequireAdmin()
        ContentManagementData.RequireAdmin(Actor)
    End Sub

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        If Request.QueryString("category") IsNot Nothing Then
            Dim categoryId = QueryNumber("category")
            Dim rows = InformationPagesData.Query("dbo.SystemGuide_Categories", InformationPagesData.P("@ID", SqlDbType.Int, categoryId))
            If rows.Rows.Count = 0 Then Throw New HttpException(404, "التصنيف غير موجود.")
            Dim category = rows.Rows(0)
            CurrentCategory = categoryId
            pageTitle.Text = CStr(category("NameAr"))
            parentLink.NavigateUrl = CategoryUrl(category.Field(Of Integer?)("ParentID"))
            parentLink.Visible = True
            addCategory.Text = "إضافة تصنيف فرعي"
        End If
        brandField.Visible = Not CurrentCategory.HasValue
        categoryEditor.Attributes.Remove("data-open-editor")
        If IsPostBack Then Return
        If brandField.Visible Then BindBrands()
        BindCategories()
        If CurrentCategory.HasValue Then
            Dim records = InformationPagesData.Query("dbo.SystemGuide_List", InformationPagesData.P("@CategoryID", SqlDbType.Int, CurrentCategory.Value))
            guideList.Visible = records.Rows.Count > 0
            addGuideEmpty.Visible = Not guideList.Visible
            guides.DataSource = records
            guides.DataBind()
        End If
        If Request.QueryString("edit") IsNot Nothing Then LoadCategory(QueryNumber("edit"))
        If Request.QueryString("editGuide") IsNot Nothing Then LoadGuide(QueryNumber("editGuide"))
        Select Case Request.QueryString("saved")
            Case "1"
                message.Text = "<div class=""alert alert-success"" role=""status"">تم حفظ التصنيف.</div>"
            Case "deleted"
                message.Text = "<div class=""alert alert-success"" role=""status"">تم حذف التصنيف.</div>"
            Case "guideDeleted"
                message.Text = "<div class=""alert alert-success"" role=""status"">تم حذف دليل العمل.</div>"
            Case "guide"
                message.Text = "<div class=""alert alert-success"" role=""status"">تم حفظ دليل العمل.</div>"
        End Select
    End Sub

    Protected Function CategoryUrl() As String
        Return CategoryUrl(CurrentCategory)
    End Function

    Private Shared Function CategoryUrl(id As Integer?) As String
        Return If(id.HasValue, "Manage.aspx?category=" & id.GetValueOrDefault(), "Manage.aspx")
    End Function

    Private Sub BindCategories()
        Dim records = InformationPagesData.Query("dbo.SystemGuide_Categories", InformationPagesData.P("@ParentID", SqlDbType.Int, CurrentCategory))
        categories.DataSource = records
        categories.DataBind()
        categoryCards.Visible = records.Rows.Count > 0
        categorySearch.Visible = Not CurrentCategory.HasValue OrElse records.Rows.Count > 0
        emptyCategories.Visible = Not CurrentCategory.HasValue AndAlso records.Rows.Count = 0
    End Sub

    Private Sub BindBrands()
        Dim records = InformationPagesData.Query("dbo.Select_Information_Page_Brands",
            InformationPagesData.P("@Actor", SqlDbType.Int, Actor))
        categoryBrand.DataSource = records
        categoryBrand.DataValueField = "ID"
        categoryBrand.DataTextField = "Title_Ar"
        categoryBrand.DataBind()
        categoryBrand.Items.Insert(0, New ListItem("اختر العلامة التجارية", ""))
    End Sub

    Private Sub LoadCategory(id As Integer)
        Dim records = InformationPagesData.Query("dbo.SystemGuide_Categories", InformationPagesData.P("@ID", SqlDbType.Int, id))
        If records.Rows.Count = 0 Then Throw New HttpException(404, "التصنيف غير موجود.")
        Dim category = records.Rows(0)
        If Not Nullable.Equals(category.Field(Of Integer?)("ParentID"), CurrentCategory) Then Throw New HttpException(404, "التصنيف غير موجود.")
        ViewState("EditCategoryID") = id
        categoryAr.Text = CStr(category("NameAr"))
        categoryEn.Text = CStr(category("NameEn"))
        categoryOrder.Text = Convert.ToString(category("SortOrder"), Global.System.Globalization.CultureInfo.InvariantCulture)
        If brandField.Visible Then
            Dim brandItem = categoryBrand.Items.FindByValue(Convert.ToString(category("BrandID"), Global.System.Globalization.CultureInfo.InvariantCulture))
            categoryBrand.SelectedIndex = If(brandItem Is Nothing, 0, categoryBrand.Items.IndexOf(brandItem))
        End If
        editorTitle.Text = "تعديل التصنيف"
        categoryEditor.Attributes("data-open-editor") = "true"
        message.Text = ""
    End Sub

    Protected Sub OpenNew(sender As Object, e As EventArgs)
        ResetEditor()
        editorTitle.Text = addCategory.Text
        categoryEditor.Attributes("data-open-editor") = "true"
    End Sub

    Protected Sub OpenGuide(sender As Object, e As EventArgs)
        If Not CurrentCategory.HasValue Then Throw New HttpException(400, "اختر التصنيف.")
        ResetEditor()
        ViewState("AddingGuide") = True
        editorTitle.Text = "إضافة دليل عمل"
        labelAr.Text = "اسم الدليل بالعربية *"
        labelEn.Text = "اسم الدليل بالإنجليزية *"
        categoryEditor.Attributes("data-open-editor") = "true"
    End Sub

    Private Sub LoadGuide(id As Integer)
        If Not CurrentCategory.HasValue Then Throw New HttpException(404, "دليل العمل غير موجود.")
        Dim records = InformationPagesData.Query("dbo.SystemGuide_Get",
            InformationPagesData.P("@ID", SqlDbType.Int, id),
            InformationPagesData.P("@CategoryID", SqlDbType.Int, CurrentCategory.Value))
        If records.Rows.Count = 0 Then Throw New HttpException(404, "دليل العمل غير موجود.")
        OpenGuide(Me, EventArgs.Empty)
        ViewState("EditGuideID") = id
        Dim guide = records.Rows(0)
        categoryAr.Text = CStr(guide("NameAr"))
        categoryEn.Text = CStr(guide("NameEn"))
        categoryOrder.Text = Convert.ToString(guide("SortOrder"), Global.System.Globalization.CultureInfo.InvariantCulture)
        editorTitle.Text = "تعديل دليل العمل"
    End Sub

    Private Sub ResetEditor()
        ViewState.Remove("EditCategoryID")
        ViewState.Remove("AddingGuide")
        ViewState.Remove("EditGuideID")
        labelAr.Text = "اسم التصنيف بالعربية *"
        labelEn.Text = "اسم التصنيف بالإنجليزية *"
        categoryAr.Text = ""
        categoryEn.Text = ""
        categoryOrder.Text = "0"
        If brandField.Visible Then categoryBrand.SelectedIndex = 0
        editorTitle.Text = "إضافة تصنيف"
        categoryEditor.Attributes.Remove("data-open-editor")
        message.Text = ""
    End Sub

    Protected Sub DeleteCategory(sender As Object, e As EventArgs)
        Dim deletingGuide = Not String.IsNullOrEmpty(deleteGuideId.Value)
        Try
            Dim id As Integer
            If Not Integer.TryParse(If(deletingGuide, deleteGuideId.Value, deleteCategoryId.Value), id) OrElse id <= 0 Then Throw New ArgumentException("اختر عنصرًا للحذف.")
            Dim actorParameter = InformationPagesData.P("@Actor", SqlDbType.Int, Actor)
            Dim idParameter = InformationPagesData.P("@ID", SqlDbType.Int, id)
            If deletingGuide Then
                If Not CurrentCategory.HasValue Then Throw New ArgumentException("اختر التصنيف.")
                InformationPagesData.Query("dbo.SystemGuide_Delete", actorParameter, idParameter,
                    InformationPagesData.P("@CategoryID", SqlDbType.Int, CurrentCategory.Value))
            Else
                InformationPagesData.Query("dbo.SystemGuide_DeleteCategory", actorParameter, idParameter,
                    InformationPagesData.P("@ParentID", SqlDbType.Int, CurrentCategory))
            End If
        Catch ex As Exception
            ShowError(message, ex)
            BindCategories()
            Return
        End Try
        Response.Redirect(CategoryUrl() & If(CurrentCategory.HasValue, "&", "?") & "saved=" & If(deletingGuide, "guideDeleted", "deleted"), False)
        Context.ApplicationInstance.CompleteRequest()
    End Sub

    Protected Function GuideCreationMode() As String
        If Object.Equals(ViewState("AddingGuide"), True) AndAlso ViewState("EditGuideID") Is Nothing Then Return "guide"
        Return ""
    End Function

    Protected Function CreationLevels() As String
        Return SystemGuideCreation.RenderLevels(Actor)
    End Function

    Protected Sub SaveCategory(sender As Object, e As EventArgs)
        Dim createMode = Request.Form("guideCreateMode")
        If createMode = "guide" OrElse createMode = "category" Then
            ViewState.Remove("EditCategoryID")
            ViewState.Remove("EditGuideID")
            ViewState("AddingGuide") = (createMode = "guide")
            editorTitle.Text = If(createMode = "guide", "إضافة دليل عمل", addCategory.Text)
            labelAr.Text = If(createMode = "guide", "اسم الدليل بالعربية *", "اسم التصنيف بالعربية *")
            labelEn.Text = If(createMode = "guide", "اسم الدليل بالإنجليزية *", "اسم التصنيف بالإنجليزية *")
        End If
        Dim addingGuide = Object.Equals(ViewState("AddingGuide"), True)
        If addingGuide AndAlso Not CurrentCategory.HasValue Then Throw New HttpException(400, "اختر التصنيف.")
        Try
            Dim position As Integer
            Dim arabicName = categoryAr.Text.Trim(), englishName = categoryEn.Text.Trim()
            If Not Integer.TryParse(categoryOrder.Text, position) OrElse position < 0 Then Throw New ArgumentException("أدخل ترتيبًا صحيحًا.")
            If arabicName.Length = 0 OrElse englishName.Length = 0 OrElse arabicName.Length > 200 OrElse englishName.Length > 200 Then Throw New ArgumentException("أدخل الاسم بالعربية والإنجليزية، بحد أقصى 200 حرف لكل اسم.")
            Dim actorParameter = InformationPagesData.P("@Actor", SqlDbType.Int, Actor)
            Dim arabicParameter = InformationPagesData.P("@NameAr", SqlDbType.NVarChar, arabicName, 200)
            Dim englishParameter = InformationPagesData.P("@NameEn", SqlDbType.NVarChar, englishName, 200)
            Dim orderParameter = InformationPagesData.P("@SortOrder", SqlDbType.Int, position)
            If addingGuide AndAlso ViewState("EditGuideID") IsNot Nothing Then
                InformationPagesData.Query("dbo.SystemGuide_UpdateBasic", actorParameter, arabicParameter, englishParameter, orderParameter,
                    InformationPagesData.P("@CategoryID", SqlDbType.Int, CurrentCategory.Value),
                    InformationPagesData.P("@ID", SqlDbType.Int, CInt(ViewState("EditGuideID"))))
            ElseIf addingGuide AndAlso Request.Form("guideContentMode") = "content" Then
                CreateGuideWithContent(arabicName, englishName, position, actorParameter, arabicParameter, englishParameter, orderParameter,
                    InformationPagesData.P("@CategoryID", SqlDbType.Int, CurrentCategory.Value))
            ElseIf addingGuide Then
                SystemGuideCreation.CreateWithLevels(Request, Actor, "guide", "dbo.SystemGuide_CreateBasic", actorParameter, arabicParameter, englishParameter, orderParameter,
                    InformationPagesData.P("@CategoryID", SqlDbType.Int, CurrentCategory.Value))
            Else
                Dim brandId As Integer? = Nothing
                If Not CurrentCategory.HasValue Then
                    Dim selectedBrand As Integer
                    If Not Integer.TryParse(categoryBrand.SelectedValue, selectedBrand) OrElse selectedBrand <= 0 Then
                        Throw New ArgumentException("اختر العلامة التجارية للتصنيف الرئيسي.")
                    End If
                    brandId = selectedBrand
                End If
                Dim parameters As SqlParameter() = {actorParameter, arabicParameter, englishParameter, orderParameter,
                    InformationPagesData.P("@ID", SqlDbType.Int, If(ViewState("EditCategoryID") Is Nothing, 0, CInt(ViewState("EditCategoryID")))),
                    InformationPagesData.P("@ParentID", SqlDbType.Int, CurrentCategory),
                    InformationPagesData.P("@BrandID", SqlDbType.Int, brandId)}
                If ViewState("EditCategoryID") Is Nothing Then
                    SystemGuideCreation.CreateWithLevels(Request, Actor, "category", "dbo.SystemGuide_SaveCategory", parameters)
                Else
                    InformationPagesData.Query("dbo.SystemGuide_SaveCategory", parameters)
                End If
            End If
        Catch ex As Exception
            categoryEditor.Attributes("data-open-editor") = "true"
            ShowError(editorMessage, ex)
            Return
        End Try
        Response.Redirect(CategoryUrl() & If(CurrentCategory.HasValue, "&", "?") & "saved=" & If(addingGuide, "guide", "1"), False)
        Context.ApplicationInstance.CompleteRequest()
    End Sub

    Private Sub CreateGuideWithContent(arabicName As String, englishName As String, position As Integer, ParamArray parameters As SqlParameter())
        Dim detailsAr = SystemGuideSections.CleanRequiredDetails(initialDetailsAr.Text)
        Dim detailsEn = InformationPagesData.CleanGuideHtml(initialDetailsEn.Text)
        Dim uploads As New SystemGuideUploads(initialImages.PostedFiles, initialVideos.PostedFiles)
        Dim levels = SystemGuideCreation.ReadLevels(Request)
        Dim storedPaths As New List(Of String)
        Try
            Using connection As New SqlConnection(Global.System.Configuration.ConfigurationManager.ConnectionStrings("Prosto_ERP_ConnectionConnection").ConnectionString)
                connection.Open()
                Using transaction = connection.BeginTransaction(), guide As New SqlCommand("dbo.SystemGuide_CreateBasic", connection, transaction)
                    guide.CommandType = CommandType.StoredProcedure
                    guide.Parameters.AddRange(parameters)
                    Dim guideId = Convert.ToInt32(guide.ExecuteScalar())
                    SystemGuideCreation.SaveLevels(connection, transaction, Actor, "guide", guideId, levels)
                    Using section As New SqlCommand("dbo.SystemGuide_CreateSection", connection, transaction)
                        section.CommandType = CommandType.StoredProcedure
                        section.Parameters.AddRange({
                            InformationPagesData.P("@Actor", SqlDbType.Int, Actor),
                            InformationPagesData.P("@GuideID", SqlDbType.Int, guideId),
                            InformationPagesData.P("@TitleAr", SqlDbType.NVarChar, arabicName, 200),
                            InformationPagesData.P("@TitleEn", SqlDbType.NVarChar, englishName, 200),
                            InformationPagesData.P("@SortOrder", SqlDbType.Int, position),
                            InformationPagesData.P("@DetailsAr", SqlDbType.NVarChar, detailsAr, -1),
                            InformationPagesData.P("@DetailsEn", SqlDbType.NVarChar, detailsEn, -1)})
                        Dim sectionId = Convert.ToInt32(section.ExecuteScalar())
                        SystemGuideCreation.SaveLevels(connection, transaction, Actor, "section", sectionId, levels)
                        uploads.Save(connection, transaction, guideId, sectionId, storedPaths)
                    End Using
                    transaction.Commit()
                End Using
            End Using
        Catch
            SystemGuideUploads.RemoveUncommitted(storedPaths)
            Throw
        End Try
    End Sub
End Class


Friend NotInheritable Class SystemGuideCreation
    Friend Shared Function RenderLevels(actor As Integer) As String
        Dim rows = InformationPagesData.Query("dbo.SystemGuide_Levels", InformationPagesData.P("@Actor", SqlDbType.Int, actor))
        If rows.Rows.Count = 0 Then Return "<p class=""text-muted"">لا توجد مستويات. <a href=""Levels.aspx"">أضف مستوى</a> ثم أعد فتح النموذج.</p>"
        Dim html As New System.Text.StringBuilder()
        For Each row As DataRow In rows.Rows
            Dim id = CInt(row("ID"))
            Dim label = HttpUtility.HtmlEncode(CStr(row("NameAr")) & " · " & CStr(row("NameEn")))
            html.Append("<label class=""form-check d-flex align-items-center gap-2 border rounded p-3 mb-2""><input class=""form-check-input m-0"" type=""checkbox"" name=""guideCreationLevel"" value=""").
                Append(id).Append("""><span dir=""auto"">").Append(label).Append("</span></label>")
        Next
        Return html.ToString()
    End Function

    Friend Shared Function ReadLevels(request As HttpRequest) As String
        Dim values = request.Form.GetValues("guideCreationLevel")
        If values Is Nothing Then Throw New ArgumentException("حدد مستوى واحدًا على الأقل قبل الحفظ.")
        Dim levels As New System.Xml.Linq.XElement("levels")
        Dim ids As New System.Collections.Generic.HashSet(Of Integer)
        For Each value In values
            Dim id As Integer
            If Not Integer.TryParse(value, id) OrElse id <= 0 Then Throw New ArgumentException("اختيار المستويات غير صالح.")
            If ids.Add(id) Then levels.Add(New System.Xml.Linq.XElement("level", New System.Xml.Linq.XAttribute("id", id)))
        Next
        Return levels.ToString(System.Xml.Linq.SaveOptions.DisableFormatting)
    End Function

    Friend Shared Sub CreateWithLevels(request As HttpRequest, actor As Integer, kind As String, procedure As String, ParamArray parameters As SqlParameter())
        Dim levels = ReadLevels(request)
        Using connection As New SqlConnection(Global.System.Configuration.ConfigurationManager.ConnectionStrings("Prosto_ERP_ConnectionConnection").ConnectionString)
            connection.Open()
            Using transaction = connection.BeginTransaction(), command As New SqlCommand(procedure, connection, transaction)
                command.CommandType = CommandType.StoredProcedure
                command.Parameters.AddRange(parameters)
                Dim id = Convert.ToInt32(command.ExecuteScalar())
                SaveLevels(connection, transaction, actor, kind, id, levels)
                transaction.Commit()
            End Using
        End Using
    End Sub

    Friend Shared Sub SaveLevels(connection As SqlConnection, transaction As SqlTransaction, actor As Integer, kind As String, id As Integer, levels As String)
        If id <= 0 Then Throw New InvalidOperationException("The creation procedure did not return an ID.")
        Using command As New SqlCommand("dbo.SystemGuide_SetLevels", connection, transaction)
            command.CommandType = CommandType.StoredProcedure
            command.Parameters.AddRange({
                InformationPagesData.P("@Actor", SqlDbType.Int, actor),
                InformationPagesData.P("@Kind", SqlDbType.VarChar, kind, 8),
                InformationPagesData.P("@TargetID", SqlDbType.Int, id),
                InformationPagesData.P("@Levels", SqlDbType.Xml, levels)})
            command.ExecuteNonQuery()
        End Using
    End Sub
End Class

Public Class SystemGuideMedia
    Inherits InformationPagesPage

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        RequireAdmin()
        ContentManagementData.RequireAdmin(Actor)
        Dim parameters = MediaRangeParameters(Request)
        parameters.Add(InformationPagesData.P("@ID", SqlDbType.Int, PageID))
        Dim rows = InformationPagesData.Query("dbo.SystemGuide_GetMedia", parameters.ToArray())
        If rows.Rows.Count = 0 Then Throw New HttpException(404, "الملف غير موجود.")
        WriteMedia(Request, Response, rows.Rows(0))
    End Sub

    Friend Shared Function MediaRangeParameters(request As HttpRequest) As List(Of SqlParameter)
        Dim parameters As New List(Of SqlParameter)
        If request.QueryString("preview") <> "1" Then Return parameters
        Dim range = Global.System.Text.RegularExpressions.Regex.Match(If(request.Headers("Range"), ""), "\Abytes=(\d*)-(\d*)\z")
        If Not range.Success Then Return parameters

        Dim first = range.Groups(1).Value, last = range.Groups(2).Value
        Dim start As Long, finish As Long, suffix As Long
        If first.Length = 0 AndAlso Long.TryParse(last, suffix) AndAlso suffix > 0 Then
            parameters.Add(InformationPagesData.P("@RangeSuffix", SqlDbType.BigInt, suffix))
        ElseIf first.Length > 0 AndAlso Long.TryParse(first, start) AndAlso
               (last.Length = 0 OrElse Long.TryParse(last, finish)) Then
            parameters.Add(InformationPagesData.P("@RangeStart", SqlDbType.BigInt, Math.Min(start, Long.MaxValue - 1)))
            If last.Length > 0 Then parameters.Add(InformationPagesData.P("@RangeEnd", SqlDbType.BigInt, finish))
        Else
            ' The database returns metadata only for an unsatisfiable range.
            parameters.Add(InformationPagesData.P("@RangeStart", SqlDbType.BigInt, Long.MaxValue - 1))
        End If
        Return parameters
    End Function

    Friend Shared Sub WriteMedia(Request As HttpRequest, Response As HttpResponse, file As DataRow)
        Dim mediaType = CStr(file("MediaType"))
        Dim preview = Request.QueryString("preview") = "1" AndAlso
            (mediaType = "image/jpeg" OrElse mediaType = "image/png" OrElse mediaType = "image/gif" OrElse mediaType = "image/webp" OrElse mediaType = "video/mp4" OrElse mediaType = "video/webm")
        Response.BufferOutput = False
        Response.ContentType = mediaType
        Response.AddHeader("X-Content-Type-Options", "nosniff")
        Response.AddHeader("Content-Disposition", If(preview, "inline", "attachment") & "; filename*=UTF-8''" & Uri.EscapeDataString(CStr(file("FileName"))))

        If file.Table.Columns.Contains("StorageKey") AndAlso Not file.IsNull("StorageKey") Then
            Dim path = If(file.Table.Columns.Contains("StoragePath") AndAlso Not file.IsNull("StoragePath"),
                          FileManagerStorage.PhysicalPath(FileManagerStorage.Guides, CStr(file("StoragePath"))),
                          StoragePath(CStr(file("StorageKey"))))
            Dim info As New Global.System.IO.FileInfo(path)
            If Not info.Exists Then Throw New HttpException(404, "الملف غير موجود.")
            Dim length = info.Length
            Dim first As Long = 0, last As Long = length - 1
            If preview AndAlso mediaType.StartsWith("video/", StringComparison.Ordinal) Then
                Response.AddHeader("Accept-Ranges", "bytes")
                Dim range = MediaRangeParameters(Request)
                For Each parameter In range
                    Select Case parameter.ParameterName
                        Case "@RangeStart" : first = CLng(parameter.Value)
                        Case "@RangeEnd" : last = Math.Min(last, CLng(parameter.Value))
                        Case "@RangeSuffix" : first = Math.Max(0L, length - CLng(parameter.Value))
                    End Select
                Next
                If first > last Then
                    Response.StatusCode = 416
                    Response.TrySkipIisCustomErrors = True
                    Response.AddHeader("Content-Range", "bytes */" & length)
                    Return
                End If
                If range.Count > 0 Then
                    Response.StatusCode = 206
                    Response.AddHeader("Content-Range", "bytes " & first & "-" & last & "/" & length)
                End If
            End If
            Dim count = last - first + 1
            Response.AddHeader("Content-Length", count.ToString(Global.System.Globalization.CultureInfo.InvariantCulture))
            If Request.HttpMethod <> "HEAD" Then Response.TransmitFile(path, first, count)
            Return
        End If

        If preview AndAlso mediaType.StartsWith("video/", StringComparison.Ordinal) Then
            Response.AddHeader("Accept-Ranges", "bytes")
            Dim total = If(file.Table.Columns.Contains("TotalBytes"), CLng(file("TotalBytes")), 0L)
            If file.IsNull("Payload") Then
                Response.StatusCode = 416
                Response.TrySkipIisCustomErrors = True
                Response.AddHeader("Content-Range", "bytes */" & total)
                Return
            End If
            If Global.System.Text.RegularExpressions.Regex.IsMatch(If(Request.Headers("Range"), ""), "\Abytes=\d*-\d*\z") Then
                Response.StatusCode = 206
                Response.AddHeader("Content-Range", "bytes " & CLng(file("FirstByte")) & "-" & CLng(file("LastByte")) & "/" & total)
            End If
        End If

        Dim payload = DirectCast(file("Payload"), Byte())
        Response.AddHeader("Content-Length", payload.Length.ToString(Global.System.Globalization.CultureInfo.InvariantCulture))
        Response.OutputStream.Write(payload, 0, payload.Length)
    End Sub

    Friend Shared Function StoragePath(key As String) As String
        Dim id As Guid
        If Not Guid.TryParseExact(key, "N", id) Then Throw New HttpException(404, "الملف غير موجود.")
        Return Global.System.IO.Path.Combine(System.Web.Hosting.HostingEnvironment.MapPath("~/App_Data/SystemGuideMedia"), id.ToString("N"))
    End Function
End Class
