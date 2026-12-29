Imports System.Data
Imports System.Linq
Imports System.Web.UI
Imports Store = Prosto_ERP_ClassLibrary.Prosto_ERP_DataClassesDataContext

' One unit of work for the legacy catalogue procedures, including bulk operations.
Public NotInheritable Class AdminRecords
    Implements IDisposable
    Private ReadOnly db As Store
    Private ReadOnly current As Page
    Private ReadOnly owned As IDbTransaction
    Private ReadOnly entity As String
    Private ReadOnly parentColumn As String

    Public Sub New(page As Page, context As Store)
        db = context
        current = page
        entity = SystemAdministrationUI.Definition(page).Manage.Split("/"c)(2)
        Select Case entity
            Case "Users"
                entity = "UsersMembers"
            Case "Branches"
                parentColumn = "BrandID"
            Case "Departments"
                parentColumn = "BranchID"
            Case "JobTitles"
                parentColumn = "DepartmentID"
            Case "JobTitle_Items"
                parentColumn = "JobTitle_ID"
            Case "Brands", "Shift", "Genders", "Nationalities", "Users_Types", "JobTitle_Items_Types"
            Case Else
                Throw New InvalidOperationException()
        End Select
        If db.Transaction Is Nothing Then
            If db.Connection.State <> ConnectionState.Open Then db.Connection.Open()
            owned = db.Connection.BeginTransaction(IsolationLevel.ReadCommitted)
            db.Transaction = owned
        End If
    End Sub

    Public Shared Function Warn(page As Page, message As String) As Boolean
        ScriptManager.RegisterStartupScript(page,page.GetType(),"admin-warning",
            "window.AdminForms && AdminForms.warn(" & SystemAdministrationUI.Json(message) & ");",True)
        Return False
    End Function

    Private Function Exists(query As String, ParamArray args As Object()) As Boolean
        Return db.ExecuteQuery(Of Integer)("SELECT CASE WHEN EXISTS(" & query & ") THEN 1 ELSE 0 END",args).Single() = 1
    End Function

    Public Function Valid(id As Integer, ar As String, en As String, Optional parent As Integer = 0, Optional tool As String = Nothing) As Boolean
        If String.IsNullOrWhiteSpace(ar) OrElse String.IsNullOrWhiteSpace(en) Then Return Warn(current,"أدخل الاسم بالعربية والإنجليزية.")
        Dim match = "SELECT 1 FROM dbo.[" & entity & "] WITH (UPDLOCK,HOLDLOCK) WHERE IsDeleted=0 AND ID<>{0} AND "
        If parentColumn IsNot Nothing Then
            If parent <= 0 Then Return Warn(current,"أكمل اختيار الهيكل التنظيمي.")
            Dim source = If(entity="Branches","Brands",If(entity="Departments","Branches",If(entity="JobTitles","Departments","JobTitles")))
            If entity = "Branches" Then
                If Not Exists("SELECT 1 FROM dbo.Brands WITH (HOLDLOCK) WHERE ID={0} AND ISNULL(IsDeleted,0)=0 AND IsActive=1",parent) Then Return Warn(current,"اختر علامة تجارية فعّالة.")
            ElseIf Not Exists("SELECT 1 FROM dbo.[" & source & "] WITH (HOLDLOCK) WHERE ID={0} AND IsDeleted=0 AND (IsActive=1 OR EXISTS(SELECT 1 FROM dbo.[" & entity & "] WHERE ID={1} AND " & parentColumn & "={0}))",parent,id) Then
                Return Warn(current,"الارتباط المحدد غير متاح. راجع الاختيار.")
            End If
            match &= parentColumn & "={3} AND "
        End If
        Dim duplicate As Boolean
        If entity="JobTitle_Items" AndAlso Not String.IsNullOrWhiteSpace(tool) Then
            duplicate = Exists(match & "LTRIM(RTRIM(Tool_Number))={4}",id,ar,en,parent,tool.Trim())
        Else
            duplicate = Exists(match & "(LTRIM(RTRIM(Title_Ar))={1} OR LTRIM(RTRIM(Title_En))={2})",id,ar.Trim(),en.Trim(),parent)
        End If
        If duplicate Then Return Warn(current,If(entity="JobTitle_Items" AndAlso Not String.IsNullOrWhiteSpace(tool),"رقم الأداة مستخدم في هذه المحطة.","الاسم العربي أو الإنجليزي مستخدم ضمن النطاق المحدد.") & " لم تُحفظ أي تغييرات.")
        Return True
    End Function

    Public Function Employee(id As Integer, login As String, number As Integer, role As Integer, brand As Integer?, branch As Integer?, dept As Integer?, job As Integer?, shift As Integer?, gender As Integer?, nationality As Integer?) As Boolean
        If number<=0 OrElse String.IsNullOrWhiteSpace(login) Then Return Warn(current,"أدخل رقمًا وظيفيًا صالحًا واسم مستخدم.")
        If Exists("SELECT 1 FROM dbo.UsersMembers WITH(UPDLOCK,HOLDLOCK) WHERE ID<>{0} AND IsDeleted=0 AND (UserName={1} OR Employee_Number={2})", id,login.Trim(),number) Then Return Warn(current,"الرقم الوظيفي أو اسم المستخدم مسجّل مسبقًا.")
        If Not Linked(id,"Users_Types","Type",role) OrElse Not Linked(id,"Brands","Brand_ID",brand) OrElse
            Not Linked(id,"Branches","Branch_ID",branch,"BrandID",brand) OrElse Not Linked(id,"Departments","Department_ID",dept,"BranchID",branch) OrElse
            Not Linked(id,"JobTitles","JobTitle_ID",job,"DepartmentID",dept) OrElse Not Linked(id,"Shift","Shif_ID",shift) OrElse
            Not Linked(id,"Genders","Gender",gender) OrElse Not Linked(id,"Nationalities","Nationality",nationality) Then
            Return Warn(current,"راجع البيانات الوظيفية. يجب أن تكون الخيارات الجديدة فعالة ومرتبطة بالجهة المحددة.")
        End If
        Return True
    End Function

    Private Function Linked(id As Integer, table As String, column As String, value As Integer?, Optional parent As String="", Optional parentID As Integer?=Nothing) As Boolean
        If Not value.HasValue Then Return True
        Return Exists("SELECT 1 FROM dbo.[" & table & "] WITH(HOLDLOCK) WHERE ID={0} AND IsDeleted=0 " &
            If(parent="",""," AND " & parent & "={2}") &
            " AND (IsActive=1 OR EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID={1} AND [" & column & "]={0}))", value.Value,id,parentID.GetValueOrDefault())
    End Function

    Private Function HasBusinessLinks(id As Integer) As Boolean
        Dim tests As String()
        Select Case entity
            Case "Brands"
                tests = {
                    "HR_Vacations_Types WITH(HOLDLOCK) WHERE BrandID={0} AND Is_Deleted=0", "HR_Leaves_Types WITH(HOLDLOCK) WHERE BrandID={0} AND Is_Deleted=0",
                    "HR_Workflows WITH(HOLDLOCK) WHERE BrandID={0}", "HR_Requests WITH(HOLDLOCK) WHERE BrandID={0}", "HR_BrandHolidays WITH(HOLDLOCK) WHERE BrandID={0}",
                    "SystemGuideCategories WITH(HOLDLOCK) WHERE BrandID={0}", "SystemGuides WITH(HOLDLOCK) WHERE BrandID={0}",
                    "News WITH(HOLDLOCK) WHERE Brand_ID={0} AND IsDeleted=0", "Circulars WITH(HOLDLOCK) WHERE BrandID={0}",
                    "Information_Page_Brands b WITH(HOLDLOCK) JOIN dbo.Information_Pages p WITH(HOLDLOCK) ON p.ID=b.PageID WHERE b.BrandID={0} AND p.IsDeleted=0",
                    "SupportTypes WITH(HOLDLOCK) WHERE BrandID={0} AND IsDeleted=0", "SupportRequests WITH(HOLDLOCK) WHERE BrandID={0}",
                    "CRM_Account_Brands b WITH(HOLDLOCK) JOIN dbo.CRM_Accounts a WITH(HOLDLOCK) ON a.ID=b.Account_ID WHERE b.Brand_ID={0} AND a.Is_Deleted=0",
                    "CRM_Accounts WITH(HOLDLOCK) WHERE Brand_ID={0} AND Is_Deleted=0", "EmailNotificationSettings WITH(HOLDLOCK) WHERE BrandID={0}",
                    "Correspondence_Policy WITH(HOLDLOCK) WHERE BrandID={0}"}
            Case "Branches"
                tests = {"HR_Workflow_Branches WITH(HOLDLOCK) WHERE BranchID={0}", "HR_Requests WITH(HOLDLOCK) WHERE BranchID={0}",
                    "SupportRequests WITH(HOLDLOCK) WHERE BranchID={0}", "CRM_Accounts WITH(HOLDLOCK) WHERE Branch_ID={0} AND Is_Deleted=0",
                    "CRM_Account_Branches b WITH(HOLDLOCK) JOIN dbo.CRM_Accounts a WITH(HOLDLOCK) ON a.ID=b.Account_ID WHERE b.Branch_ID={0} AND a.Is_Deleted=0"}
            Case "Shift"
                tests = {"HR_Requests WITH(HOLDLOCK) WHERE ShiftID={0}"}
            Case "UsersMembers"
                tests = {"HR_Requests WITH(HOLDLOCK) WHERE ApplicantID={0} OR AlternateID={0}", "HR_Request_Recipients WITH(HOLDLOCK) WHERE UserID={0}",
                    "Correspondence_Threads WITH(HOLDLOCK) WHERE SenderID={0} OR ReceiverID={0}", "SupportRequests WITH(HOLDLOCK) WHERE OwnerID={0} AND Customer=0",
                    "SystemGuideLevelLinks WITH(HOLDLOCK) WHERE EmployeeID={0}"}
            Case Else
                Return False
        End Select
        ' Only constant schema fragments above; the record ID is always a parameter.
        Dim checks = tests.Select(Function(t) "SELECT 1 FROM dbo." & t)
        Return Exists(String.Join(" UNION ALL ", checks), id)
    End Function

    Public Function CanDelete(id As Integer) As Boolean
        If Not Exists("SELECT 1 FROM dbo.[" & entity & "] WITH(UPDLOCK,HOLDLOCK) WHERE ID={0} AND ISNULL(IsDeleted,0)=0",id) Then Return Warn(current,"السجل غير موجود أو تم حذفه مسبقًا.")
        Dim refs As String = ""
        Select Case entity
            Case "Brands"
                refs="Branches.BrandID UsersMembers.Brand_ID"
                If Exists("SELECT 1 FROM dbo.BranchTypeBrands s WITH(HOLDLOCK) JOIN dbo.BranchTypes t WITH(HOLDLOCK) ON s.TypeID=t.ID WHERE s.BrandID={0} AND t.Archived=0",id) Then Return Warn(current,"العلامة مرتبطة بأنواع أفرع. راجع إتاحة الأنواع أولًا.")
                If Exists("SELECT 1 FROM dbo.AcademyStructure WITH(HOLDLOCK) WHERE BrandID={0} AND Archived=0",id) Then Return Warn(current,"العلامة مرتبطة بمناطق أو تعريفات الهيكل التنظيمي.")
                If Exists("SELECT 1 FROM dbo.AttendanceIntegrationSettings WITH(HOLDLOCK) WHERE BrandID={0}",id) Then Return Warn(current,"العلامة مرتبطة بإعدادات التكامل.")
            Case "Branches"
                refs="Departments.BranchID UsersMembers.Branch_ID"
            Case "Departments"
                refs="JobTitles.DepartmentID UsersMembers.Department_ID"
            Case "JobTitles"
                refs="JobTitle_Items.JobTitle_ID UsersMembers.JobTitle_ID"
            Case "JobTitle_Items_Types"
                refs="JobTitle_Items.ItemTypeID"
            Case "Shift"
                refs="UsersMembers.Shif_ID"
            Case "Genders"
                refs="UsersMembers.Gender"
            Case "Nationalities"
                refs="UsersMembers.Nationality"
            Case "Users_Types"
                refs="UsersMembers.Type"
            Case "UsersMembers"
                If id=SessionManager.GetInstance.Users.UserID Then Return Warn(current,"لا يمكن حذف الحساب الحالي.")
                If Exists("SELECT 1 FROM dbo.HR_Requests r WITH(HOLDLOCK) WHERE r.Status='pending' AND (r.ApplicantID={0} OR EXISTS(SELECT 1 FROM dbo.HR_Request_Recipients c WHERE c.RequestID=r.ID AND c.UserID={0}))",id) Then Return Warn(current,"الحساب مرتبط بطلبات إجازة أو مغادرة معلّقة.")
        End Select
        If HasBusinessLinks(id) Then Return Warn(current,"لا يمكن حذف السجل لارتباطه ببيانات أخرى. يمكنك إيقافه بدلًا من حذفه.")
        For Each link In refs.Split(New Char() {" "c}, StringSplitOptions.RemoveEmptyEntries)
            Dim parts = link.Split("."c)
            If Exists("SELECT 1 FROM dbo.[" & parts(0) & "] WITH(HOLDLOCK) WHERE [" & parts(1) & "]={0} AND IsDeleted=0",id) Then Return Warn(current,"لا يمكن حذف السجل لارتباطه بسجلات أخرى. راجع الارتباطات أولًا.")
        Next
        Return True
    End Function

    Public Sub Record(id As Integer, operation As String)
        If id<=0 Then Throw New InvalidOperationException("Missing record identifier.")
        If entity="Branches" AndAlso operation="delete" Then
            SetRegion(id,0)
            db.ExecuteCommand("INSERT dbo.BranchTypeEvents(TypeID,BranchID,Actor,Operation) SELECT TypeID,BranchID,{1},'unlink' FROM dbo.BranchTypeLinks WHERE BranchID={0}; DELETE dbo.BranchTypeLinks WHERE BranchID={0}",id,SessionManager.GetInstance.Users.UserID)
        End If
        db.ExecuteCommand("INSERT dbo.SystemAdminEvents(Entity,RecordID,Operation,ActorID) VALUES({0},{1},{2},{3})",entity,id,operation,SessionManager.GetInstance.Users.UserID)
    End Sub

    Public Function Added(ar As String, Optional parent As Integer=0) As Integer
        Dim sql="SELECT TOP(1) ID FROM dbo.[" & entity & "] WHERE IsDeleted=0 AND LTRIM(RTRIM(Title_Ar))={0}" &
            If(parentColumn Is Nothing,""," AND " & parentColumn & "={1}") & " ORDER BY ID DESC"
        Dim id = db.ExecuteQuery(Of Integer)(sql,ar.Trim(),parent).First()
        Record(id,"create")
        Return id
    End Function

    Public Class RegionOption
        Public Property ID As Integer
        Public Property NameAr As String
        Public Property BranchID As Integer
    End Class

    Public Shared Sub FillBranchTypes(list As WebControls.DropDownList, brand As String, Optional branch As Integer=0)
        list.Items.Clear()
        Dim brandId As Integer
        list.Items.Add(New WebControls.ListItem("-- اختر العلامة التجارية أولًا --",""))
        If Not Integer.TryParse(brand,brandId) OrElse brandId<=0 Then Return
        list.Items(0).Text="-- اختر نوع الفرع --"
        Using context As New Store()
            Dim rows=context.ExecuteQuery(Of RegionOption)("SELECT t.ID,t.NameAr,ISNULL(l.BranchID,0) BranchID FROM dbo.BranchTypes t LEFT JOIN dbo.BranchTypeLinks l ON l.TypeID=t.ID AND l.BranchID={0} WHERE t.Active=1 AND t.Archived=0 AND (t.AllBrands=1 OR EXISTS(SELECT 1 FROM dbo.BranchTypeBrands s WHERE s.TypeID=t.ID AND s.BrandID={1})) ORDER BY t.SortOrder,t.NameAr",branch,brandId)
            For Each item In rows
                list.Items.Add(New WebControls.ListItem(item.NameAr,item.ID.ToString()) With {.Selected=branch>0 AndAlso branch=item.BranchID})
            Next
        End Using
    End Sub

    Public Function ValidBranchType(typeId As Integer,brandId As Integer) As Boolean
        If typeId<=0 OrElse Not Exists("SELECT 1 FROM dbo.BranchTypes t WITH(HOLDLOCK) WHERE t.ID={0} AND t.Active=1 AND t.Archived=0 AND (t.AllBrands=1 OR EXISTS(SELECT 1 FROM dbo.BranchTypeBrands s WITH(HOLDLOCK) WHERE s.TypeID=t.ID AND s.BrandID={1}))",typeId,brandId) Then Return Warn(current,"اختر نوع فرع فعّال متاح للعلامة التجارية.")
        Return True
    End Function

    Public Sub SetBranchType(branch As Integer,typeId As Integer)
        db.ExecuteCommand("IF NOT EXISTS(SELECT 1 FROM dbo.BranchTypeLinks WITH(UPDLOCK,HOLDLOCK) WHERE BranchID={0} AND TypeID={1})
            BEGIN
              UPDATE dbo.BranchTypeLinks SET TypeID={1} WHERE BranchID={0};
              IF @@ROWCOUNT=0 INSERT dbo.BranchTypeLinks(BranchID,TypeID) VALUES({0},{1});
              INSERT dbo.BranchTypeEvents(TypeID,BranchID,Actor,Operation) VALUES({1},{0},{2},'assign');
            END",branch,typeId,SessionManager.GetInstance.Users.UserID)
    End Sub

    Public Shared Function BranchRegions(context As Store) As Dictionary(Of Integer, RegionOption)
        Return context.ExecuteQuery(Of RegionOption)("SELECT r.ID,r.NameAr,c.BranchID FROM dbo.AcademyStructure c JOIN dbo.AcademyStructure r ON r.ID=c.ParentID AND r.BrandID=c.BrandID JOIN dbo.Branches b ON b.ID=c.BranchID AND b.BrandID=c.BrandID WHERE c.Kind='coverage' AND c.Archived=0 AND c.Active=1 AND r.Kind='region' AND r.Archived=0 AND r.Active=1").ToDictionary(Function(x) x.BranchID)
    End Function

    Public Shared Sub FillRegions(brand As String, list As WebControls.DropDownList, Optional branch As Integer=0)
        Dim brandID As Integer
        list.Items.Clear()
        list.Items.Add(New WebControls.ListItem("-- اختر العلامة التجارية أولًا --",""))
        If Not Integer.TryParse(brand,brandID) Then Return
        Using context As New Store()
            Dim rows=context.ExecuteQuery(Of RegionOption)("SELECT r.ID,r.NameAr,ISNULL(c.BranchID,0) BranchID FROM dbo.AcademyStructure r LEFT JOIN dbo.AcademyStructure c ON c.ParentID=r.ID AND c.Kind='coverage' AND c.BranchID={1} AND c.Archived=0 AND c.Active=1 WHERE r.Kind='region' AND r.Active=1 AND r.Archived=0 AND r.BrandID={0} ORDER BY r.SortOrder,r.NameAr",brandID,branch).ToList()
            list.Items(0).Text=If(rows.Count=0,"لا توجد مناطق فعالة لهذه العلامة","-- اختر المنطقة --")
            For Each item In rows
                list.Items.Add(New WebControls.ListItem(item.NameAr,item.ID.ToString()) With {.Selected=branch>0 AndAlso branch=item.BranchID})
            Next
        End Using
    End Sub

    Public Function ValidRegion(brand As Integer, region As Integer) As Boolean
        If region<=0 OrElse Not Exists("SELECT 1 FROM dbo.AcademyStructure WITH(HOLDLOCK) WHERE Kind='region' AND Active=1 AND Archived=0 AND ID={0} AND BrandID={1}",region,brand) Then Return Warn(current,"اختر منطقة فعالة تابعة للعلامة التجارية.")
        Return True
    End Function

    Public Sub SetRegion(branch As Integer, region As Integer)
        db.ExecuteCommand("EXEC dbo.SetBranchRegion {0},{1},{2}",SessionManager.GetInstance.Users.UserID,branch,region)
    End Sub

    Public Sub Commit()
        If owned IsNot Nothing Then owned.Commit()
    End Sub

    Public Sub Dispose() Implements IDisposable.Dispose
        If owned IsNot Nothing Then
            owned.Dispose()
            db.Transaction=Nothing
        End If
    End Sub
End Class
