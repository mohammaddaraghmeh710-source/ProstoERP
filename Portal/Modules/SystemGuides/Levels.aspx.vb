Imports System.Data
Imports System.Globalization
Imports System.Linq
Imports System.Web
Imports System.Web.UI.WebControls
Imports System.Xml.Linq

Public Class SystemGuideLevels
    Inherits InformationPagesPage

    Protected WithEvents catalog, accountPicker, assignment, emptyLevels, noChoices, deleteLevelModal, deleteAction As Panel
    Protected WithEvents backLink As HyperLink
    Protected WithEvents notice, levelHeading, pickerHeading, targetHeading, assignmentHint As Literal
    Protected WithEvents levelRows As Repeater
    Protected WithEvents nameAr, nameEn, sortOrder As TextBox
    Protected WithEvents accounts As CheckBoxList
    Protected WithEvents emptyAccounts As Panel
    Protected WithEvents choices As CheckBoxList
    Protected WithEvents saveAssignment As Button
    Protected WithEvents accountTabs As PlaceHolder
    Protected WithEvents singleTab, groupTab As HyperLink
    Protected WithEvents singleAccount As DropDownList
    Protected WithEvents singlePicker, groupPicker, assignmentFooter As Panel
    Protected WithEvents pickerHint As Literal

    Private kind As String
    Private targetId, editId As Integer
    Private groupMode As Boolean

    Protected Overrides Sub OnInit(e As EventArgs)
        MyBase.OnInit(e)
        RequireAdmin()
        ContentManagementData.RequireAdmin(Actor)
    End Sub

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        kind = If(Request.QueryString("kind"), "")
        targetId = QueryNumber("target")
        editId = QueryNumber("edit")
        If kind.Length > 0 AndAlso Not {"category", "guide", "section", "employee", "customer"}.Contains(kind) Then
            Throw New HttpException(404, "العنصر المطلوب غير موجود.")
        End If
        Dim isAccount = kind = "employee" OrElse kind = "customer"
        catalog.Visible = kind.Length = 0
        groupMode = isAccount AndAlso targetId = 0 AndAlso Request.QueryString("mode") = "group"
        accountTabs.Visible = isAccount
        accountPicker.Visible = isAccount
        assignment.Visible = (kind.Length > 0 AndAlso targetId > 0) OrElse groupMode
        If Not (catalog.Visible OrElse accountPicker.Visible OrElse assignment.Visible) OrElse
            (catalog.Visible AndAlso targetId > 0) OrElse (Not catalog.Visible AndAlso editId > 0) Then
            Throw New HttpException(404, "العنصر المطلوب غير موجود.")
        End If

        Dim contextKey = kind & ":" & Number(targetId) & ":" & Number(editId) & ":" & groupMode.ToString()
        If IsPostBack AndAlso Not String.Equals(Convert.ToString(ViewState("GuideLevelContext")), contextKey, StringComparison.Ordinal) Then
            Throw New HttpException(400, "رابط المستويات غير صحيح.")
        End If
        ViewState("GuideLevelContext") = contextKey
        backLink.NavigateUrl = If(catalog.Visible, "Manage.aspx", "Levels.aspx")
        deleteLevelModal.Visible = catalog.Visible AndAlso editId > 0
        deleteAction.Visible = deleteLevelModal.Visible

        If catalog.Visible Then
            levelHeading.Text = If(editId = 0, "إضافة مستوى", "تعديل المستوى")
            If Not IsPostBack AndAlso editId > 0 Then LoadLevel()
        ElseIf isAccount Then
            backLink.Text = "العودة إلى المستويات"
            pickerHeading.Text = If(kind = "employee", "اختر الموظف", "اختر العميل")
            singleTab.Text = If(kind = "employee", "مستويات موظف واحد", "مستويات عميل واحد")
            groupTab.Text = If(kind = "employee", "مستويات مجموعة موظفين", "مستويات مجموعة عملاء")
            singleTab.NavigateUrl = "Levels.aspx?kind=" & kind
            groupTab.NavigateUrl = singleTab.NavigateUrl & "&mode=group"
            Dim activeTab = If(groupMode, groupTab, singleTab)
            activeTab.CssClass = "nav-link active"
            activeTab.Attributes("aria-current") = "page"
            pickerHint.Text = If(groupMode, "حدّد الحسابات المطلوبة، ثم اختر المستويات أدناه. يحتفظ البحث باختياراتك.", "اختر حسابًا لعرض مستوياته الحالية وتعديلها.")
            singlePicker.Visible = Not groupMode
            groupPicker.Visible = groupMode
            If Not IsPostBack Then BindAccounts()
            If groupMode Then
                targetHeading.Text = "المستويات المشتركة للحسابات المحددة"
                assignmentHint.Text = "سيستبدل الحفظ المستويات الحالية لكل الحسابات المحددة بالمستويات التي تختارها هنا."
            ElseIf targetId > 0 Then
                Dim data = Targets(targetId)
                If data.Rows.Count = 0 Then Throw New HttpException(404, "العنصر المطلوب غير موجود.")
                targetHeading.Text = "تحديد مستويات " & TargetName(data.Rows(0), targetId)
                assignmentHint.Text = "عدّل المستويات التي يمكن لهذا الحساب الاطلاع عليها."
            End If
            If assignment.Visible AndAlso Not IsPostBack Then BindChoices()
        Else
            Dim data = Targets(targetId)
            If data.Rows.Count = 0 Then Throw New HttpException(404, "العنصر المطلوب غير موجود.")
            Dim target = data.Rows(0)
            targetHeading.Text = "تحديد مستويات " & TargetName(target, targetId)
            assignmentHint.Text = If(isAccount,
                "اختر المستويات التي يمكن لهذا الحساب الاطلاع عليها.",
                "في صفحة دليل العمل للموظف والعميل، يجب أن يطابق الحساب مستوى محددًا لهذا العنصر ولكل عنصر أعلى منه. العناصر التي لا تُحدد لها مستويات لا تظهر في تلك الصفحة.")
            SetTargetBackLink(target.Field(Of Integer?)("ParentID"))
            If Not IsPostBack Then BindChoices()
        End If
        If Not IsPostBack Then
            Select Case Request.QueryString("saved")
                Case "1"
                    notice.Text = "<div class=""alert alert-success"" role=""status"">تم الحفظ.</div>"
                Case "deleted"
                    notice.Text = "<div class=""alert alert-success"" role=""status"">تم حذف المستوى.</div>"
            End Select
        End If
    End Sub

    Protected Overrides Sub OnPreRender(e As EventArgs)
        If catalog.Visible AndAlso Not Response.IsRequestBeingRedirected Then
            Dim data = Levels()
            levelRows.DataSource = data
            levelRows.DataBind()
            emptyLevels.Visible = data.Rows.Count = 0
        End If
        MyBase.OnPreRender(e)
    End Sub

    Private Function ActorParameter() As SqlClient.SqlParameter
        Return InformationPagesData.P("@Actor", SqlDbType.Int, Actor)
    End Function

    Private Function Targets(Optional id As Integer? = Nothing) As DataTable
        Return InformationPagesData.Query("dbo.SystemGuide_LevelTargets", ActorParameter(),
            InformationPagesData.P("@Kind", SqlDbType.VarChar, kind, 8),
            InformationPagesData.P("@TargetID", SqlDbType.Int, id))
    End Function

    Private Function Levels(Optional id As Integer? = Nothing) As DataTable
        Return InformationPagesData.Query("dbo.SystemGuide_Levels", ActorParameter(),
            InformationPagesData.P("@Kind", SqlDbType.VarChar, If(id.HasValue, kind, Nothing), 8),
            InformationPagesData.P("@TargetID", SqlDbType.Int, id))
    End Function

    Private Sub LoadLevel()
        Dim level = Levels().AsEnumerable().FirstOrDefault(Function(row) row.Field(Of Integer)("ID") = editId)
        If level Is Nothing Then Throw New HttpException(404, "المستوى غير موجود.")
        nameAr.Text = level.Field(Of String)("NameAr")
        nameEn.Text = level.Field(Of String)("NameEn")
        sortOrder.Text = Number(level.Field(Of Integer)("SortOrder"))
    End Sub

    Private Sub BindAccounts()
        Dim records = Targets()
        If Not groupMode Then
            singleAccount.Items.Add(New ListItem("اختر الحساب", ""))
            For Each row As DataRow In records.Rows
                Dim id = row.Field(Of Integer)("ID")
                singleAccount.Items.Add(New ListItem(TargetName(row, id) & " · #" & Number(id), Number(id)))
            Next
            Dim selected = singleAccount.Items.FindByValue(Number(targetId))
            If selected IsNot Nothing Then selected.Selected = True
            emptyAccounts.Visible = records.Rows.Count = 0
            singleAccount.Enabled = Not emptyAccounts.Visible
            Return
        End If
        For Each row As DataRow In records.Rows
            Dim id = row.Field(Of Integer)("ID")
            accounts.Items.Add(New ListItem(HttpUtility.HtmlEncode(TargetName(row, id) & " · #" & Number(id)), Number(id)))
        Next
        emptyAccounts.Visible = records.Rows.Count = 0
        accounts.Visible = Not emptyAccounts.Visible
    End Sub

    Protected Sub SingleAccount_Changed(sender As Object, e As EventArgs)
        If Not accountPicker.Visible OrElse groupMode Then Return
        Dim id As Integer
        Dim url = "Levels.aspx?kind=" & kind
        If Integer.TryParse(singleAccount.SelectedValue, id) AndAlso id > 0 Then
            url &= "&target=" & Number(id) & "#accountLevels"
        End If
        RedirectTo(url)
    End Sub

    Private Function SelectedAccounts() As String()
        Return accounts.Items.Cast(Of ListItem)().Where(Function(item) item.Selected).Select(Function(item) item.Value).ToArray()
    End Function

    Private Sub BindChoices()
        choices.Items.Clear()
        For Each row As DataRow In Levels(If(targetId > 0, CType(targetId, Integer?), Nothing)).Rows
            Dim label = row.Field(Of String)("NameAr") & " · " & row.Field(Of String)("NameEn")
            choices.Items.Add(New ListItem(HttpUtility.HtmlEncode(label), Number(row.Field(Of Integer)("ID"))) With {
                .Selected = row.Field(Of Boolean)("Selected")})
        Next
        noChoices.Visible = choices.Items.Count = 0
        saveAssignment.Visible = Not noChoices.Visible
        assignmentFooter.Visible = saveAssignment.Visible
    End Sub

    Private Sub SetTargetBackLink(parent As Integer?)
        Select Case kind
            Case "category", "guide"
                backLink.NavigateUrl = If(parent.HasValue, "Manage.aspx?category=" & Number(parent.GetValueOrDefault()), "Manage.aspx")
            Case "section"
                backLink.NavigateUrl = "Sections.aspx?id=" & Number(parent.GetValueOrDefault()) & "#guide-section-" & Number(targetId)
            Case Else
                backLink.Text = "العودة إلى الحسابات"
                backLink.NavigateUrl = "Levels.aspx?kind=" & kind
        End Select
    End Sub

    Private Shared Function TargetName(row As DataRow, id As Integer) As String
        Dim ar = Convert.ToString(row("NameAr")).Trim()
        Dim en = Convert.ToString(row("NameEn")).Trim()
        If ar.Length > 0 AndAlso en.Length > 0 AndAlso ar <> en Then Return ar & " · " & en
        Return If(ar.Length > 0, ar, If(en.Length > 0, en, "#" & Number(id)))
    End Function

    Private Shared Function Number(value As Integer) As String
        Return value.ToString(CultureInfo.InvariantCulture)
    End Function

    Protected Sub SaveLevel_Click(sender As Object, e As EventArgs)
        If Not catalog.Visible Then Throw New HttpException(400, "رابط المستوى غير صحيح.")
        Try
            Dim position As Integer
            Dim ar = nameAr.Text.Trim(), en = nameEn.Text.Trim()
            If ar.Length = 0 OrElse en.Length = 0 OrElse ar.Length > 200 OrElse en.Length > 200 OrElse
                Not Integer.TryParse(sortOrder.Text, position) OrElse position < 0 Then
                Throw New ArgumentException("أدخل الاسمين بحد أقصى 200 حرف لكل اسم، وترتيبًا غير سالب.")
            End If
            InformationPagesData.Query("dbo.SystemGuide_SaveLevel", ActorParameter(),
                InformationPagesData.P("@ID", SqlDbType.Int, editId),
                InformationPagesData.P("@NameAr", SqlDbType.NVarChar, ar, 200),
                InformationPagesData.P("@NameEn", SqlDbType.NVarChar, en, 200),
                InformationPagesData.P("@SortOrder", SqlDbType.Int, position))
            RedirectTo("Levels.aspx?saved=1")
        Catch ex As Exception
            ShowError(notice, ex)
        End Try
    End Sub

    Protected Sub DeleteLevel_Click(sender As Object, e As EventArgs)
        If Not deleteAction.Visible Then Throw New HttpException(400, "رابط المستوى غير صحيح.")
        Try
            InformationPagesData.Query("dbo.SystemGuide_SaveLevel", ActorParameter(),
                InformationPagesData.P("@ID", SqlDbType.Int, editId),
                InformationPagesData.P("@Delete", SqlDbType.Bit, True))
            RedirectTo("Levels.aspx?saved=deleted")
        Catch ex As Exception
            ShowError(notice, ex)
        End Try
    End Sub

    Protected Sub SaveAssignment_Click(sender As Object, e As EventArgs)
        If Response.IsRequestBeingRedirected Then Return
        If Not assignment.Visible Then Throw New HttpException(400, "رابط المستويات غير صحيح.")
        Try
            Dim selected As New XElement("levels", choices.Items.Cast(Of ListItem)().
                Where(Function(item) item.Selected).
                Select(Function(item) New XElement("level", New XAttribute("id", item.Value))))
            If groupMode Then
                Dim accountIds = SelectedAccounts()
                If accountIds.Length = 0 Then Throw New ArgumentException("اختر حسابًا واحدًا على الأقل.")
                If Not selected.HasElements Then Throw New ArgumentException("اختر مستوى واحدًا على الأقل.")
                Dim targets As New XElement("targets", accountIds.Select(Function(id) New XElement("account", New XAttribute("id", id))))
                InformationPagesData.Query("dbo.SystemGuide_SetAccountLevelsBatch", ActorParameter(),
                    InformationPagesData.P("@Kind", SqlDbType.VarChar, kind, 8),
                    InformationPagesData.P("@Targets", SqlDbType.Xml, targets.ToString(SaveOptions.DisableFormatting)),
                    InformationPagesData.P("@Levels", SqlDbType.Xml, selected.ToString(SaveOptions.DisableFormatting)))
                RedirectTo("Levels.aspx?kind=" & kind & "&mode=group&saved=1")
                Return
            End If
            InformationPagesData.Query("dbo.SystemGuide_SetLevels", ActorParameter(),
                InformationPagesData.P("@Kind", SqlDbType.VarChar, kind, 8),
                InformationPagesData.P("@TargetID", SqlDbType.Int, targetId),
                InformationPagesData.P("@Levels", SqlDbType.Xml, selected.ToString(SaveOptions.DisableFormatting)))
            RedirectTo("Levels.aspx?kind=" & kind & "&target=" & Number(targetId) & "&saved=1")
        Catch ex As Exception
            ShowError(notice, ex)
        End Try
    End Sub

    Private Sub RedirectTo(url As String)
        Response.Redirect(url, False)
        Context.ApplicationInstance.CompleteRequest()
    End Sub
End Class
