Imports System.Data
Imports System.Data.SqlClient
Imports System.Globalization
Imports System.Linq
Imports System.Web
Imports System.Text
Imports System.IO
Imports ClosedXML.Excel

Public Class HRReportFilter
    Public Property Kind As String
    Public Property EmployeeID As Integer
    Public Property BranchID As Integer
    Public Property TypeID As Integer
    Public Property Status As String = ""
    Public Property DateBasis As String = "period"
    Public Property FromDate As String = ""
    Public Property ToDate As String = ""
    Public Property RequestID As Integer
End Class

Public NotInheritable Class HRRequestReports
    Private Shared Function Connection() As SqlConnection
        Return New SqlConnection(Global.System.Configuration.ConfigurationManager.ConnectionStrings("Prosto_ERP_ConnectionConnection").ConnectionString)
    End Function
    Private Shared Function Q(cn As SqlConnection, tx As SqlTransaction, sql As String, ParamArray values As Object()) As DataTable
        Using cmd As New SqlCommand(sql, cn, tx)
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
    Private Shared Sub Admin(cn As SqlConnection, tx As SqlTransaction, actor As Integer)
        If Q(cn, tx, "SELECT ID FROM dbo.UsersMembers WITH(HOLDLOCK) WHERE ID=@p0 AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0", actor).Rows.Count <> 1 Then Throw New HttpException(403, "التقارير متاحة لمدير النظام فقط.")
    End Sub
    Public Shared Sub RequireAdmin(actor As Integer)
        Using cn = Connection()
            cn.Open() : Admin(cn, Nothing, actor)
        End Using
    End Sub
    Public Shared Function Options(actor As Integer, kind As String) As DataSet
        HRWorkflowData.RequireKind(kind)
        Using cn = Connection()
            cn.Open() : Admin(cn, Nothing, actor)
            Dim ds As New DataSet
            Dim employees = Q(cn, Nothing, "SELECT u.ID,u.FullName_Ar Name FROM dbo.UsersMembers u WHERE u.Type<>7 OR EXISTS(SELECT 1 FROM dbo.HR_Requests r WHERE r.ApplicantID=u.ID) ORDER BY u.FullName_Ar,u.ID")
            employees.TableName = "Employees" : ds.Tables.Add(employees)
            Dim branches = Q(cn, Nothing, "SELECT b.ID,ISNULL(a.Title_Ar,'')+N' / '+b.Title_Ar Name FROM dbo.Branches b LEFT JOIN dbo.Brands a ON a.ID=b.BrandID ORDER BY a.Title_Ar,b.Title_Ar")
            branches.TableName = "Branches" : ds.Tables.Add(branches)
            Dim types = Q(cn, Nothing, "SELECT ID,Name_AR Name FROM " & If(kind = "vacation", "dbo.HR_Vacations_Types", "dbo.HR_Leaves_Types") & " ORDER BY Sort_Order,ID")
            types.TableName = "Types" : ds.Tables.Add(types)
            Return ds
        End Using
    End Function
    Private Shared Function ReadDate(text As String) As DateTime?
        If String.IsNullOrWhiteSpace(text) Then Return Nothing
        Dim value As DateTime
        If Not DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, value) Then Throw New ArgumentException("أدخل تاريخًا صحيحًا.")
        Return value
    End Function
    Public Shared Function Load(actor As Integer, filter As HRReportFilter, Optional page As Integer = -1) As DataSet
        If filter Is Nothing Then Throw New ArgumentException("حدد تصفية التقرير.")
        HRWorkflowData.RequireKind(filter.Kind)
        If filter.EmployeeID < 0 OrElse filter.BranchID < 0 OrElse filter.TypeID < 0 OrElse filter.RequestID < 0 OrElse page < -1 OrElse page > 100000 Then Throw New ArgumentException("قيمة تصفية غير صحيحة.")
        If Not {"", "pending", "approved", "rejected"}.Contains(If(filter.Status, "")) OrElse Not {"period", "submitted"}.Contains(filter.DateBasis) Then Throw New ArgumentException("نوع التصفية غير صحيح.")
        Dim start = ReadDate(filter.FromDate), finish = ReadDate(filter.ToDate)
        If start.HasValue AndAlso finish.HasValue AndAlso start > finish Then Throw New ArgumentException("تاريخ البداية يجب ألا يتجاوز تاريخ النهاية.")
        Dim fromValue As Object = Nothing, toValue As Object = Nothing
        If start.HasValue Then fromValue = start.Value
        If finish.HasValue Then
            If finish.Value = DateTime.MaxValue.Date Then Throw New ArgumentException("حدد تاريخ نهاية ضمن النطاق المدعوم.")
            toValue = finish.Value.AddDays(1)
        End If
        If filter.DateBasis = "submitted" Then
            Dim zone = TimeZoneInfo.FindSystemTimeZoneById("Jordan Standard Time")
            If fromValue IsNot Nothing Then fromValue = TimeZoneInfo.ConvertTimeToUtc(CDate(fromValue), zone)
            If toValue IsNot Nothing Then toValue = TimeZoneInfo.ConvertTimeToUtc(CDate(toValue), zone)
        End If
        Dim dateWhere = If(filter.DateBasis = "submitted", "(@p5 IS NULL OR r.CreatedUtc>=@p5) AND (@p6 IS NULL OR r.CreatedUtc<@p6)", "(@p5 IS NULL OR r.EndsAt>=@p5) AND (@p6 IS NULL OR r.StartsAt<@p6)")
        Dim where = "r.Kind=@p0 AND (@p1=0 OR r.ApplicantID=@p1) AND (@p2=0 OR r.BranchID=@p2) AND (@p3=0 OR r." & If(filter.Kind = "vacation", "VacationTypeID", "LeaveTypeID") & "=@p3) AND (@p4='' OR r.Status=@p4) AND " & dateWhere & " AND (@p7=0 OR r.ID=@p7)"
        Using cn = Connection()
            cn.Open()
            Using tx = cn.BeginTransaction(IsolationLevel.RepeatableRead)
                ' A report is a consistent, read-only snapshot and never acknowledges notices or takes an action.
                Q(cn, tx, "DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource='HR_Workflows_Write',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=15000; IF @r<0 THROW 51450,'HR is busy.',1;")
                Admin(cn, tx, actor)
                Dim args As Object() = {filter.Kind, filter.EmployeeID, filter.BranchID, filter.TypeID, If(filter.Status, ""), fromValue, toValue, filter.RequestID}
                Dim ds As New DataSet, counts = Q(cn, tx, "SELECT COUNT(*) Total,COALESCE(SUM(CASE WHEN r.Status='pending' THEN 1 ELSE 0 END),0) Pending,COALESCE(SUM(CASE WHEN r.Status='approved' THEN 1 ELSE 0 END),0) Approved,COALESCE(SUM(CASE WHEN r.Status='rejected' THEN 1 ELSE 0 END),0) Rejected FROM dbo.HR_Requests r WHERE " & where, args)
                counts.TableName = "Counts" : ds.Tables.Add(counts)
                Dim paging = If(page < 0, "", " OFFSET " & (CLng(page) * 50).ToString(CultureInfo.InvariantCulture) & " ROWS FETCH NEXT 50 ROWS ONLY")
                Dim rows = Q(cn, tx, "SELECT r.ID,r.Kind,r.ApplicantID,r.ApplicantName,r.BrandID,b.Title_Ar BrandName,r.BranchID,br.Title_Ar BranchName,r.TypeName,r.StartsAt,r.EndsAt,r.Duration,r.BalanceSnapshot,r.Status,r.CurrentStep,r.Version,r.CreatedUtc,r.ClosedUtc,r.Reason,r.Notes,r.Phone,u.FullName_Ar AlternateName,r.WorkflowID,r.WorkflowVersion,w.Name WorkflowName FROM dbo.HR_Requests r LEFT JOIN dbo.Brands b ON b.ID=r.BrandID LEFT JOIN dbo.Branches br ON br.ID=r.BranchID LEFT JOIN dbo.UsersMembers u ON u.ID=r.AlternateID LEFT JOIN dbo.HR_Workflows w ON w.ID=r.WorkflowID WHERE " & where & " ORDER BY r.ID DESC" & paging, args)
                rows.TableName = "Requests" : ds.Tables.Add(rows)
                ' IDs are server-read integers; a temporary table keeps all child result sets on this exact snapshot/page.
                Q(cn, tx, "CREATE TABLE #ReportIDs(ID int PRIMARY KEY)")
                Q(cn, tx, "INSERT #ReportIDs SELECT r.ID FROM dbo.HR_Requests r WHERE " & where & If(page < 0, "", " ORDER BY r.ID DESC" & paging), args)
                Dim steps = Q(cn, tx, "SELECT s.RequestID,s.StepNo,s.TargetKind,COALESCE(a.Decision,g.Outcome) Decision,COALESCE(a.Comment,g.Reason) Comment,COALESCE(a.ActionUtc,g.OccurredUtc) ActionUtc,u.FullName_Ar ActorName FROM dbo.HR_Request_Steps s JOIN #ReportIDs i ON i.ID=s.RequestID LEFT JOIN dbo.HR_Request_Routing g ON g.RequestID=s.RequestID AND g.StepNo=s.StepNo AND g.ResolvedUtc IS NULL LEFT JOIN dbo.HR_Request_Actions a ON a.RequestID=s.RequestID AND a.StepNo=s.StepNo LEFT JOIN dbo.UsersMembers u ON u.ID=a.ActorID ORDER BY s.RequestID DESC,s.StepNo")
                steps.TableName = "Steps" : ds.Tables.Add(steps)
                Dim recipients = Q(cn, tx, "SELECT c.RequestID,c.StepNo,c.NameSnapshot FROM dbo.HR_Request_Recipients c JOIN #ReportIDs i ON i.ID=c.RequestID ORDER BY c.RequestID DESC,c.StepNo,c.UserID")
                recipients.TableName = "Recipients" : ds.Tables.Add(recipients)
                Dim files = Q(cn, tx, "SELECT f.ID,f.RequestID,f.OriginalName,f.ByteLength FROM dbo.HR_Request_Files f JOIN #ReportIDs i ON i.ID=f.RequestID ORDER BY f.RequestID DESC,f.ID")
                files.TableName = "Files" : ds.Tables.Add(files)
                tx.Commit() : Return ds
            End Using
        End Using
    End Function
    Public Shared Function FileRecord(actor As Integer, id As Integer) As DataRow
        Using cn = Connection()
            cn.Open() : Admin(cn, Nothing, actor)
            Dim rows = Q(cn, Nothing, "SELECT * FROM dbo.HR_Request_Files WHERE ID=@p0", id)
            If rows.Rows.Count <> 1 Then Throw New HttpException(404, "المرفق غير متاح.")
            Return rows.Rows(0)
        End Using
    End Function
    Public Shared Function Status(value As Object) As String
        Select Case Convert.ToString(value)
            Case "skipped" : Return "تم التجاوز"
            Case "waiting" : Return "بانتظار توفر مسؤول"
            Case "pending" : Return "قيد المراجعة"
            Case "approved" : Return "مقبول"
            Case "rejected" : Return "مرفوض"
            Case Else : Return "لم تُنفذ"
        End Select
    End Function
    Public Shared Function LocalTime(value As Object) As String
        If value Is Nothing OrElse IsDBNull(value) Then Return "—"
        Return TimeZoneInfo.ConvertTimeFromUtc(CDate(value), TimeZoneInfo.FindSystemTimeZoneById("Jordan Standard Time")).ToString("yyyy/MM/dd HH:mm", CultureInfo.InvariantCulture)
    End Function
    Public Shared Function Period(row As DataRow) As String
        Dim format = If(CStr(row("Kind")) = "vacation", "yyyy/MM/dd", "yyyy/MM/dd HH:mm")
        Return CDate(row("StartsAt")).ToString(format, CultureInfo.InvariantCulture) & " — " & CDate(row("EndsAt")).ToString(format, CultureInfo.InvariantCulture)
    End Function
    Public Shared Function Unit(kind As String) As String
        Return If(kind = "vacation", "يوم", "ساعة")
    End Function
    Private Shared Function E(value As Object) As String
        Return HttpUtility.HtmlEncode(Convert.ToString(value))
    End Function
    Public Shared Function Details(ds As DataSet, row As DataRow, baseUrl As String) As String
        Dim id = CInt(row("ID")), html As New StringBuilder
        html.Append("<section class='card report-detail'><div class='card-body'><h2 class='h5'>الطلب #" & id & " — " & E(row("ApplicantName")) & "</h2><dl class='row gx-3'>")
        Dim values As New List(Of KeyValuePair(Of String, Object)) From {
            New KeyValuePair(Of String, Object)("النوع", row("TypeName")), New KeyValuePair(Of String, Object)("العلامة / الفرع", Convert.ToString(row("BrandName")) & " / " & Convert.ToString(row("BranchName"))),
            New KeyValuePair(Of String, Object)("الفترة", Period(row)), New KeyValuePair(Of String, Object)("المدة", CDec(row("Duration")).ToString("0.####", CultureInfo.InvariantCulture) & " " & Unit(CStr(row("Kind")))), New KeyValuePair(Of String, Object)("الحالة", Status(row("Status"))),
            New KeyValuePair(Of String, Object)("تاريخ التقديم", LocalTime(row("CreatedUtc"))), New KeyValuePair(Of String, Object)("تاريخ الإغلاق", LocalTime(row("ClosedUtc"))), New KeyValuePair(Of String, Object)("الموظف البديل", row("AlternateName")),
            New KeyValuePair(Of String, Object)("الرصيد عند التقديم", CDec(row("BalanceSnapshot")).ToString("0.####", CultureInfo.InvariantCulture) & " " & Unit(CStr(row("Kind")))), New KeyValuePair(Of String, Object)("المسار / الإصدار", Convert.ToString(row("WorkflowName")) & " / " & row("WorkflowVersion")),
            New KeyValuePair(Of String, Object)("السبب", row("Reason")), New KeyValuePair(Of String, Object)("الملاحظات", row("Notes")), New KeyValuePair(Of String, Object)("التواصل", row("Phone"))}
        For Each value In values
            If String.IsNullOrWhiteSpace(Convert.ToString(value.Value)) Then Continue For
            html.Append("<dt class='col-sm-3 col-lg-2'>" & E(value.Key) & "</dt><dd class='col-sm-9 col-lg-4 report-wrap'>" & E(value.Value) & "</dd>")
        Next
        html.Append("</dl><h3 class='h6 mt-4'>الموافقات</h3><ol class='request-timeline'>")
        For Each stepRow As DataRow In ds.Tables("Steps").Select("RequestID=" & id, "StepNo")
            Dim names = String.Join("، ", ds.Tables("Recipients").Select("RequestID=" & id & " AND StepNo=" & stepRow("StepNo")).Select(Function(r) CStr(r("NameSnapshot"))))
            Dim state = If(IsDBNull(stepRow("Decision")) AndAlso CStr(row("Status")) = "pending" AndAlso CInt(stepRow("StepNo")) = CInt(row("CurrentStep")), "بانتظار الإجراء", Status(stepRow("Decision")))
            html.Append("<li class='report-wrap'><strong>المرحلة " & stepRow("StepNo") & " — " & E(state) & "</strong>")
            If names <> "" AndAlso names <> Convert.ToString(stepRow("ActorName")) Then html.Append("<p class='mb-1'>" & E(names) & "</p>")
            If Not IsDBNull(stepRow("ActorName")) Then html.Append("<p class='mb-1'>" & E(stepRow("ActorName")) & " · " & E(LocalTime(stepRow("ActionUtc"))) & "</p>")
            If IsDBNull(stepRow("ActorName")) AndAlso Not IsDBNull(stepRow("ActionUtc")) Then html.Append("<small>" & E(LocalTime(stepRow("ActionUtc"))) & "</small>")
            If Not IsDBNull(stepRow("Comment")) Then html.Append("<p>" & E(stepRow("Comment")) & "</p>")
            html.Append("</li>")
        Next
        html.Append("</ol><h3 class='h6 mt-4'>المرفقات</h3>")
        Dim files = ds.Tables("Files").Select("RequestID=" & id)
        If files.Length = 0 Then html.Append("<p class='text-muted'>لا توجد مرفقات.</p>")
        For Each file As DataRow In files
            html.Append("<p class='report-wrap'><a target='_blank' rel='noopener' href='" & E(baseUrl & "/Modules/HR_Workflows/ReportFile.aspx?id=" & file("ID")) & "'>" & E(file("OriginalName")) & "</a> (" & E(file("ByteLength")) & " بايت)</p>")
        Next
        html.Append("</div></section>") : Return html.ToString()
    End Function
    Private Shared Sub Sheet(book As XLWorkbook, name As String, table As DataTable)
        If table.Rows.Count > 1048575 Then Throw New ArgumentException("عدد النتائج يتجاوز حد ورقة Excel؛ ضيّق نطاق التصفية.")
        Dim ws = book.Worksheets.Add(name)
        ws.RightToLeft = True
        For c As Integer = 0 To table.Columns.Count - 1
            ws.Cell(1, c + 1).SetValue(Of String)(table.Columns(c).ColumnName)
        Next
        For r As Integer = 0 To table.Rows.Count - 1
            For c As Integer = 0 To table.Columns.Count - 1
                Dim value = table.Rows(r)(c), cell = ws.Cell(r + 2, c + 1)
                If TypeOf value Is Integer OrElse TypeOf value Is Decimal OrElse TypeOf value Is Long Then
                    cell.Value = value
                Else
                    ' Force text, including values beginning with =, +, - or @; never create spreadsheet formulas.
                    cell.SetValue(Of String)(If(IsDBNull(value), "", Convert.ToString(value))) : cell.DataType = XLCellValues.Text
                End If
            Next
        Next
        ws.Row(1).Style.Font.Bold = True : ws.SheetView.FreezeRows(1)
        ws.Range(1, 1, Math.Max(1, table.Rows.Count + 1), table.Columns.Count).SetAutoFilter()
        ws.Columns().Width = 24 : ws.Style.Alignment.WrapText = True
    End Sub
    Public Shared Function Excel(ds As DataSet, baseUrl As String) As Byte()
        Using book As New XLWorkbook(), stream As New MemoryStream()
            Dim requests As New DataTable, steps As New DataTable, files As New DataTable
            For Each name In {"رقم الطلب", "الموظف", "العلامة التجارية", "الفرع", "نوع الطلب", "الحالة", "الفترة", "المدة", "الوحدة", "الرصيد وقت التقديم", "الموظف البديل", "السبب", "الملاحظات", "التواصل", "تاريخ التقديم", "تاريخ الإغلاق", "رقم المسار", "إصدار المسار"}
                requests.Columns.Add(name, GetType(Object))
            Next
            For Each name In {"رقم الطلب", "المرحلة", "المستلمون", "الحالة", "صاحب الإجراء", "وقت الإجراء", "الملاحظات"}
                steps.Columns.Add(name, GetType(Object))
            Next
            For Each name In {"رقم الطلب", "اسم المرفق", "الحجم بالبايت", "رابط التنزيل المحمي"}
                files.Columns.Add(name, GetType(Object))
            Next
            For Each row As DataRow In ds.Tables("Requests").Rows
                requests.Rows.Add(row("ID"), row("ApplicantName"), row("BrandName"), row("BranchName"), row("TypeName"), Status(row("Status")), Period(row), row("Duration"), Unit(CStr(row("Kind"))), row("BalanceSnapshot"), row("AlternateName"), row("Reason"), row("Notes"), row("Phone"), LocalTime(row("CreatedUtc")), LocalTime(row("ClosedUtc")), row("WorkflowID"), row("WorkflowVersion"))
                For Each stage As DataRow In ds.Tables("Steps").Select("RequestID=" & row("ID"), "StepNo")
                    Dim names = String.Join("، ", ds.Tables("Recipients").Select("RequestID=" & row("ID") & " AND StepNo=" & stage("StepNo")).Select(Function(r) CStr(r("NameSnapshot"))))
                    Dim state = If(IsDBNull(stage("Decision")) AndAlso CStr(row("Status")) = "pending" AndAlso CInt(stage("StepNo")) = CInt(row("CurrentStep")), "بانتظار الإجراء", Status(stage("Decision")))
                    steps.Rows.Add(row("ID"), stage("StepNo"), names, state, stage("ActorName"), LocalTime(stage("ActionUtc")), stage("Comment"))
                Next
            Next
            For Each file As DataRow In ds.Tables("Files").Rows
                files.Rows.Add(file("RequestID"), file("OriginalName"), file("ByteLength"), baseUrl & "/Modules/HR_Workflows/ReportFile.aspx?id=" & file("ID"))
            Next
            Sheet(book, "الطلبات", requests) : Sheet(book, "الموافقات", steps) : Sheet(book, "المرفقات", files)
            For index As Integer = 0 To files.Rows.Count - 1
                book.Worksheet("المرفقات").Cell(index + 2, 4).Hyperlink = New XLHyperlink(CStr(files.Rows(index)(3)))
            Next
            book.SaveAs(stream) : Return stream.ToArray()
        End Using
    End Function
    Public Shared Function Print(ds As DataSet, filter As HRReportFilter, baseUrl As String) As String
        Dim html As New StringBuilder("<!doctype html><html lang='ar' dir='rtl'><head><meta charset='utf-8'><title>" & If(filter.Kind = "vacation", "تقرير الإجازات", "تقرير المغادرات") & "</title><style>body{font:14px Tahoma,Arial;color:#222;margin:24px}table{border-collapse:collapse;width:100%}th,td{border:1px solid #bbb;padding:8px;text-align:right;overflow-wrap:anywhere}h1{font-size:22px}h2{font-size:18px}dt{font-weight:bold}dd{margin-bottom:10px}.report-detail{margin-top:30px;break-inside:avoid}.report-wrap{white-space:pre-wrap;overflow-wrap:anywhere}li{margin:10px 0}button{padding:8px 20px}@media print{button{display:none}thead{display:table-header-group}@page{size:A4 landscape;margin:12mm}}</style></head><body>")
        html.Append("<button onclick='window.print()'>طباعة التقرير</button><h1>" & If(filter.Kind = "vacation", "تقرير الإجازات", "تقرير المغادرات") & "</h1><p>عدد الطلبات: " & ds.Tables("Requests").Rows.Count & " · الفترة: " & E(filter.FromDate) & " — " & E(filter.ToDate) & " · " & If(filter.DateBasis = "period", "فترة الطلب", "تاريخ التقديم") & "</p><table><thead><tr><th>رقم الطلب</th><th>الموظف</th><th>الفرع</th><th>النوع</th><th>الفترة</th><th>المدة</th><th>الحالة</th></tr></thead><tbody>")
        For Each row As DataRow In ds.Tables("Requests").Rows
            html.Append("<tr><td>" & row("ID") & "</td><td>" & E(row("ApplicantName")) & "</td><td>" & E(row("BranchName")) & "</td><td>" & E(row("TypeName")) & "</td><td>" & E(Period(row)) & "</td><td>" & E(row("Duration")) & " " & Unit(filter.Kind) & "</td><td>" & E(Status(row("Status"))) & "</td></tr>")
        Next
        html.Append("</tbody></table>")
        For Each row As DataRow In ds.Tables("Requests").Rows
            html.Append(Details(ds, row, baseUrl))
        Next
        html.Append("</body></html>") : Return html.ToString()
    End Function
End Class
