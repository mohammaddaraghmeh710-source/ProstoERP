Imports System.Data
Imports System.Data.SqlClient
Imports System.Globalization
Imports System.Linq
Imports System.Security.Cryptography
Imports System.Text
Imports System.Web
Imports System.Web.Script.Serialization

Public Class HRRequestInput
    Public Property kind As String
    Public Property typeID As Integer
    Public Property startDate As String
    Public Property endDate As String
    Public Property leaveDate As String
    Public Property startTime As String
    Public Property endTime As String
    Public Property alternateID As Integer
    Public Property reason As String
    Public Property notes As String
    Public Property phone As String
    Public Property submissionKey As String
End Class
Public Class HRRequestFile
    Public Property originalName As String
    Public Property storedName As String
    Public Property mime As String
    Public Property length As Integer
    Public Property hash As String
End Class
Public NotInheritable Class HRRequestData
    Public Const RoutingMessage As String = "تعذّر توجيه الطلب لعدم توفر مسار موافقة مكتمل أو مسؤول متاح. يرجى التواصل مع الإدارة أو تقديم شكوى."
    Private Shared ReadOnly Property Json As JavaScriptSerializer
        Get
            Return New JavaScriptSerializer With {.MaxJsonLength = 2000000}
        End Get
    End Property
    Private Shared Function Connect() As SqlConnection
        Return New SqlConnection(Global.System.Configuration.ConfigurationManager.ConnectionStrings("Prosto_ERP_ConnectionConnection").ConnectionString)
    End Function
    Private Shared Function Q(cn As SqlConnection, tx As SqlTransaction, text As String, ParamArray values As Object()) As DataTable
        Using cmd As New SqlCommand(text, cn, tx)
            For i As Integer = 0 To values.Length - 1
                cmd.Parameters.AddWithValue("@p" & i, If(values(i), DBNull.Value))
            Next
            Dim dt As New DataTable
            Using adapter As New SqlDataAdapter(cmd)
                adapter.Fill(dt)
            End Using
            Return dt
        End Using
    End Function
    Private Shared Sub Check(ok As Boolean, message As String)
        If Not ok Then Throw New ArgumentException(message)
    End Sub
    Private Shared Function Employee(cn As SqlConnection, tx As SqlTransaction, actor As Integer) As DataRow
        Dim rows = Q(cn, tx, "SELECT * FROM dbo.UsersMembers WITH(HOLDLOCK) WHERE ID=@p0 AND Type<>7 AND IsActive=1 AND ISNULL(IsDeleted,0)=0", actor)
        If rows.Rows.Count <> 1 Then Throw New HttpException(403, "الحساب غير متاح.")
        Return rows.Rows(0)
    End Function
    Private Shared Function Table(kind As String) As String
        HRWorkflowData.RequireKind(kind)
        Return If(kind = "vacation", "dbo.HR_Vacations_Types", "dbo.HR_Leaves_Types")
    End Function
    Private Shared Function Column(kind As String) As String
        HRWorkflowData.RequireKind(kind)
        Return If(kind = "vacation", "VacationTypeID", "LeaveTypeID")
    End Function
    Public Shared Function Today() As DateTime
        Return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Jordan Standard Time")).Date
    End Function
    Public Shared Function Balance(kind As String) As Decimal
        HRWorkflowData.RequireKind(kind)
        Return If(kind = "vacation", 10D, 7D)
    End Function
    Public Shared Function Bootstrap(actor As Integer, kind As String) As Object
        Using cn = Connect()
            cn.Open()
            Dim user = Employee(cn, Nothing, actor)
            Dim profile = Q(cn, Nothing, "SELECT u.FullName_Ar name,u.Employee_Number number,b.Title_Ar branch,d.Title_Ar department,j.Title_Ar job FROM dbo.UsersMembers u LEFT JOIN dbo.Branches b ON b.ID=u.Branch_ID LEFT JOIN dbo.Departments d ON d.ID=u.Department_ID LEFT JOIN dbo.JobTitles j ON j.ID=u.JobTitle_ID WHERE u.ID=@p0", actor)
            Dim choices = Q(cn, Nothing, "SELECT t.ID id,t.Name_AR name,t.AllowPastDate past,t.AllowInsufficientBalance insufficient,t.MaxPastDays pastLimit,t.MinAdvanceDays advance,t.Max_Value maximum,t.RequireAttachment attachment,t.AlternateMode alternate,t.BalanceKind balanceKind,t.IncludeHolidays holidays,w.ID WorkflowID,w.RulesJson FROM " & Table(kind) & " t JOIN dbo.HR_Workflow_Types m ON m." & Column(kind) & "=t.ID JOIN dbo.HR_Workflows w ON w.ID=m.WorkflowID JOIN dbo.HR_Workflow_Branches b ON b.WorkflowID=w.ID JOIN dbo.Branches br ON br.ID=b.BranchID AND br.BrandID=w.BrandID JOIN dbo.Brands a ON a.ID=w.BrandID WHERE t.Is_Active=1 AND ISNULL(t.Is_Deleted,0)=0 AND (t.BrandID IS NULL OR t.BrandID=@p0) AND w.BrandID=@p0 AND w.Kind=@p1 AND w.IsActive=1 AND b.BranchID=@p2 AND br.IsActive=1 AND ISNULL(br.IsDeleted,0)=0 AND a.IsActive=1 AND ISNULL(a.IsDeleted,0)=0 ORDER BY t.Sort_Order,t.ID", user("Brand_ID"), kind, user("Branch_ID"))
            ' Resolve once per workflow. Never expose recipient rules in the employee bootstrap.
            For Each group In choices.Rows.Cast(Of DataRow).GroupBy(Function(r) CInt(r("WorkflowID"))).ToList()
                Dim rules = Json.Deserialize(Of List(Of HRWorkflowRule))(CStr(group.First()("RulesJson")))
                Dim matches = rules.Where(Function(r) r.role = Convert.ToString(user("Type"), CultureInfo.InvariantCulture)).ToList()
                If matches.Count = 1 AndAlso matches(0).steps.Count > 0 AndAlso matches(0).steps.Last().kind = "hr" AndAlso
                    matches(0).steps.All(Function(st) CandidateIDs(cn, Nothing, user, st).Rows.Count > 0 OrElse CanEnter(cn, Nothing, user, st)) Then Continue For
                For Each unusable In group
                    choices.Rows.Remove(unusable)
                Next
            Next
            choices.Columns.Remove("RulesJson")
            choices.Columns.Remove("WorkflowID")
            Dim holidays = Q(cn, Nothing, "SELECT CONVERT(char(10),HolidayDate,23) FROM dbo.HR_BrandHolidays WHERE BrandID=@p0", user("Brand_ID")).Rows.Cast(Of DataRow).Select(Function(dayRow) CStr(dayRow(0))).ToArray()
            Return New With {.pendingDuties = PendingDuties(cn, Nothing, actor), .profile = ContentManagementData.Records(profile)(0), .balance = Balance(kind), .today = Today().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), .holidays = holidays, .types = ContentManagementData.Records(choices), .employees = ContentManagementData.Records(Q(cn, Nothing, "SELECT ID id,FullName_Ar name FROM dbo.UsersMembers WHERE Brand_ID=@p0 AND ID<>@p1 AND Type<>7 AND IsActive=1 AND ISNULL(IsDeleted,0)=0 ORDER BY FullName_Ar", user("Brand_ID"), actor))}
        End Using
    End Function
    Private Shared Function ParseDate(value As String) As DateTime
        Dim parsed As DateTime
        Check(DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, parsed), "أدخل تاريخًا صحيحًا.")
        Return parsed
    End Function
    Private Shared Function ParseTime(value As String) As TimeSpan
        Dim parsed As DateTime
        Check(DateTime.TryParseExact(value, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, parsed), "أدخل وقتًا صحيحًا.")
        Return parsed.TimeOfDay
    End Function
    Public Shared Function Hash(value As String) As String
        Using sha = SHA256.Create()
            Return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant()
        End Using
    End Function
    Private Shared Sub WriteLock(cn As SqlConnection, tx As SqlTransaction)
        Q(cn, tx, "DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource='HR_Workflows_Write',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=15000; IF @r<0 THROW 51450,'HR is busy.',1;")
    End Sub
    Friend Shared Function CandidateIDs(cn As SqlConnection, tx As SqlTransaction, applicant As DataRow, stepItem As HRWorkflowStep) As DataTable
        Dim brand = applicant("Brand_ID"), branch = applicant("Branch_ID"), actor = CInt(applicant("ID"))
        Select Case stepItem.kind
            Case "employee"
                Return Q(cn, tx, "SELECT ID,FullName_Ar FROM dbo.UsersMembers WITH(HOLDLOCK) WHERE ID=@p0 AND ID<>@p1 AND Brand_ID=@p2 AND IsActive=1 AND ISNULL(IsDeleted,0)=0 AND Type<>7", CInt(stepItem.target), actor, brand)
            Case "hr"
                Return Q(cn, tx, "SELECT ID,FullName_Ar FROM dbo.UsersMembers WITH(HOLDLOCK) WHERE Brand_ID=@p0 AND IsHR=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0 AND Type<>7 AND ID<>@p1", brand, actor)
            Case "role"
                Dim roleID As Integer
                If Not Integer.TryParse(stepItem.target, roleID) OrElse roleID = 7 Then Throw New ArgumentException(RoutingMessage)
                ' System administrators are global; organizational roles follow the applicant branch, and shift managers the shift.
                Return Q(cn, tx, "SELECT u.ID,u.FullName_Ar FROM dbo.UsersMembers u WITH(HOLDLOCK) JOIN dbo.Users_Types t ON t.ID=u.Type AND t.IsActive=1 AND ISNULL(t.IsDeleted,0)=0 WHERE u.Type=@p0 AND u.ID<>@p1 AND u.IsActive=1 AND ISNULL(u.IsDeleted,0)=0 AND (@p0=1 OR (u.Brand_ID=@p2 AND u.Branch_ID=@p3)) AND (@p0<>3 OR (@p4 IS NOT NULL AND u.Shif_ID=@p4)) AND (@p0<>6 OR (@p5 IS NOT NULL AND u.Department_ID=@p5))", roleID, actor, brand, branch, applicant("Shif_ID"), applicant("Department_ID"))
            Case Else
                Throw New ArgumentException(RoutingMessage)
        End Select
    End Function
    Private Shared Function UnavailableRole(cn As SqlConnection, tx As SqlTransaction, person As DataRow, st As HRWorkflowStep) As Boolean
        If st.kind <> "role" Then Return False
        Return Q(cn, tx, "SELECT TOP(1) ID FROM dbo.UsersMembers WHERE Type=@p0 AND ID<>@p1 AND (@p0=1 OR (Brand_ID=@p2 AND Branch_ID=@p3)) AND (@p0<>3 OR Shif_ID=@p4) AND (@p0<>6 OR Department_ID=@p5) AND (ISNULL(IsActive,0)=0 OR IsDeleted=1)", CInt(st.target), person("ID"), person("Brand_ID"), person("Branch_ID"), person("Shif_ID"), person("Department_ID")).Rows.Count > 0
    End Function
    Friend Shared Function CanEnter(cn As SqlConnection, tx As SqlTransaction, person As DataRow, st As HRWorkflowStep) As Boolean
        If st.kind = "employee" Then Return st.target = person("ID").ToString() OrElse st.skipUnavailable
        If st.kind = "hr" Then Return CBool(person("IsHR"))
        Return If(UnavailableRole(cn,tx,person,st), st.skipUnavailable, st.skipMissing)
    End Function
    Public Shared Function Submit(actor As Integer, input As HRRequestInput, files As List(Of HRRequestFile), Optional ByRef created As Boolean = False) As Integer
        created = False
        Check(input IsNot Nothing, "بيانات الطلب مطلوبة.")
        HRWorkflowData.RequireKind(input.kind)
        Dim submission As Guid
        Check(Guid.TryParse(input.submissionKey, submission), "أعد فتح نموذج الطلب.")
        input.reason = If(input.reason, "").Trim() : input.notes = If(input.notes, "").Trim() : input.phone = If(input.phone, "").Trim()
        Check(input.reason.Length > 0 AndAlso input.reason.Length <= 2000 AndAlso input.notes.Length <= 2000 AndAlso input.phone.Length <= 30, "تحقق من السبب والملاحظات ورقم التواصل.")
        Check(files IsNot Nothing AndAlso files.Count <= 5 AndAlso files.Sum(Function(f) CLng(f.length)) <= 10485760, "يسمح بخمسة مرفقات وبحجم إجمالي 10 ميجابايت.")
        Dim starts = ParseDate(If(input.kind = "vacation", input.startDate, input.leaveDate)), ends As DateTime, amount As Decimal
        If input.kind = "vacation" Then
            ends = ParseDate(input.endDate) : Check(ends >= starts, "تاريخ النهاية لا يمكن أن يسبق البداية.")
            amount = CDec((ends - starts).Days + 1)
        Else
            ends = starts.Add(ParseTime(input.endTime)) : starts = starts.Add(ParseTime(input.startTime))
            Check(ends > starts, "وقت العودة يجب أن يكون بعد وقت المغادرة في اليوم نفسه.") : amount = CDec((ends - starts).TotalMinutes) / 60D
        End If
        ' A fixed-order value vector avoids reflection/property-order differences between deserialized requests.
        Dim fingerprint = Hash(Json.Serialize(New Object() {input.kind, input.typeID, starts.ToString("s", CultureInfo.InvariantCulture), ends.ToString("s", CultureInfo.InvariantCulture), input.alternateID, input.reason, input.notes, input.phone, files.Select(Function(f) New String() {f.originalName, f.hash}).ToArray()}))
        Using cn = Connect()
            cn.Open()
            Using tx = cn.BeginTransaction(IsolationLevel.Serializable)
                WriteLock(cn, tx)
                Dim user = Employee(cn, tx, actor)
                Dim replay = Q(cn, tx, "SELECT ID,PayloadHash FROM dbo.HR_Requests WHERE ApplicantID=@p0 AND SubmissionKey=@p1", actor, submission)
                If replay.Rows.Count = 1 Then
                    Check(CStr(replay.Rows(0)("PayloadHash")) = fingerprint, "مفتاح الإرسال مستخدم لطلب مختلف؛ أعد فتح النموذج.")
                    Return CInt(replay.Rows(0)("ID"))
                End If
                Check(Not IsDBNull(user("Brand_ID")) AndAlso Not IsDBNull(user("Branch_ID")), RoutingMessage)
                Check(Q(cn, tx, "SELECT b.ID FROM dbo.Branches b JOIN dbo.Brands a ON a.ID=b.BrandID WHERE b.ID=@p0 AND a.ID=@p1 AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0 AND a.IsActive=1 AND ISNULL(a.IsDeleted,0)=0", user("Branch_ID"), user("Brand_ID")).Rows.Count = 1, RoutingMessage)
                Dim types = Q(cn, tx, "SELECT * FROM " & Table(input.kind) & " WITH(HOLDLOCK) WHERE ID=@p0 AND Is_Active=1 AND ISNULL(Is_Deleted,0)=0 AND (BrandID IS NULL OR BrandID=@p1)", input.typeID, user("Brand_ID"))
                Check(types.Rows.Count = 1, "نوع الطلب غير متاح.")
                Dim requestType = types.Rows(0)
                Check(CBool(requestType("AllowPastDate")) OrElse starts.Date >= Today(), "هذا النوع لا يسمح بالتقديم بتاريخ قديم.")
                Dim daysAhead = (starts.Date - Today()).Days
                If daysAhead < 0 Then
                    Check(IsDBNull(requestType("MaxPastDays")) OrElse -daysAhead <= CInt(requestType("MaxPastDays")), "تجاوزت المهلة المسموحة للتقديم بأثر رجعي.")
                Else
                    Check(daysAhead >= CInt(requestType("MinAdvanceDays")), "لم تتحقق مهلة التقديم المسبق.")
                End If
                Check(Not CBool(requestType("RequireAttachment")) OrElse files.Count > 0, "أرفق مستندًا لهذا النوع.")
                Check(CStr(requestType("AlternateMode")) <> "required" OrElse input.alternateID > 0, "اختر الموظف البديل.")
                Check(CStr(requestType("AlternateMode")) <> "hidden" OrElse input.alternateID = 0, "لا يسمح بتحديد بديل لهذا النوع.")
                If input.kind = "vacation" AndAlso Not CBool(requestType("IncludeHolidays")) Then
                    amount -= CInt(Q(cn, tx, "SELECT COUNT(*) FROM dbo.HR_BrandHolidays WHERE BrandID=@p0 AND HolidayDate BETWEEN @p1 AND @p2", user("Brand_ID"), starts, ends).Rows(0)(0))
                    Check(amount > 0, "الفترة المحددة بالكامل عطلة.")
                End If
                Check(CStr(requestType("BalanceKind")) = "none" OrElse CBool(requestType("AllowInsufficientBalance")) OrElse amount <= Balance(input.kind), "رصيدك غير كافٍ لمدة الطلب المختارة.")
                If Not IsDBNull(requestType("Max_Value")) Then Check(amount <= CDec(requestType("Max_Value")), "مدة الطلب تتجاوز الحد الأعلى لهذا النوع.")
                If input.alternateID <> 0 Then Check(input.alternateID <> actor AndAlso Q(cn, tx, "SELECT ID FROM dbo.UsersMembers WHERE ID=@p0 AND Brand_ID=@p1 AND Type<>7 AND IsActive=1 AND ISNULL(IsDeleted,0)=0", input.alternateID, user("Brand_ID")).Rows.Count = 1, "الموظف البديل غير متاح.")
                Dim workflows = Q(cn, tx, "SELECT w.* FROM dbo.HR_Workflows w JOIN dbo.HR_Workflow_Branches b ON b.WorkflowID=w.ID AND b.BranchID=@p0 JOIN dbo.HR_Workflow_Types t ON t.WorkflowID=w.ID AND t." & Column(input.kind) & "=@p1 WHERE w.Kind=@p2 AND w.BrandID=@p3 AND w.IsActive=1", user("Branch_ID"), input.typeID, input.kind, user("Brand_ID"))
                Check(workflows.Rows.Count = 1, RoutingMessage)
                Dim workflow = workflows.Rows(0), rules = Json.Deserialize(Of List(Of HRWorkflowRule))(CStr(workflow("RulesJson"))), applicable = rules.Where(Function(r) r.role = Convert.ToString(user("Type"), CultureInfo.InvariantCulture)).ToList()
                Check(applicable.Count = 1 AndAlso applicable(0).steps.Count > 0 AndAlso applicable(0).steps.Last().kind = "hr", RoutingMessage)
                Dim rule = applicable(0), recipients As New List(Of DataTable)
                For Each stepItem In rule.steps
                    Dim candidates = CandidateIDs(cn, tx, user, stepItem)
                    Check(candidates.Rows.Count > 0 OrElse CanEnter(cn, tx, user, stepItem), RoutingMessage)
                    recipients.Add(candidates)
                Next
                Dim id = CInt(Q(cn, tx, "INSERT dbo.HR_Requests(Kind,ApplicantID,ApplicantName,BrandID,BranchID,ShiftID,VacationTypeID,LeaveTypeID,TypeName,WorkflowID,WorkflowVersion,RulesSnapshot,StartsAt,EndsAt,Duration,BalanceSnapshot,AllowPastSnapshot,AllowInsufficientSnapshot,AlternateID,Reason,Notes,Phone,Status,CurrentStep,SubmissionKey,PayloadHash) OUTPUT INSERTED.ID VALUES(@p0,@p1,@p2,@p3,@p4,@p5,@p6,@p7,@p8,@p9,@p10,@p11,@p12,@p13,@p14,@p15,@p16,@p17,@p18,@p19,@p20,@p21,'pending',1,@p22,@p23)", input.kind, actor, user("FullName_Ar"), user("Brand_ID"), user("Branch_ID"), user("Shif_ID"), If(input.kind = "vacation", CType(input.typeID, Object), Nothing), If(input.kind = "leave", CType(input.typeID, Object), Nothing), requestType("Name_AR"), workflow("ID"), workflow("Version"), Json.Serialize(rule), starts, ends, amount, Balance(input.kind), requestType("AllowPastDate"), requestType("AllowInsufficientBalance"), If(input.alternateID > 0, CType(input.alternateID, Object), Nothing), input.reason, input.notes, input.phone, submission, fingerprint).Rows(0)(0))
                For index As Integer = 0 To rule.steps.Count - 1
                    Dim stepItem = rule.steps(index)
                    Q(cn, tx, "INSERT dbo.HR_Request_Steps VALUES(@p0,@p1,@p2,@p3)", id, index + 1, stepItem.kind, If(stepItem.kind = "hr", Nothing, CType(CInt(stepItem.target), Object)))
                    For Each recipient As DataRow In recipients(index).Rows
                        Q(cn, tx, "INSERT dbo.HR_Request_Recipients VALUES(@p0,@p1,@p2,@p3)", id, index + 1, recipient("ID"), recipient("FullName_Ar"))
                    Next
                Next
                For Each file In files
                    Q(cn, tx, "INSERT dbo.HR_Request_Files(RequestID,OriginalName,StoredName,Mime,ByteLength,Hash) VALUES(@p0,@p1,@p2,@p3,@p4,@p5)", id, file.originalName, file.storedName, file.mime, file.length, file.hash)
                Next
                Dim initialStep = Arrive(cn, tx, id, 1, 1)
                If initialStep <> 1 Then Q(cn, tx, "UPDATE dbo.HR_Requests SET CurrentStep=@p1 WHERE ID=@p0", id, initialStep)
                tx.Commit()
                created = True
                Return id
            End Using
        End Using
    End Function
    ' Snapshot membership is necessary but never sufficient: current account/role/HR assignment must still qualify.
    Private Const Eligible As String = "u.IsActive=1 AND ISNULL(u.IsDeleted,0)=0 AND u.Type<>7 AND (s.TargetKind='employee' AND u.Brand_ID=r.BrandID OR s.TargetKind='role' AND u.Type=s.TargetID AND (s.TargetID=1 OR u.Brand_ID=r.BrandID AND u.Branch_ID=r.BranchID) AND (s.TargetID<>3 OR u.Shif_ID=r.ShiftID) AND (s.TargetID<>6 OR EXISTS(SELECT 1 FROM dbo.UsersMembers ownerUser WHERE ownerUser.ID=r.ApplicantID AND ownerUser.Brand_ID=r.BrandID AND ownerUser.Branch_ID=r.BranchID AND ownerUser.Department_ID=u.Department_ID)) OR s.TargetKind='hr' AND u.Brand_ID=r.BrandID AND u.IsHR=1) AND u.ID<>r.ApplicantID AND NOT EXISTS(SELECT 1 FROM dbo.HR_Request_Routing g WHERE g.RequestID=r.ID AND g.StepNo=s.StepNo AND g.ResolvedUtc IS NULL)"
    Private Shared Function PendingDuties(cn As SqlConnection, tx As SqlTransaction, actor As Integer) As Integer
        Return CInt(Q(cn, tx, "SELECT COUNT(*) FROM dbo.HR_Requests r JOIN dbo.HR_Request_Steps s ON s.RequestID=r.ID AND s.StepNo=r.CurrentStep JOIN dbo.HR_Request_Recipients c ON c.RequestID=s.RequestID AND c.StepNo=s.StepNo JOIN dbo.UsersMembers u ON u.ID=c.UserID WHERE r.Status='pending' AND u.ID=@p0 AND " & Eligible, actor).Rows(0)(0))
    End Function
    Private Shared Function Available(cn As SqlConnection, tx As SqlTransaction, id As Integer, stepNo As Integer, Optional actor As Integer = 0) As DataTable
        Return Q(cn, tx, "SELECT u.ID FROM dbo.HR_Requests r JOIN dbo.HR_Request_Steps s ON s.RequestID=r.ID AND s.StepNo=@p1 JOIN dbo.HR_Request_Recipients c ON c.RequestID=s.RequestID AND c.StepNo=s.StepNo JOIN dbo.UsersMembers u WITH(HOLDLOCK) ON u.ID=c.UserID WHERE r.ID=@p0 AND (@p2=0 OR u.ID=@p2) AND " & Eligible, id, stepNo, actor)
    End Function
    Private Shared Sub NotifyStep(cn As SqlConnection, tx As SqlTransaction, id As Integer, stepNo As Integer, version As Integer)
        For Each recipient As DataRow In Available(cn, tx, id, stepNo).Rows
            Q(cn, tx, "INSERT dbo.HR_Request_Notices(RequestID,ToUserID,Event,Version) VALUES(@p0,@p1,'action',@p2)", id, recipient("ID"), version)
        Next
    End Sub
    ' A stage is evaluated once on arrival. Existing assignments never depend on today's absences.
    Private Shared Function Arrive(cn As SqlConnection, tx As SqlTransaction, id As Integer, first As Integer, version As Integer, Optional retryBy As Integer = 0) As Integer
        Dim request = Q(cn, tx, "SELECT * FROM dbo.HR_Requests WHERE ID=@p0", id).Rows(0)
        Dim owner = Q(cn, tx, "SELECT * FROM dbo.UsersMembers WHERE ID=@p0", request("ApplicantID")).Rows(0)
        Dim rule = Json.Deserialize(Of HRWorkflowRule)(CStr(request("RulesSnapshot")))
        Dim localNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Jordan Standard Time"))
        For n As Integer = first To rule.steps.Count
            Dim st = rule.steps(n - 1)
            Dim self = st.kind = "employee" AndAlso st.target = owner("ID").ToString()
            Dim final = n = rule.steps.Count
            Dim allowSkip = False, reason As String = ""
            Dim prior = Q(cn, tx, "SELECT UserID FROM dbo.HR_Request_Recipients WHERE RequestID=@p0 AND StepNo=@p1", id, n)
            If (retryBy > 0 AndAlso n = first) OrElse (prior.Rows.Count = 0 AndAlso Not self AndAlso n > 1) Then
                Check(owner("Brand_ID").ToString() = request("BrandID").ToString() AndAlso owner("Branch_ID").ToString() = request("BranchID").ToString(), "تغيّر فرع مقدم الطلب. راجع ارتباط الحساب.")
                Check(st.kind <> "role" OrElse st.target <> "3" OrElse owner("Shif_ID").ToString() = request("ShiftID").ToString(), "تغيرت وردية مقدم الطلب.")
                Dim fresh = CandidateIDs(cn, tx, owner, st)
                Q(cn, tx, "DELETE FROM dbo.HR_Request_Recipients WHERE RequestID=@p0 AND StepNo=@p1", id, n)
                For Each recipient As DataRow In fresh.Rows
                    Q(cn, tx, "INSERT dbo.HR_Request_Recipients VALUES(@p0,@p1,@p2,@p3)", id, n, recipient("ID"), recipient("FullName_Ar"))
                Next
            End If
            Dim availableNow = Available(cn, tx, id, n)
            If self Then
                reason = "المسؤول المحدد هو مقدم الطلب."
                allowSkip = True
            ElseIf availableNow.Rows.Count = 0 Then
                Dim unavailable = prior.Rows.Count > 0 OrElse st.kind = "employee" OrElse UnavailableRole(cn, tx, owner, st)
                reason = If(unavailable, "لم يعد المسؤول المحدد مؤهلًا لهذه المرحلة.", "لا يوجد مسؤول مؤهل لهذه المرحلة غير مقدم الطلب.")
                allowSkip = If(unavailable, st.skipUnavailable, st.skipMissing)
            Else
                Dim absent = Q(cn, tx, "SELECT DISTINCT p.UserID FROM dbo.HR_Request_Recipients p JOIN dbo.HR_Requests a ON a.ApplicantID=p.UserID AND a.Status='approved' WHERE p.RequestID=@p0 AND p.StepNo=@p1 AND a.StartsAt<=@p2 AND ((a.Kind='vacation' AND a.EndsAt>=@p3) OR (a.Kind='leave' AND a.EndsAt>@p2))", id, n, localNow, localNow.Date)
                Dim away = New HashSet(Of Integer)(absent.Rows.Cast(Of DataRow).Select(Function(x) CInt(x("UserID"))))
                Dim present = availableNow.Rows.Cast(Of DataRow).Where(Function(x) Not away.Contains(CInt(x("ID")))).ToList()
                If present.Count > 0 Then
                    ' Keep only recipients actually assigned, including for shared HR queues.
                    Dim assigned = New HashSet(Of Integer)(present.Select(Function(x) CInt(x("ID"))))
                    For Each person As DataRow In Q(cn, tx, "SELECT UserID FROM dbo.HR_Request_Recipients WHERE RequestID=@p0 AND StepNo=@p1", id, n).Rows
                        If Not assigned.Contains(CInt(person("UserID"))) Then Q(cn, tx, "DELETE FROM dbo.HR_Request_Recipients WHERE RequestID=@p0 AND StepNo=@p1 AND UserID=@p2", id, n, person("UserID"))
                    Next
                    NotifyStep(cn, tx, id, n, version)
                    Return n
                End If
                reason = "جميع المسؤولين المؤهلين في إجازة أو مغادرة معتمدة وقت وصول الطلب."
                allowSkip = st.skipAbsent
            End If
            If retryBy > 0 Then Throw New ArgumentException(reason)
            Dim skip = allowSkip AndAlso Not final
            Q(cn, tx, "INSERT dbo.HR_Request_Routing(RequestID,StepNo,Outcome,Reason) VALUES(@p0,@p1,@p2,@p3)", id, n, If(skip, "skipped", "waiting"), reason)
            If Not skip Then Return n
        Next
        Throw New ArgumentException(RoutingMessage)
    End Function

    Public Shared Sub RetryWaiting(actor As Integer, id As Integer, kind As String)
        Using cn = Connect()
            cn.Open()
            Using tx = cn.BeginTransaction(IsolationLevel.Serializable)
                WriteLock(cn, tx)
                If CInt(Employee(cn, tx, actor)("Type")) <> 1 Then Throw New HttpException(403, "هذه العملية لمدير النظام فقط.")
                Dim rows = Q(cn, tx, "SELECT r.CurrentStep,r.Version FROM dbo.HR_Requests r JOIN dbo.HR_Request_Routing g ON g.RequestID=r.ID AND g.StepNo=r.CurrentStep WHERE r.ID=@p0 AND r.Kind=@p1 AND r.Status='pending' AND g.Outcome='waiting' AND g.ResolvedUtc IS NULL", id, kind)
                Check(rows.Rows.Count = 1, "لم يعد الطلب بانتظار التوجيه.")
                Q(cn, tx, "UPDATE dbo.HR_Request_Routing SET ResolvedUtc=SYSUTCDATETIME(),ResolvedBy=@p2 WHERE RequestID=@p0 AND StepNo=@p1", id, rows.Rows(0)("CurrentStep"), actor)
                Arrive(cn, tx, id, CInt(rows.Rows(0)("CurrentStep")), CInt(rows.Rows(0)("Version")) + 1, actor)
                Q(cn, tx, "UPDATE dbo.HR_Requests SET Version=Version+1 WHERE ID=@p0", id)
                tx.Commit()
            End Using
        End Using
    End Sub
    Public Shared Sub Decide(actor As Integer, id As Integer, version As Integer, decision As String, comment As String)
        Check({"approved", "rejected"}.Contains(decision), "الإجراء غير صحيح.")
        comment = If(comment, "").Trim()
        Check(comment.Length <= 2000 AndAlso (decision <> "rejected" OrElse comment.Length > 0), "اذكر سبب الرفض، بحد أقصى 2000 حرف.")
        Using cn = Connect()
            cn.Open()
            Using tx = cn.BeginTransaction(IsolationLevel.Serializable)
                WriteLock(cn, tx) : Employee(cn, tx, actor)
                Dim rows = Q(cn, tx, "SELECT * FROM dbo.HR_Requests WITH(UPDLOCK,HOLDLOCK) WHERE ID=@p0", id)
                If rows.Rows.Count <> 1 Then Throw New HttpException(404, "الطلب غير متاح.")
                Dim row = rows.Rows(0), current = CInt(row("CurrentStep"))
                If CStr(row("Status")) <> "pending" OrElse CInt(row("Version")) <> version Then Throw New HttpException(409, "سبق اتخاذ إجراء على الطلب. حدّث البيانات.")
                If Available(cn, tx, id, current, actor).Rows.Count <> 1 Then Throw New HttpException(403, "لا تملك إجراءً على هذه المرحلة.")
                Dim nextStep = current + 1, total = CInt(Q(cn, tx, "SELECT COUNT(*) FROM dbo.HR_Request_Steps WHERE RequestID=@p0", id).Rows(0)(0)), terminal = decision = "rejected" OrElse current = total
                If terminal AndAlso decision = "approved" Then
                    Check(PendingDuties(cn, tx, CInt(row("ApplicantID"))) = 0, "لا يمكن الاعتماد النهائي قبل أن ينهي مقدم الطلب معاملات الإجازات والمغادرات المعلّقة لديه.")
                End If
                Q(cn, tx, "INSERT dbo.HR_Request_Actions(RequestID,StepNo,ActorID,Decision,Comment) VALUES(@p0,@p1,@p2,@p3,@p4)", id, current, actor, decision, comment)
                If Not terminal Then nextStep = Arrive(cn, tx, id, nextStep, version + 1)
                Q(cn, tx, "UPDATE dbo.HR_Requests SET Status=@p1,CurrentStep=@p2,Version=Version+1,ClosedUtc=CASE WHEN @p1='pending' THEN NULL ELSE SYSUTCDATETIME() END WHERE ID=@p0; UPDATE dbo.HR_Request_Notices SET ReadUtc=COALESCE(ReadUtc,SYSUTCDATETIME()) WHERE RequestID=@p0 AND Event='action' AND Version<=@p3", id, If(terminal, decision, "pending"), If(terminal, current, nextStep), version)
                If terminal Then
                    Q(cn, tx, "INSERT dbo.HR_Request_Notices(RequestID,ToUserID,Event,Version) VALUES(@p0,@p1,@p2,@p3)", id, row("ApplicantID"), decision, version + 1)
                End If
                tx.Commit()
            End Using
        End Using
    End Sub
    Private Shared Function CanSee(cn As SqlConnection, tx As SqlTransaction, actor As Integer, id As Integer) As DataRow
        Employee(cn, tx, actor)
        Dim rows = Q(cn, tx, "SELECT * FROM dbo.HR_Requests r WHERE ID=@p0 AND (ApplicantID=@p1 OR EXISTS(SELECT 1 FROM dbo.HR_Request_Actions history WHERE history.RequestID=r.ID AND history.ActorID=@p1) OR (r.Status='pending' AND EXISTS(SELECT 1 FROM dbo.HR_Request_Steps s JOIN dbo.HR_Request_Recipients c ON c.RequestID=s.RequestID AND c.StepNo=s.StepNo JOIN dbo.UsersMembers u ON u.ID=c.UserID WHERE s.RequestID=r.ID AND s.StepNo=r.CurrentStep AND u.ID=@p1 AND " & Eligible & ")))", id, actor)
        If rows.Rows.Count <> 1 Then Throw New HttpException(404, "الطلب غير متاح.")
        Return rows.Rows(0)
    End Function
    Public Shared Function Detail(actor As Integer, id As Integer) As Object
        Using cn = Connect()
            cn.Open()
            Using tx = cn.BeginTransaction(IsolationLevel.RepeatableRead)
                WriteLock(cn, tx)
                Dim row = CanSee(cn, tx, actor, id)
                Dim info = Q(cn, tx, "SELECT ID,Kind,ApplicantName,TypeName,StartsAt,EndsAt,Duration,BalanceSnapshot,Status,CurrentStep,Version,CreatedUtc,ClosedUtc,Reason,Notes,Phone,(SELECT FullName_Ar FROM dbo.UsersMembers WHERE ID=r.AlternateID) AlternateName FROM dbo.HR_Requests r WHERE ID=@p0", id)
                Dim actionable = CStr(row("Status")) = "pending" AndAlso Available(cn, tx, id, CInt(row("CurrentStep")), actor).Rows.Count = 1
                Dim steps = Q(cn, tx, "SELECT s.StepNo,s.TargetKind,COALESCE(a.Decision,g.Outcome) Decision,COALESCE(a.Comment,g.Reason) Comment,COALESCE(a.ActionUtc,g.OccurredUtc) ActionUtc,u.FullName_Ar ActorName FROM dbo.HR_Request_Steps s LEFT JOIN dbo.HR_Request_Routing g ON g.RequestID=s.RequestID AND g.StepNo=s.StepNo AND g.ResolvedUtc IS NULL LEFT JOIN dbo.HR_Request_Actions a ON a.RequestID=s.RequestID AND a.StepNo=s.StepNo LEFT JOIN dbo.UsersMembers u ON u.ID=a.ActorID WHERE s.RequestID=@p0 ORDER BY s.StepNo", id)
                Dim recipients = Q(cn, tx, "SELECT StepNo,NameSnapshot FROM dbo.HR_Request_Recipients WHERE RequestID=@p0 ORDER BY StepNo,UserID", id)
                Dim files = Q(cn, tx, "SELECT ID,OriginalName,ByteLength FROM dbo.HR_Request_Files WHERE RequestID=@p0 ORDER BY ID", id)
                Q(cn, tx, "UPDATE dbo.HR_Request_Notices SET ReadUtc=COALESCE(ReadUtc,SYSUTCDATETIME()) WHERE RequestID=@p0 AND ToUserID=@p1 AND Version<=@p2", id, actor, row("Version"))
                tx.Commit()
                Return New With {.request = ContentManagementData.Records(info)(0), .steps = ContentManagementData.Records(steps), .recipients = ContentManagementData.Records(recipients), .files = ContentManagementData.Records(files), .canAct = actionable}
            End Using
        End Using
    End Function
    Public Shared Function Listing(actor As Integer, kind As String, queue As Boolean, page As Integer, search As String, status As String, fromDate As String, toDate As String) As Object
        HRWorkflowData.RequireKind(kind)
        Check(page >= 0 AndAlso page <= 100000, "رقم الصفحة غير صحيح.")
        search = If(search, "").Trim() : Check(search.Length <= 120, "نص البحث طويل.")
        Check({"", "pending", "approved", "rejected"}.Contains(If(status, "")), "الحالة غير صحيحة.")
        Dim start As DateTime? = If(String.IsNullOrEmpty(fromDate), CType(Nothing, DateTime?), ParseDate(fromDate)), finish As DateTime? = If(String.IsNullOrEmpty(toDate), CType(Nothing, DateTime?), ParseDate(toDate))
        Check(Not start.HasValue OrElse Not finish.HasValue OrElse start <= finish, "تاريخ التصفية النهائي يسبق البداية.")
        Using cn = Connect()
            cn.Open() : Employee(cn, Nothing, actor)
            Dim scope = If(queue, "r.Status='pending' AND EXISTS(SELECT 1 FROM dbo.HR_Request_Steps s JOIN dbo.HR_Request_Recipients c ON c.RequestID=s.RequestID AND c.StepNo=s.StepNo JOIN dbo.UsersMembers u ON u.ID=c.UserID WHERE s.RequestID=r.ID AND s.StepNo=r.CurrentStep AND u.ID=@p0 AND " & Eligible & ")", "r.ApplicantID=@p0")
            Dim where = " FROM dbo.HR_Requests r WHERE r.Kind=@p1 AND " & scope & " AND (@p2='' OR r.Status=@p2) AND (@p3='' OR CHARINDEX(@p3,r.TypeName+' '+r.ApplicantName+' '+CONVERT(varchar(12),r.ID))>0) AND (@p4 IS NULL OR r.CreatedUtc>=@p4) AND (@p5 IS NULL OR r.CreatedUtc<DATEADD(day,1,@p5))"
            Dim count = CInt(Q(cn, Nothing, "SELECT COUNT(*)" & where, actor, kind, If(status, ""), search, If(start.HasValue, CType(start.Value, Object), Nothing), If(finish.HasValue, CType(finish.Value, Object), Nothing)).Rows(0)(0))
            Dim rows = Q(cn, Nothing, "SELECT r.ID,r.Kind,r.ApplicantName,r.TypeName,r.StartsAt,r.EndsAt,r.Duration,r.Status,r.CreatedUtc,r.CurrentStep,r.Version" & where & " ORDER BY r.ID DESC OFFSET @p6 ROWS FETCH NEXT 50 ROWS ONLY", actor, kind, If(status, ""), search, If(start.HasValue, CType(start.Value, Object), Nothing), If(finish.HasValue, CType(finish.Value, Object), Nothing), page * 50)
            Return New With {.rows = ContentManagementData.Records(rows), .total = count, .page = page}
        End Using
    End Function
    Public Shared Function Notices(actor As Integer) As DataTable
        Using cn = Connect()
            cn.Open()
            Dim profile = Employee(cn, Nothing, actor)
            Dim resultRows = Q(cn, Nothing, "SELECT TOP(100) n.ID NoticeID,r.ID,r.Kind,r.TypeName Title,n.Event EventType,CONVERT(varchar(33),n.CreatedUtc,126) SendDate,a.Comment AS RejectionReason " &
                "FROM dbo.HR_Request_Notices n JOIN dbo.HR_Requests r ON r.ID=n.RequestID " &
                "LEFT JOIN dbo.HR_Request_Actions a ON a.RequestID=r.ID AND a.StepNo=r.CurrentStep AND a.Decision='rejected' " &
                "AND n.Event='rejected' AND n.ToUserID=r.ApplicantID AND n.Version=r.Version " &
                "WHERE n.ToUserID=@p0 AND n.ReadUtc IS NULL AND (n.Event<>'action' OR r.Status='pending' AND n.Version=r.Version AND EXISTS(SELECT 1 FROM dbo.HR_Request_Steps s JOIN dbo.HR_Request_Recipients c ON c.RequestID=s.RequestID AND c.StepNo=s.StepNo JOIN dbo.UsersMembers u ON u.ID=c.UserID WHERE s.RequestID=r.ID AND s.StepNo=r.CurrentStep AND u.ID=@p0 AND " & Eligible & ")) ORDER BY n.ID DESC", actor)
            If CInt(profile("Type")) = 1 Then
                Dim blocked = Q(cn, Nothing, "SELECT TOP(100) CAST(-r.ID AS bigint) NoticeID,r.ID,r.Kind,r.TypeName Title,'waiting' EventType,CONVERT(varchar(33),g.OccurredUtc,126) SendDate FROM dbo.HR_Request_Routing g JOIN dbo.HR_Requests r ON r.ID=g.RequestID AND r.CurrentStep=g.StepNo WHERE r.Status='pending' AND g.Outcome='waiting' AND g.ResolvedUtc IS NULL ORDER BY g.OccurredUtc DESC")
                For Each entry As DataRow In blocked.Rows
                    resultRows.ImportRow(entry)
                Next
            End If
            Return resultRows
        End Using
    End Function
    Public Shared Function FileRecord(actor As Integer, fileID As Integer) As DataRow
        Using cn = Connect()
            cn.Open()
            Dim rows = Q(cn, Nothing, "SELECT * FROM dbo.HR_Request_Files WHERE ID=@p0", fileID)
            If rows.Rows.Count <> 1 Then Throw New HttpException(404, "المرفق غير متاح.")
            CanSee(cn, Nothing, actor, CInt(rows.Rows(0)("RequestID")))
            Return rows.Rows(0)
        End Using
    End Function
    Public Shared Function TypePolicies(kind As String, id As Integer) As DataRow
        Using cn = Connect()
            cn.Open() : Return Q(cn, Nothing, "SELECT * FROM " & Table(kind) & " WHERE ID=@p0", id).Rows(0)
        End Using
    End Function
    Public Shared Function Catalog(kind As String, search As String, active As Boolean?) As DataTable
        Using cn = Connect()
            cn.Open()
            Return Q(cn, Nothing, "SELECT t.*,b.Title_Ar BrandName,(SELECT COUNT(*) FROM dbo.HR_Workflow_Types m JOIN dbo.HR_Workflows w ON w.ID=m.WorkflowID WHERE m." & Column(kind) & "=t.ID AND w.IsActive=1) RouteCount FROM " & Table(kind) & " t LEFT JOIN dbo.Brands b ON b.ID=t.BrandID WHERE ISNULL(t.Is_Deleted,0)=0 AND (CHARINDEX(@p0,b.Title_Ar)>0 OR @p0='' OR CHARINDEX(@p0,Name_AR)>0 OR CHARINDEX(@p0,Name_En)>0) AND (@p1 IS NULL OR Is_Active=@p1) ORDER BY t.Sort_Order,t.ID", If(search, "").Trim(), If(active.HasValue, CType(active.Value, Object), Nothing))
        End Using
    End Function
    Public Shared Function CanChangeType(cn As SqlConnection, tx As SqlTransaction, kind As String, id As Integer, deleting As Boolean) As Boolean
        WriteLock(cn, tx)
        If deleting AndAlso Q(cn, tx, "SELECT TOP 1 ID FROM dbo.HR_Requests WITH(HOLDLOCK) WHERE " & Column(kind) & "=@p0", id).Rows.Count > 0 Then Return False
        Return Q(cn, tx, "SELECT TOP 1 w.ID FROM dbo.HR_Workflow_Types m JOIN dbo.HR_Workflows w ON w.ID=m.WorkflowID WHERE m." & Column(kind) & "=@p0 AND (@p1=1 OR w.IsActive=1)", id, deleting).Rows.Count=0
    End Function
    Public Shared Function PolicyBrands() As DataTable
        Using cn = Connect()
            cn.Open()
            Return Q(cn, Nothing, "SELECT ID,Title_Ar FROM dbo.Brands WHERE IsActive=1 AND ISNULL(IsDeleted,0)=0 ORDER BY Title_Ar")
        End Using
    End Function
    Public Shared Sub SavePolicies(cn As SqlConnection, tx As SqlTransaction, actor As Integer, kind As String, id As Integer, past As Boolean, insufficient As Boolean, policy As HRPolicyFields, enabled As Boolean)
        Check(Q(cn, tx, "SELECT ID FROM dbo.UsersMembers WHERE ID=@p0 AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0", actor).Rows.Count = 1, "صلاحيات غير كافية.")
        Dim brand As Integer, advance As Integer, limit As Integer
        Check(Integer.TryParse(policy.Brand.SelectedValue, brand) AndAlso Q(cn, tx, "SELECT ID FROM dbo.Brands WITH(HOLDLOCK) WHERE ID=@p0 AND IsActive=1 AND ISNULL(IsDeleted,0)=0", brand).Rows.Count = 1, "اختر علامة تجارية فعالة.")
        Check(Q(cn, tx, "SELECT w.ID FROM dbo.HR_Workflow_Types m WITH(HOLDLOCK) JOIN dbo.HR_Workflows w WITH(HOLDLOCK) ON w.ID=m.WorkflowID WHERE m." & Column(kind) & "=@p0 AND (w.BrandID<>@p1 OR (@p2=0 AND w.IsActive=1))", id, brand, enabled).Rows.Count=0, "عدّل المسارات المرتبطة قبل تغيير العلامة أو إيقاف النوع.")
        Check(Integer.TryParse(policy.Advance.Text, advance) AndAlso advance >= 0, "أدخل عدد أيام التقديم المسبق من صفر فأكثر.")
        Check(Not past OrElse advance=0, "لا يمكن الجمع بين مهلة تقديم مسبق والتقديم بأثر رجعي.")
        If past AndAlso policy.PastLimit.Text.Trim() <> "" Then Check(Integer.TryParse(policy.PastLimit.Text, limit) AndAlso limit > 0, "أدخل عدد أيام سابقًا أكبر من صفر أو اتركه فارغًا.")
        Q(cn, tx, "UPDATE " & Table(kind) & " SET AllowPastDate=@p1,AllowInsufficientBalance=@p2,BrandID=@p3,BalanceKind=@p4,MaxPastDays=NULLIF(@p5,0),MinAdvanceDays=@p6,RequireAttachment=@p7,AlternateMode=@p8,IncludeHolidays=@p9,AllowCancellation=@p10 WHERE ID=@p0", id, past, insufficient AndAlso policy.Bucket.SelectedValue <> "none", brand, policy.Bucket.SelectedValue, limit, advance, policy.Attachment.SelectedValue="1", policy.Alternate.SelectedValue, kind="leave" OrElse policy.Holidays.SelectedValue="1", policy.Cancellation.SelectedValue="1")
    End Sub
End Class
