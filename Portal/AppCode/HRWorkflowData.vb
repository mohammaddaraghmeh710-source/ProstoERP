Imports System.Data
Imports System.Data.SqlClient
Imports System.Linq
Imports System.Web
Imports System.Web.Script.Serialization

Public Class HRWorkflowStep
    Public Property kind As String
    Public Property target As String
    Public Property skipAbsent As Boolean = True
    Public Property skipUnavailable As Boolean
    Public Property skipMissing As Boolean
End Class
Public Class HRWorkflowRule
    Public Property role As String
    Public Property steps As List(Of HRWorkflowStep)
End Class
Public Class HRWorkflowModel
    Public Property id As Integer
    Public Property version As Integer
    Public Property kind As String
    Public Property brand As String
    Public Property name As String
    Public Property notes As String
    Public Property active As Boolean
    Public Property branches As String()
    Public Property types As String()
    Public Property rules As List(Of HRWorkflowRule)
End Class

Public NotInheritable Class HRWorkflowData
    Private Shared ReadOnly Property Serializer As JavaScriptSerializer
        Get
            Return New JavaScriptSerializer With {.MaxJsonLength = 500000}
        End Get
    End Property
    Private Shared Function Connection() As SqlConnection
        Return New SqlConnection(Global.System.Configuration.ConfigurationManager.ConnectionStrings("Prosto_ERP_ConnectionConnection").ConnectionString)
    End Function
    Private Shared Function Q(cn As SqlConnection, tx As SqlTransaction, sql As String, ParamArray args As Object()) As DataTable
        Using cmd As New SqlCommand(sql, cn, tx)
            For i As Integer = 0 To args.Length - 1
                cmd.Parameters.AddWithValue("@p" & i, If(args(i), DBNull.Value))
            Next
            Dim result As New DataTable
            Using adapter As New SqlDataAdapter(cmd)
                adapter.Fill(result)
            End Using
            Return result
        End Using
    End Function
    Private Shared Sub Admin(cn As SqlConnection, tx As SqlTransaction, actor As Integer)
        If Q(cn, tx, "SELECT ID FROM dbo.UsersMembers WITH(HOLDLOCK) WHERE ID=@p0 AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0", actor).Rows.Count <> 1 Then Throw New HttpException(403, "هذه الصفحة لمدير النظام فقط.")
    End Sub
    Public Shared Sub RequireKind(kind As String)
        If kind <> "vacation" AndAlso kind <> "leave" Then Throw New ArgumentException("نوع المسار غير صحيح.")
    End Sub
    Private Shared Function TypeTable(kind As String) As String
        RequireKind(kind)
        Return If(kind = "vacation", "dbo.HR_Vacations_Types", "dbo.HR_Leaves_Types")
    End Function
    Private Shared Function TypeColumn(kind As String) As String
        Return If(kind = "vacation", "VacationTypeID", "LeaveTypeID")
    End Function
    Private Shared Function Listing(cn As SqlConnection, tx As SqlTransaction, kind As String) As List(Of HRWorkflowModel)
        Dim rows As New List(Of HRWorkflowModel)
        For Each r As DataRow In Q(cn, tx, "SELECT * FROM dbo.HR_Workflows WHERE Kind=@p0 ORDER BY Name,ID", kind).Rows
            Dim id = CInt(r("ID"))
            rows.Add(New HRWorkflowModel With {.id = id, .version = CInt(r("Version")), .kind = kind, .brand = CStr(r("BrandID")), .name = CStr(r("Name")), .notes = CStr(r("Notes")), .active = CBool(r("IsActive")), .rules = Serializer.Deserialize(Of List(Of HRWorkflowRule))(CStr(r("RulesJson"))), .branches = Q(cn, tx, "SELECT BranchID FROM dbo.HR_Workflow_Branches WHERE WorkflowID=@p0 ORDER BY BranchID", id).Rows.Cast(Of DataRow).Select(Function(x) CStr(x(0))).ToArray(), .types = Q(cn, tx, "SELECT " & TypeColumn(kind) & " FROM dbo.HR_Workflow_Types WHERE WorkflowID=@p0 ORDER BY ID", id).Rows.Cast(Of DataRow).Select(Function(x) CStr(x(0))).ToArray()})
        Next
        Return rows
    End Function
    Public Shared Function Load(actor As Integer, kind As String) As Object
        RequireKind(kind)
        Using cn = Connection()
            cn.Open()
            Admin(cn, Nothing, actor)
            Return New With {
                .rows = Listing(cn, Nothing, kind),
                .brands = ContentManagementData.Records(Q(cn, Nothing, "SELECT CONVERT(varchar(12),ID) id,Title_Ar name FROM dbo.Brands WHERE IsActive=1 AND ISNULL(IsDeleted,0)=0 ORDER BY Title_Ar")),
                .branches = ContentManagementData.Records(Q(cn, Nothing, "SELECT CONVERT(varchar(12),b.ID) id,b.Title_Ar name,CONVERT(varchar(12),b.BrandID) brand FROM dbo.Branches b JOIN dbo.Brands a ON a.ID=b.BrandID WHERE b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0 AND a.IsActive=1 AND ISNULL(a.IsDeleted,0)=0 ORDER BY b.Title_Ar")),
                .types = ContentManagementData.Records(Q(cn, Nothing, "SELECT CONVERT(varchar(12),ID) id,Name_AR name,Core_ID core,CONVERT(varchar(12),BrandID) brand FROM " & TypeTable(kind) & " WHERE Is_Active=1 AND ISNULL(Is_Deleted,0)=0 ORDER BY Sort_Order,ID")),
                .roles = ContentManagementData.Records(Q(cn, Nothing, "SELECT CONVERT(varchar(12),ID) id,Title_Ar name FROM dbo.Users_Types WHERE IsActive=1 AND ISNULL(IsDeleted,0)=0 AND ID<>7 ORDER BY Item_Order,ID")),
                .employees = ContentManagementData.Records(Q(cn, Nothing, "SELECT CONVERT(varchar(12),u.ID) id,u.FullName_Ar name,CONVERT(varchar(12),u.Branch_ID) branch,CONVERT(varchar(12),u.Brand_ID) brand,u.IsHR hr FROM dbo.UsersMembers u WHERE u.Type<>7 AND u.IsActive=1 AND ISNULL(u.IsDeleted,0)=0 ORDER BY u.FullName_Ar"))}
        End Using
    End Function
    Private Shared Function Positive(value As String) As Integer
        Dim number As Integer
        If Not Integer.TryParse(value, number) OrElse number <= 0 Then Throw New ArgumentException("معرّف غير صحيح.")
        Return number
    End Function
    Private Shared Sub Check(condition As Boolean, message As String)
        If Not condition Then Throw New ArgumentException(message)
    End Sub
    ' One lookup per distinct approval scope, using the same resolver as submission.
    Private Shared Function Coverage(cn As SqlConnection, tx As SqlTransaction, model As HRWorkflowModel, ByRef missing As Integer, ByRef total As Integer) As Object
        Dim staff = Q(cn, tx, "SELECT ID,Branch_ID,Brand_ID,Type,Shif_ID,Department_ID,IsHR FROM dbo.UsersMembers WHERE Brand_ID=@p0 AND IsActive=1 AND ISNULL(IsDeleted,0)=0 AND Type<>7 ORDER BY FullName_Ar,ID", Positive(model.brand))
        Dim lookup = staff.Rows.Cast(Of DataRow).ToLookup(Function(u) CStr(u("Branch_ID").ToString()) & ":" & u("Type").ToString())
        Dim groups As New List(Of Object), targets As New List(Of Integer()), cache As New Dictionary(Of String, Integer)
        For Each branch In model.branches
            For Each rule In model.rules
                Dim people As New List(Of Object)
                For Each person In lookup(branch & ":" & rule.role)
                    Dim route As New List(Of Integer), skips As New List(Of Integer), covered = True
                    For Each stage In rule.steps
                        Dim scope = stage.kind & ":" & stage.target
                        Select Case stage.kind
                            Case "role"
                                If stage.target <> "1" Then scope &= ":" & branch
                                If stage.target = "3" Then scope &= ":" & person("Shif_ID").ToString()
                                If stage.target = "6" Then scope &= ":" & person("Department_ID").ToString()
                            Case "employee"
                                If stage.target = person("ID").ToString() Then scope &= ":self"
                            Case "hr"
                                If CBool(person("IsHR")) Then scope &= ":" & person("ID").ToString()
                        End Select
                        Dim idx As Integer
                        If Not cache.TryGetValue(scope, idx) Then
                            Dim rows = HRRequestData.CandidateIDs(cn, tx, person, stage)
                            idx = targets.Count
                            targets.Add(rows.Rows.Cast(Of DataRow).Select(Function(u) CInt(u("ID"))).ToArray())
                            cache.Add(scope, idx)
                        End If
                        route.Add(idx)
                        If targets(idx).Length = 0 Then
                            If stage.kind <> "hr" AndAlso HRRequestData.CanEnter(cn, tx, person, stage) Then
                                skips.Add(route.Count - 1)
                            Else
                                covered = False
                            End If
                        End If
                    Next
                    If Not covered Then missing += 1
                    total += 1
                    people.Add(New With {.id = CInt(person("ID")), .route = route, .skips = skips, .covered = covered})
                Next
                groups.Add(New With {.branch = branch, .role = rule.role, .people = people})
            Next
        Next
        Return New With {.groups = groups, .targets = targets, .missing = missing, .total = total}
    End Function

    Public Shared Function Save(actor As Integer, model As HRWorkflowModel, Optional previewOnly As Boolean = False) As Object
        If model Is Nothing Then Throw New ArgumentException("بيانات المسار مطلوبة.")
        RequireKind(model.kind)
        model.name = If(model.name, "").Trim() : model.notes = If(model.notes, "").Trim()
        ' Compare canonical database identifiers, so alternate numeric spellings cannot bypass overlap checks.
        model.brand = Positive(model.brand).ToString(Global.System.Globalization.CultureInfo.InvariantCulture)
        If model.branches IsNot Nothing Then model.branches = model.branches.Select(Function(x) Positive(x).ToString(Global.System.Globalization.CultureInfo.InvariantCulture)).ToArray()
        If model.types IsNot Nothing Then model.types = model.types.Select(Function(x) Positive(x).ToString(Global.System.Globalization.CultureInfo.InvariantCulture)).ToArray()
        Check(model.id >= 0 AndAlso model.name.Length > 0 AndAlso model.name.Length <= 120 AndAlso model.notes.Length <= 1000, "تحقق من اسم المسار والوصف.")
        Check(model.branches IsNot Nothing AndAlso model.branches.Length > 0 AndAlso model.branches.Length <= 500 AndAlso model.branches.Distinct().Count() = model.branches.Length, "اختر أفرع المسار دون تكرار.")
        Check(model.types IsNot Nothing AndAlso model.types.Length > 0 AndAlso model.types.Length <= 200 AndAlso model.types.Distinct().Count() = model.types.Length, "اختر أنواع الطلبات دون تكرار.")
        Check(model.rules IsNot Nothing AndAlso model.rules.Count > 0 AndAlso model.rules.Count <= 20, "أضف قواعد التوجيه.")
        Dim brand = Positive(model.brand)
        Using cn = Connection()
            cn.Open()
            Using tx = cn.BeginTransaction(IsolationLevel.Serializable)
                ' One transaction-scoped lock serializes overlap decisions, including changes of state/brand.
                Q(cn, tx, "DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource='HR_Workflows_Write',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=15000; IF @r<0 THROW 51450,'Workflow is busy.',1;")
                Admin(cn, tx, actor)
                Check(Q(cn, tx, "SELECT ID FROM dbo.Brands WHERE ID=@p0 AND IsActive=1 AND ISNULL(IsDeleted,0)=0", brand).Rows.Count = 1, "العلامة التجارية غير متاحة.")
                Dim existing = Listing(cn, tx, model.kind), old = existing.FirstOrDefault(Function(x) x.id = model.id)
                If model.id > 0 AndAlso (old Is Nothing OrElse old.version <> model.version) Then Throw New HttpException(409, "تم تعديل المسار أو لم يعد متاحًا. أعد تحميل الصفحة.")
                For Each b In model.branches
                    Check(Q(cn, tx, "SELECT ID FROM dbo.Branches WHERE ID=@p0 AND BrandID=@p1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0", Positive(b), brand).Rows.Count = 1, "أحد الأفرع غير متاح أو لا يتبع العلامة التجارية.")
                Next
                For Each t In model.types
                    Check(Q(cn, tx, "SELECT ID FROM " & TypeTable(model.kind) & " WHERE ID=@p0 AND (BrandID IS NULL OR BrandID=@p1) AND Is_Active=1 AND ISNULL(Is_Deleted,0)=0", Positive(t), brand).Rows.Count = 1, "أحد أنواع الطلبات غير متاح.")
                Next
                Dim roleIDs As New HashSet(Of String)
                For Each rule In model.rules
                    Check(rule IsNot Nothing, "قاعدة توجيه غير صحيحة.")
                    rule.role = Positive(rule.role).ToString(Global.System.Globalization.CultureInfo.InvariantCulture)
                    Check(rule IsNot Nothing AndAlso roleIDs.Add(rule.role), "لا يمكن تكرار نوع مقدم الطلب.")
                    Check(Q(cn, tx, "SELECT ID FROM dbo.Users_Types WHERE ID=@p0 AND ID<>7 AND IsActive=1 AND ISNULL(IsDeleted,0)=0", Positive(rule.role)).Rows.Count = 1, "نوع مقدم الطلب غير متاح.")
                    Check(rule.steps IsNot Nothing AndAlso rule.steps.Count > 0 AndAlso rule.steps.Count <= 20, "حدد من خطوة إلى عشرين خطوة لكل قاعدة.")
                    Dim seen As New HashSet(Of String)
                    For Each stepItem In rule.steps
                        Check(stepItem IsNot Nothing, "خطوة اعتماد غير صحيحة.")
                        If stepItem.kind = "role" OrElse stepItem.kind = "employee" Then stepItem.target = Positive(stepItem.target).ToString(Global.System.Globalization.CultureInfo.InvariantCulture)
                        Check(stepItem IsNot Nothing AndAlso {"role", "employee", "hr"}.Contains(stepItem.kind) AndAlso seen.Add(stepItem.kind & ":" & stepItem.target), "جهة اعتماد غير صحيحة أو مكررة.")
                        Select Case stepItem.kind
                            Case "role"
                                Check(stepItem.target <> rule.role, "لا يمكن توجيه الطلب إلى نوع المستخدم مقدم الطلب.")
                                Check(Q(cn, tx, "SELECT ID FROM dbo.Users_Types WHERE ID=@p0 AND ID<>7 AND IsActive=1 AND ISNULL(IsDeleted,0)=0", Positive(stepItem.target)).Rows.Count = 1, "نوع المستخدم المسؤول غير متاح.")
                            Case "employee"
                                Dim employee = Q(cn, tx, "SELECT ID FROM dbo.UsersMembers WHERE ID=@p0 AND Brand_ID=@p1 AND Type<>7 AND IsActive=1 AND ISNULL(IsDeleted,0)=0", Positive(stepItem.target), brand)
                                Check(employee.Rows.Count = 1 OrElse (stepItem.skipUnavailable AndAlso Q(cn, tx, "SELECT ID FROM dbo.UsersMembers WHERE ID=@p0 AND Brand_ID=@p1 AND Type<>7", Positive(stepItem.target), brand).Rows.Count=1), "الموظف المسؤول غير متاح ضمن العلامة التجارية.")
                            Case "hr"
                                Check(stepItem.target = "any", "جهة HR غير صحيحة.")
                                If model.active AndAlso Not previewOnly Then Check(Q(cn, tx, "SELECT TOP(1) ID FROM dbo.UsersMembers WHERE Brand_ID=@p0 AND IsHR=1 AND Type<>7 AND IsActive=1 AND ISNULL(IsDeleted,0)=0", brand).Rows.Count = 1, "حدد موظف HR فعالًا ضمن العلامة التجارية قبل تفعيل المسار، أو احفظه موقوفًا.")
                        End Select
                    Next
                    Check(rule.steps.Last().kind = "hr", "يجب أن تنتهي كل قاعدة بخطوة HR.")
                Next
                Dim conflict = existing.FirstOrDefault(Function(x) x.id <> model.id AndAlso x.active AndAlso x.branches.Intersect(model.branches).Any() AndAlso x.types.Intersect(model.types).Any())
                If previewOnly OrElse model.active Then
                    Dim missing As Integer = 0, total As Integer = 0
                    Dim report = Coverage(cn, tx, model, missing, total)
                    If previewOnly Then
                        tx.Commit()
                        Return New With {.report = report, .conflict = If(conflict Is Nothing, "", conflict.name)}
                    End If
                    Check(conflict Is Nothing, "يوجد مسار فعال لنفس الفرع ونوع الطلب. غيّر الربط أو أوقف المسار المتداخل.")
                    Check(total > 0, "لا يوجد مقدمو طلبات فعّالون ضمن النطاق. يمكنك حفظ المسار موقوفًا.")
                    Check(missing = 0, "تعذر تفعيل المسار. يوجد " & missing & " من مقدّمي الطلبات دون مسؤول مؤهل في إحدى المراحل. أعد الفحص أو احفظ المسار موقوفًا.")
                End If
                Dim rules = Serializer.Serialize(model.rules)
                If model.id = 0 Then
                    model.id = CInt(Q(cn, tx, "INSERT dbo.HR_Workflows(Kind,BrandID,Name,Notes,IsActive,RulesJson,AddedUser,ModifiedUser) OUTPUT INSERTED.ID VALUES(@p0,@p1,@p2,@p3,@p4,@p5,@p6,@p6)", model.kind, brand, model.name, model.notes, model.active, rules, actor).Rows(0)(0))
                    model.version = 1
                Else
                    Q(cn, tx, "UPDATE dbo.HR_Workflows SET BrandID=@p1,Name=@p2,Notes=@p3,IsActive=@p4,RulesJson=@p5,ModifiedUser=@p6,ModifiedUtc=SYSUTCDATETIME(),Version=Version+1 WHERE ID=@p0; DELETE dbo.HR_Workflow_Branches WHERE WorkflowID=@p0; DELETE dbo.HR_Workflow_Types WHERE WorkflowID=@p0", model.id, brand, model.name, model.notes, model.active, rules, actor)
                    model.version += 1
                End If
                For Each b In model.branches
                    Q(cn, tx, "INSERT dbo.HR_Workflow_Branches(WorkflowID,BranchID) VALUES(@p0,@p1)", model.id, Positive(b))
                Next
                For Each t In model.types
                    Q(cn, tx, "INSERT dbo.HR_Workflow_Types(WorkflowID," & TypeColumn(model.kind) & ") VALUES(@p0,@p1)", model.id, Positive(t))
                Next
                Q(cn, tx, "INSERT dbo.HR_Workflow_Audit(WorkflowID,ActorID,BeforeJson,AfterJson) VALUES(@p0,@p1,@p2,@p3)", model.id, actor, If(old Is Nothing, Nothing, Serializer.Serialize(old)), Serializer.Serialize(model))
                tx.Commit()
                Return New With {.id = model.id, .version = model.version}
            End Using
        End Using
    End Function
    Public Shared Function IsHR(employee As Integer) As Boolean
        Using cn = Connection()
            cn.Open()
            Dim rows = Q(cn, Nothing, "SELECT IsHR FROM dbo.UsersMembers WHERE ID=@p0", employee)
            Return rows.Rows.Count = 1 AndAlso CBool(rows.Rows(0)(0))
        End Using
    End Function
    ' Shares the employee editor's connection/transaction; the account and flag succeed or roll back together.
    Public Shared Sub SetIsHR(cn As SqlConnection, tx As SqlTransaction, actor As Integer, employee As Integer, value As Boolean)
        Admin(cn, tx, actor)
        Q(cn, tx, "DECLARE @changes TABLE(EmployeeID int,ActorID int,OldValue bit,NewValue bit); UPDATE dbo.UsersMembers SET IsHR=@p2 OUTPUT inserted.ID,@p0,deleted.IsHR,inserted.IsHR INTO @changes WHERE ID=@p1 AND IsHR<>@p2; INSERT dbo.HR_EmployeeFlag_Audit(EmployeeID,ActorID,OldValue,NewValue) SELECT EmployeeID,ActorID,OldValue,NewValue FROM @changes;", actor, employee, value)
    End Sub
End Class
