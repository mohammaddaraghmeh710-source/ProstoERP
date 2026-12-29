Imports System.Data
Imports System.Data.SqlClient
Imports System.Web
Imports System.Web.SessionState
Imports Newtonsoft.Json
Imports Newtonsoft.Json.Linq
Imports System.Linq

Public Class EmployeeAcademy
    Inherits PageBase
    Protected ReadOnly Property Token As String
        Get
            Return CStr(Session("EmployeeLearningToken"))
        End Get
    End Property
    Protected Overrides Sub OnInit(e As EventArgs)
        MyBase.OnInit(e)
        Dim user=SessionManager.GetInstance.Users
        If user Is Nothing Then
            Response.Redirect("~/Login.aspx")
            Return
        End If
        If user.UserType=1 OrElse CustomerPortalData.Current IsNot Nothing Then
            AcademyStructure.DenyAccess(Me, "هذه الصفحة مخصّصة لحسابات الموظفين.")
            Return
        End If
        Response.Cache.SetNoStore()
        If String.IsNullOrEmpty(Token) Then Session("EmployeeLearningToken")=Guid.NewGuid().ToString("N")
    End Sub
End Class

Partial Public Class TrainingHandler
    Implements IHttpHandler, IReadOnlySessionState
    Private db As SqlConnection
    Private tx As SqlTransaction
    Private actor As Integer
    Private role As Integer
    Private brand As Integer
    Private data As JObject
    Private stamp As Long
    Private proof As HttpPostedFileBase
    Private Const Active As String="u.IsActive=1 AND ISNULL(u.IsDeleted,0)=0 AND u.Type NOT IN(1,7)"
    Private Const Career As String=" LEFT JOIN dbo.EmployeeCareer c ON c.EmployeeID=u.ID AND c.IsCurrent=1 AND c.BrandID=u.Brand_ID "
    Private Const CurrentJob As String="ISNULL(c.JobID,0)=ISNULL(e.JobID,0) AND ISNULL(c.GradeID,0)=ISNULL(e.GradeID,0)"
    Private Const Eligible As String="a.ID<>u.ID AND a.Type=t.ID AND t.ID<>4 AND t.IsActive=1 AND ISNULL(t.IsDeleted,0)=0
        AND a.IsActive=1 AND ISNULL(a.IsDeleted,0)=0 AND (a.Type=1 OR
        (a.Brand_ID=u.Brand_ID AND a.Branch_ID=u.Branch_ID AND (a.Type<>6 OR a.Department_ID=u.Department_ID)
        AND (a.Type<>3 OR a.Shif_ID=u.Shif_ID)))"

    Public ReadOnly Property IsReusable As Boolean Implements IHttpHandler.IsReusable
        Get
            Return False
        End Get
    End Property

    Private Function Command(sql As String, ParamArray args As Object()) As SqlCommand
        Dim cmd As New SqlCommand(sql,db,tx)
        cmd.Parameters.Add("@actor",SqlDbType.Int).Value=actor
        cmd.Parameters.Add("@brand",SqlDbType.Int).Value=brand
        For i As Integer=0 To args.Length-1
            cmd.Parameters.AddWithValue("@p" & i,If(args(i),DBNull.Value))
        Next
        Return cmd
    End Function
    Private Function Rows(sql As String, ParamArray args As Object()) As DataTable
        Dim result As New DataTable()
        Using cmd=Command(sql,args), ad As New SqlDataAdapter(cmd)
            ad.Fill(result)
        End Using
        Return result
    End Function
    Private Sub Check(condition As Boolean, Optional status As Integer=403)
        If Not condition Then Throw New HttpException(status,If(status=409,"تغيّرت البيانات. حدّث الصفحة وحاول مجددًا.","غير مسموح بهذا الإجراء."))
    End Sub

    Public Sub ProcessRequest(ctx As HttpContext) Implements IHttpHandler.ProcessRequest
        Dim req=ctx.Request,res=ctx.Response
        res.Cache.SetNoStore()
        res.Cache.SetCacheability(HttpCacheability.Private)
        res.TrySkipIisCustomErrors=True
        res.ContentType="application/json"
        res.Headers("X-Content-Type-Options")="nosniff"
        Try
            Dim user=SessionManager.GetInstance.Users
            Check(user IsNot Nothing AndAlso CustomerPortalData.Current Is Nothing)
            actor=user.UserID
            Dim media=req.HttpMethod="GET"
            If Not media Then
                Dim token=TryCast(ctx.Session(If(user.UserType=1,"AcademyStructureToken","EmployeeLearningToken")),String)
                Check(req.HttpMethod="POST" AndAlso Not String.IsNullOrEmpty(token) AndAlso token=req.Headers("X-Academy"))
                data=JObject.Parse(req.Unvalidated.Form("data"))
                If CStr(data("op"))="evaluate" AndAlso req.Files("evidence") IsNot Nothing Then proof=New HttpPostedFileWrapper(req.Files("evidence"))
            End If
            Using cn As New SqlConnection(Global.System.Configuration.ConfigurationManager.ConnectionStrings("Prosto_ERP_ConnectionConnection").ConnectionString)
                db=cn
                db.Open()
                Dim response As Object=Nothing
                Using work=db.BeginTransaction()
                    tx=work
                    Dim account=Rows("SELECT u.Type,ISNULL(u.Brand_ID,0) BrandID FROM dbo.UsersMembers u WITH(HOLDLOCK)
                        WHERE u.ID=@actor AND u.IsActive=1 AND ISNULL(u.IsDeleted,0)=0 AND u.Type<>7
                        AND (u.Type=1 OR EXISTS(SELECT 1 FROM dbo.Brands b WHERE b.ID=u.Brand_ID AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0))")
                    Check(account.Rows.Count=1)
                    role=CInt(account.Rows(0)("Type"))
                    Check(role=CInt(user.UserType))
                    brand=CInt(account.Rows(0)("BrandID"))
                    stamp=DateTimeOffset.UtcNow.ToUnixTimeSeconds()
                    If media Then
                        If req.QueryString("evidence") IsNot Nothing Then
                            Check(role=1)
                            Dim evidenceId As Guid
                            Check(Guid.TryParse(req.QueryString("evidence"),evidenceId),404)
                            Dim rowsFound=Rows("SELECT Mime,Photo FROM dbo.LearningEvidence WHERE ID=@p0",evidenceId)
                            Check(rowsFound.Rows.Count=1,404)
                            Dim file=rowsFound.Rows(0)
                            res.ContentType=CStr(file("Mime"))
                            res.AddHeader("Content-Disposition","attachment; filename=assessment-" & evidenceId.ToString("N") & If(res.ContentType="image/png",".png",".jpg"))
                            res.BinaryWrite(DirectCast(file("Photo"),Byte()))
                        Else
                            Check(role<>1)
                            Serve(ctx)
                        End If
                    Else
                        response=Dispatch(CStr(data("op")))
                    End If
                    work.Commit()
                End Using
                If TypeOf response Is Byte() Then
                    res.ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
                    res.AddHeader("Content-Disposition","attachment; filename=Learning.xlsx")
                    res.BinaryWrite(DirectCast(response,Byte()))
                ElseIf Not media Then
                    res.Write(JsonConvert.SerializeObject(New With {.result=response,.clock=stamp}))
                End If
            End Using
        Catch ex As Exception
            res.Clear()
            res.ContentType="application/json"
            Dim code=If(TypeOf ex Is HttpException,DirectCast(ex,HttpException).GetHttpCode(),If(TypeOf ex Is ArgumentException,400,500))
            If code=500 Then Diagnostics.Trace.TraceError("Training handler: {0}",ex.GetType().Name)
            res.StatusCode=code
            res.Write(JsonConvert.SerializeObject(New With {.[error]=If(code=400 OrElse code=409,ex.Message,If(code=403,"لا تملك الصلاحية أو انتهت الجلسة.","تعذّر تحميل بيانات الأكاديمية. أعد المحاولة."))}))
        End Try
    End Sub

    Private Function Dispatch(op As String) As Object
        Select Case op
            Case "tracking","profile","exportTracking"
                Return Tracking(op)
            Case "queue","evaluate"
                Return Evaluation(op)
            Case "assignGroup"
                Check(role=1)
                Dim groupRequest=data
                Dim members=TryCast(data("members"),JArray)
                Check(members IsNot Nothing AndAlso members.Count>0 AndAlso members.Count<=50)
                Dim seen As New HashSet(Of Integer)
                Try
                    For Each member As JObject In members.OrderBy(Function(x) CInt(x("employee")))
                        Check(seen.Add(CInt(member("employee"))))
                        data=New JObject From {{"employee",member("employee")},{"id",member("id")},{"version",member("version")},
                            {"brand",groupRequest("brand")},{"path",groupRequest("path")},{"rev",groupRequest("rev")}}
                        Manage("assign")
                    Next
                Finally
                    data=groupRequest
                End Try
                Return True
            Case "brands","roster","assign","release","grant"
                Check(role=1)
                Return Manage(op)
            Case Else
                Check(role<>1)
        End Select
        If op="catalog" Then Return Catalog()
        If op="completed" Then
            Dim previous=CompletedRun(CStr(data("archive")))
            Dim summary As New JObject()
            For Each field In {"phase","s","m","start","level","pos","pct","passed"}
                If previous.State(field) IsNot Nothing Then summary(field)=previous.State(field).DeepClone()
            Next
            Return New With {.path=LearningView.Details(previous),.state=summary}
        End If
        Check(data("archive") Is Nothing)
        If op="explore" Then
            Dim pathId As Guid
            Check(Guid.TryParse(CStr(data("path")),pathId),404)
            Dim published=PublishedPreview(pathId)
            Return LearningView.Explore(JObject.Parse(CStr(published("Body"))),JArray.Parse(CStr(published("Levels"))))
        End If
        Dim row=Enrollment(actor)
        Check(row IsNot Nothing,409)
        Dim run=LoadRun(row)
        Dim changed=False
        If op<>"load" Then AssertVersion(row)
        If op="review" Then
            Dim i=CInt(data("s")),j=CInt(data("m"))
            Check(i>=0 AndAlso j>=0 AndAlso run.OpenLesson(i,j))
            Check(run.Phase<>"watch" OrElse i<>run.StageIndex OrElse j<>run.MaterialIndex)
            Dim replay=JObject.FromObject(New With {.stage=i,.material=j,.start=CBool(data("start")),.seconds=Math.Max(0,Math.Min(30,CDbl(data("seconds"))))})
            Command("INSERT dbo.LearningActivity(EnrollmentID,Actor,ActionName,Details) VALUES(@p0,@actor,'review',@p1)",row("ID"),replay.ToString(Formatting.None)).ExecuteNonQuery()
            Return True
        End If
        If run.Expired() Then
            run.FinishExam()
            op="submit"
            changed=True
        Else
            Select Case op
                Case "load"
                Case "choose"
                    run.ChooseMaterial(CInt(data("m")))
                    changed=True
                Case "startFixed"
                    run.StartFixed()
                    changed=True
                Case "skip"
                    run.SkipExam()
                    changed=True
                Case "begin"
                    run.BeginExam()
                    run.Activity=JObject.FromObject(New With {.kind=run.Phase,.stage=run.StageIndex,.material=run.MaterialIndex})
                    changed=True
                Case "answer"
                    Check(data("index") IsNot Nothing AndAlso data("choice") IsNot Nothing)
                    run.Answer(CInt(data("index")),CInt(data("choice")))
                    changed=True
                Case "submit"
                    run.FinishExam()
                    changed=True
                Case "watch"
                    Check(run.Phase="watch" AndAlso CInt(data("s"))=run.StageIndex AndAlso CInt(data("m"))=run.MaterialIndex,409)
                    Dim lesson=run.Stages(run.StageIndex)("materials")(run.MaterialIndex)
                    Dim file=AssetRow(Guid.Parse(LearningView.Asset(lesson("video"))))
                    Dim duration=LearningView.Duration(FileManagerStorage.PhysicalPath("Academy",CStr(file(0))))
                    run.Watch(CDbl(data("seconds")),duration,CBool(data("starting")),CBool(data("finished")))
                    changed=True
                Case Else
                    Throw New ArgumentException("إجراء غير معروف.")
            End Select
        End If
        If changed Then Save(row,run,op)
        ' Avoid resending the entire randomized test bank on every radio choice.
        If op="answer" Then Return New With {.version=row("Version"),.accepted=True}
        Dim practical=LearningView.Practical(run)
        If practical IsNot Nothing Then
            practical("role")=Convert.ToString(Command("SELECT Title_Ar FROM dbo.Users_Types WHERE ID=@p0",run.Assessor()).ExecuteScalar())
        End If
        Return New With {.id=row("ID"),.version=row("Version"),.state=run.PublicState(),.practical=practical,
            .path=If(op="load" OrElse op="choose" OrElse op="submit" OrElse op="skip" OrElse op="startFixed" OrElse (op="watch" AndAlso CBool(data("finished"))),LearningView.Details(run),Nothing)}
    End Function

    Private Const CompletedSource As String=" FROM dbo.LearningEnrollments e
        JOIN dbo.LearningPaths p ON p.ID=e.PathID AND p.BrandID=e.BrandID AND p.Paused=0 AND p.Published IS NOT NULL
        JOIN dbo.LearningReleases r ON r.PathID=e.PathID AND r.Revision=e.Revision
        WHERE e.EmployeeID=@actor AND e.BrandID=@brand AND e.ClosedUtc IS NOT NULL
        AND e.Phase='done' AND JSON_VALUE(e.Progress,'$.phase')='done' AND ISNULL(JSON_VALUE(r.Body,'$.noReview'),'false')<>'true' "

    Private Function CompletedRun(value As String) As LearningRun
        Dim enrollmentId As Guid
        Check(Guid.TryParse(value,enrollmentId),404)
        Dim records=Rows("SELECT e.Progress,r.Body,r.Levels" & CompletedSource & " AND e.ID=@p0",enrollmentId)
        Check(records.Rows.Count=1,404)
        Return LoadRun(records.Rows(0))
    End Function

    Private Function Catalog() As Object
        Dim items As New JArray()
        Dim sql="SELECT p.ID,p.Position,p.Paused,e.ID Enrolled,e.Phase,r.Revision,r.Body FROM dbo.LearningPaths p
            JOIN dbo.UsersMembers u ON u.ID=@actor " & Career & "
            LEFT JOIN dbo.LearningEnrollments e ON e.PathID=p.ID AND e.EmployeeID=@actor AND e.ClosedUtc IS NULL AND e.BrandID=@brand AND " & CurrentJob & "
            JOIN dbo.LearningReleases r ON r.PathID=p.ID AND r.Revision=ISNULL(e.Revision,p.Published)
            WHERE p.BrandID=@brand AND p.Paused=0 AND p.Published IS NOT NULL ORDER BY p.Position,p.ID"
        For Each row As DataRow In Rows(sql).Rows
            Dim course=JObject.Parse(CStr(row("Body")))
            If IsDBNull(row("Enrolled")) AndAlso CBool(If(course("privateCatalog"),New JValue(False))) Then Continue For
            Dim info=LearningView.Outline(course,False)
            info("id")=row("ID").ToString()
            info("revision")=CInt(row("Revision"))
            info("assigned")=Not IsDBNull(row("Enrolled"))
            info("phase")=row("Phase").ToString()
            items.Add(info)
        Next
        ' Keep one card per release, preferring the current enrollment.
        For Each record As DataRow In Rows("SELECT e.ID,e.PathID,e.Revision,r.Body" & CompletedSource & " ORDER BY p.Position,e.AssignedUtc DESC").Rows
            Dim pid=record("PathID").ToString(),rev=CInt(record("Revision"))
            Dim card=items.OfType(Of JObject)().FirstOrDefault(Function(x) CStr(x("id"))=pid AndAlso CInt(x("revision"))=rev)
            If card Is Nothing Then
                card=LearningView.Outline(JObject.Parse(CStr(record("Body"))),False)
                card("id")=pid
                card("revision")=rev
                card("assigned")=False
                items.Add(card)
            End If
            If Not CBool(card("assigned")) AndAlso card("archive") Is Nothing Then
                card("archive")=record("ID").ToString()
                card("phase")="done"
            End If
        Next
        Return items
    End Function

    Private Function Enrollment(employee As Integer, Optional checkJob As Boolean=True, Optional writing As Boolean=True) As DataRow
        Dim sql="SELECT e.ID,e.EmployeeID,e.Version,e.Progress,e.AssessorType,e.BrandID,e.PathID,r.Body,r.Levels
             FROM dbo.LearningEnrollments e " & If(writing,"WITH(UPDLOCK,HOLDLOCK)","") & "
             JOIN dbo.UsersMembers u ON u.ID=e.EmployeeID AND u.Brand_ID=e.BrandID " & Career & "
             JOIN dbo.LearningPaths p ON p.ID=e.PathID AND p.Paused=0 AND p.Published IS NOT NULL AND p.BrandID=e.BrandID
             JOIN dbo.LearningReleases r ON r.PathID=e.PathID AND r.Revision=e.Revision
             WHERE e.EmployeeID=@p0 AND e.ClosedUtc IS NULL AND " & Active & If(checkJob," AND " & CurrentJob,"")
        Dim tbl=Rows(sql,employee)
        Return If(tbl.Rows.Count=1,tbl.Rows(0),Nothing)
    End Function
    Private Function LoadRun(row As DataRow) As LearningRun
        Return New LearningRun(JObject.Parse(CStr(row("Body"))),JArray.Parse(CStr(row("Levels"))),JObject.Parse(CStr(row("Progress"))),stamp)
    End Function
    Private Sub AssertVersion(row As DataRow)
        Check(CStr(data("id"))=row("ID").ToString() AndAlso CInt(data("version"))=CInt(row("Version")),409)
    End Sub
    Private Sub Save(row As DataRow, run As LearningRun, op As String)
        Dim sql="UPDATE dbo.LearningEnrollments SET Progress=@p0,Phase=@p1,AssessorType=NULLIF(@p2,0),Version=Version+1,UpdatedUtc=SYSUTCDATETIME()
            WHERE ID=@p3 AND Version=@p4 AND ClosedUtc IS NULL"
        Check(Command(sql,run.State.ToString(Formatting.None),run.Status(),run.Assessor(),row("ID"),row("Version")).ExecuteNonQuery()=1,409)
        row("Version")=CInt(row("Version"))+1
        If run.Activity IsNot Nothing Then
            run.Activity("nextPhase")=run.Phase
            run.Activity("nextStage")=run.StageIndex
            Command("INSERT dbo.LearningActivity(EnrollmentID,Actor,ActionName,Details) VALUES(@p0,@actor,@p1,@p2)",row("ID"),op,run.Activity.ToString(Formatting.None)).ExecuteNonQuery()
        End If
    End Sub

    Private Function AssetRow(id As Guid) As DataRow
        Dim t=Rows("SELECT RelativePath,OriginalName,Mime FROM dbo.LearningAssets WHERE ID=@p0",id)
        Check(t.Rows.Count=1,404)
        Return t.Rows(0)
    End Function
    Private Function PublishedPreview(pathId As Guid) As DataRow
        Dim releases=Rows("SELECT r.Body,r.Levels FROM dbo.LearningPaths p
            JOIN dbo.LearningReleases r ON r.PathID=p.ID AND r.Revision=p.Published
            WHERE p.ID=@p0 AND p.BrandID=@brand AND p.Paused=0",pathId)
        Check(releases.Rows.Count=1 AndAlso Not CBool(If(JObject.Parse(CStr(releases.Rows(0)("Body")))("privateCatalog"),New JValue(False))),404)
        Return releases.Rows(0)
    End Function

    Private Sub Serve(ctx As HttpContext)
        Dim id As Guid
        Check(Guid.TryParse(ctx.Request.QueryString("asset"),id),404)
        Dim preview=ctx.Request.QueryString("preview")
        Dim archive=ctx.Request.QueryString("archive")
        If archive IsNot Nothing Then
            Check(preview Is Nothing AndAlso LearningView.CanRead(CompletedRun(archive),id.ToString()))
        ElseIf preview IsNot Nothing Then
            Dim pathId As Guid
            Check(Guid.TryParse(preview,pathId),404)
            Dim doc=JObject.Parse(CStr(PublishedPreview(pathId)("Body")))
            Check(LearningView.IntroAsset(doc,id.ToString()))
        Else
            Dim row=Enrollment(actor,True,False)
            Dim allowed=row IsNot Nothing AndAlso LearningView.CanRead(LoadRun(row),id.ToString())
            If Not allowed Then
                Dim pathId As Guid
                Check(Guid.TryParse(ctx.Request.QueryString("cover"),pathId))
                Dim cover=Command("SELECT r.Body FROM dbo.LearningPaths p JOIN dbo.LearningReleases r ON r.PathID=p.ID AND r.Revision=p.Published
                    WHERE p.ID=@p0 AND p.BrandID=@brand AND p.Paused=0",pathId).ExecuteScalar()
                Check(cover IsNot Nothing AndAlso Not CBool(If(JObject.Parse(CStr(cover))("privateCatalog"),New JValue(False))) AndAlso LearningView.Asset(JObject.Parse(CStr(cover))("image"))=id.ToString())
            End If
        End If
        LearningHandler.SendMedia(ctx,AssetRow(id))
    End Sub

    Private Function Evaluation(op As String) As Object
        Dim sql="SELECT e.ID id,e.Version version,e.EmployeeID employee,u.FullName_Ar name,e.Progress,r.Body,r.Levels
            FROM dbo.LearningEnrollments e JOIN dbo.UsersMembers u ON u.ID=e.EmployeeID AND u.Brand_ID=e.BrandID " & Career & "
            JOIN dbo.Brands b ON b.ID=e.BrandID AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0
            JOIN dbo.LearningPaths p ON p.ID=e.PathID AND p.BrandID=e.BrandID AND p.Paused=0 AND p.Published IS NOT NULL
            JOIN dbo.LearningReleases r ON r.PathID=e.PathID AND r.Revision=e.Revision
            JOIN dbo.UsersMembers a ON a.ID=@actor JOIN dbo.Users_Types t ON t.ID=e.AssessorType
            WHERE e.ClosedUtc IS NULL AND " & Active & " AND " & CurrentJob & " AND " & Eligible
        If op="evaluate" Then
            Dim row=Enrollment(CInt(data("employee")))
            Check(row IsNot Nothing,409)
            AssertVersion(row)
            Check(Rows(sql & " AND e.ID=@p0",row("ID")).Rows.Count=1)
            Dim run=LoadRun(row)
            Check(run.Assessor()=role)
            ' Proof is saved in the assessment transaction only after eligibility is checked.
            LearningRun.Require(proof IsNot Nothing OrElse Not CBool(If(run.PracticalNode()("evidenceRequired"),New JValue(False))),"أرفق صورة إثبات الفحص.")
            run.Evaluate(TryCast(data("marks"),JArray))
            If proof IsNot Nothing Then
                LearningRun.Require(proof.ContentLength>=12 AndAlso proof.ContentLength<=4194304,"حجم الصورة المسموح حتى 4 ميغابايت.")
                Dim bytes=New System.IO.BinaryReader(proof.InputStream).ReadBytes(proof.ContentLength)
                Dim header=BitConverter.ToString(bytes,0,8)
                Dim mime=If(header="89-50-4E-47-0D-0A-1A-0A","image/png",If(header.StartsWith("FF-D8-FF"),"image/jpeg",""))
                LearningRun.Require(mime<>"","أرفق صورة JPEG أو PNG.")
                Dim evidenceId=Guid.NewGuid()
                Command("INSERT dbo.LearningEvidence(ID,EnrollmentID,Actor,Mime,Photo) VALUES (@p0,@p1,@actor,@p2,@p3)",evidenceId,row("ID"),mime,bytes).ExecuteNonQuery()
                run.Activity("evidence")=evidenceId.ToString()
            End If
            Dim note=If(CStr(data("note")),"").Trim()
            Dim notes=TryCast(data("notes"),JArray)
            LearningRun.Require(note.Length<=1000,"اختصر ملاحظة التقييم.")
            LearningRun.Require(CBool(run.State("decision")("pass")) OrElse Not CBool(If(run.PracticalNode()("reasonRequired"),New JValue(False))) OrElse Not String.IsNullOrWhiteSpace(note),"أدخل سبب عدم الاجتياز.")
            run.Activity("note")=note
            If notes IsNot Nothing Then
                LearningRun.Require(notes.Count=data("marks").Count() AndAlso notes.All(Function(n) n.Type=JTokenType.String AndAlso CStr(n).Length<=500),"راجع ملاحظات البنود.")
                run.Activity("notes")=notes.DeepClone()
            End If
            Save(row,run,op)
            Return run.State("decision")
        End If
        Dim list As New List(Of Object)
        For Each row As DataRow In Rows(sql & " ORDER BY e.UpdatedUtc").Rows
            Dim run=LoadRun(row)
            If run.PracticalLimit() OrElse CLng(run.State("retry"))>stamp Then Continue For
            list.Add(New With {.id=row("id"),.version=row("version"),.employee=row("employee"),.name=row("name"),
                .path=CStr(run.Doc("ar")),.practical=LearningView.Practical(run),.previous=run.State("decision")})
        Next
        Return list
    End Function

    Private Function Manage(op As String) As Object
        If op="brands" Then Return Rows("SELECT ID id,Title_Ar name FROM dbo.Brands WHERE IsActive=1 AND ISNULL(IsDeleted,0)=0 ORDER BY Title_Ar")
        brand=CInt(data("brand"))
        Check(Command("SELECT ID FROM dbo.Brands WITH(HOLDLOCK) WHERE ID=@brand AND IsActive=1 AND ISNULL(IsDeleted,0)=0").ExecuteScalar() IsNot Nothing)
        If op="roster" Then
            Dim paths As New List(Of Object)
            For Each p As DataRow In Rows("SELECT p.ID,p.Published,JSON_VALUE(r.Body,'$.ar') AS PublishedName FROM dbo.LearningPaths p JOIN dbo.LearningReleases r ON p.ID=r.PathID AND p.Published=r.Revision
                    WHERE p.BrandID=@brand AND p.Paused=0 ORDER BY p.Position").Rows
                paths.Add(New With {.id=p("ID"),.rev=p("Published"),.name=CStr(p("PublishedName"))})
            Next
            Dim staff=Rows("SELECT u.ID employee,u.FullName_Ar name,u.Employee_Number number,b.Title_Ar branch,j.NameAr job,g.NameAr grade,
                e.ID id,e.Version version,e.PathID path,e.Revision rev,e.Phase phase,p.Paused paused,
                CASE WHEN e.ID IS NOT NULL AND (e.BrandID<>u.Brand_ID OR NOT (" & CurrentJob & ")) THEN 1 ELSE 0 END changed
                FROM dbo.UsersMembers u " & Career & "
                LEFT JOIN dbo.Branches b ON b.ID=u.Branch_ID LEFT JOIN dbo.AcademyStructure j ON j.ID=c.JobID
                LEFT JOIN dbo.AcademyStructure g ON g.ID=c.GradeID
                LEFT JOIN dbo.LearningEnrollments e ON e.EmployeeID=u.ID AND e.ClosedUtc IS NULL
                LEFT JOIN dbo.LearningPaths p ON p.ID=e.PathID
                WHERE u.Brand_ID=@brand AND " & Active & " OPTION (LOOP JOIN, MAXDOP 1)")
            ' The roster already needs every row. Sorting MAX names in SQL caused a
            ' large workspace grant and long RESOURCE_SEMAPHORE waits on small brands.
            staff.DefaultView.Sort="changed DESC, name ASC, employee ASC"
            Return New With {.paths=paths,.staff=staff.DefaultView.ToTable()}
        End If

        Dim employee=CInt(data("employee"))
        Dim staffRow=Rows("SELECT c.JobID,c.GradeID FROM dbo.UsersMembers u WITH(UPDLOCK,HOLDLOCK) " & Career &
            " WHERE u.ID=@p0 AND u.Brand_ID=@brand AND " & Active,employee)
        Check(staffRow.Rows.Count=1)
        Dim current=Rows("SELECT ID,Version,PathID,Revision,JobID,GradeID,BrandID FROM dbo.LearningEnrollments WITH(UPDLOCK,HOLDLOCK) WHERE EmployeeID=@p0 AND ClosedUtc IS NULL",employee)
        If current.Rows.Count>0 Then
            AssertVersion(current.Rows(0))
        Else
            Check(String.IsNullOrWhiteSpace(CStr(data("id"))),409)
        End If
        If op="grant" Then
            Dim row=Enrollment(employee)
            Check(row IsNot Nothing,409)
            Dim run=LoadRun(row)
            run.ExtraAttempt()
            Save(row,run,op)
            Return True
        End If
        If op="release" Then Check(current.Rows.Count>0,409)
        Dim pathId As Guid, revision As Integer
        Dim job=staffRow.Rows(0)("JobID"), grade=staffRow.Rows(0)("GradeID")
        If op="assign" Then
            Check(Guid.TryParse(CStr(data("path")),pathId),409)
            revision=CInt(data("rev"))
            Dim release=Command("SELECT r.Body FROM dbo.LearningPaths p WITH(HOLDLOCK)
                JOIN dbo.LearningReleases r ON r.PathID=p.ID AND r.Revision=p.Published
                WHERE p.BrandID=@brand AND p.ID=@p0 AND p.Paused=0 AND p.Published=@p1",pathId,revision).ExecuteScalar()
            Check(release IsNot Nothing,409)
            If current.Rows.Count>0 Then
                Dim last=current.Rows(0)
                LearningRun.Require(Not (CInt(last("BrandID"))=brand AndAlso DirectCast(last("PathID"),Guid)=pathId AndAlso CInt(last("Revision"))=revision AndAlso
                    Object.Equals(job,last("JobID")) AndAlso Object.Equals(grade,last("GradeID"))),"الموظف مرتبط بهذا الإصدار بالفعل.")
            End If
            Dim doc=JObject.Parse(CStr(release))
            Dim roles={doc}.Concat(doc("stages").Cast(Of JObject)()).Where(Function(o) Not CBool(If(o("noPractical"),New JValue(False)))).Select(Function(o) CInt(o("assessor"))).Distinct()
            For Each kind In roles
                Dim canAssess=Command("SELECT TOP 1 a.ID FROM dbo.UsersMembers u CROSS JOIN dbo.UsersMembers a JOIN dbo.Users_Types t ON t.ID=@p1
                    WHERE u.ID=@p0 AND " & Eligible,employee,kind).ExecuteScalar()
                LearningRun.Require(canAssess IsNot Nothing,"لا يوجد مقيّم مطابق لإحدى مراحل المسار أو الفحص النهائي. راجع الدور والفرع.")
            Next
        End If
        If current.Rows.Count>0 Then
            Command("UPDATE dbo.LearningEnrollments SET ClosedUtc=SYSUTCDATETIME(),ClosedBy=@actor WHERE ID=@p0",current.Rows(0)("ID")).ExecuteNonQuery()
        End If
        If op="assign" Then
            Command("INSERT dbo.LearningEnrollments(ID,EmployeeID,BrandID,PathID,Revision,JobID,GradeID,AssignedBy,Progress)
                VALUES(NEWID(),@p0,@brand,@p1,@p2,@p3,@p4,@actor,@p5)",employee,pathId,revision,job,grade,LearningRun.Initial().ToString(Formatting.None)).ExecuteNonQuery()
        End If
        Return True
    End Function
End Class
