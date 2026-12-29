Imports System.Data
Imports System.Web
Imports System.Linq
Imports System.Globalization
Imports Newtonsoft.Json.Linq

Public Class AcademyTracking
    Inherits PageBase
    Protected ReadOnly Property Token As String
        Get
            Return CStr(Session(If(SessionManager.GetInstance.Users.UserType=1,"AcademyStructureToken","EmployeeLearningToken")))
        End Get
    End Property
    Protected Overrides Sub OnInit(e As EventArgs)
        MyBase.OnInit(e)
        Response.Cache.SetNoStore()
        Dim u=SessionManager.GetInstance.Users
        If u Is Nothing Then
            Response.Redirect("~/Login.aspx")
            Return
        End If
        If u.UserType=7 OrElse CustomerPortalData.Current IsNot Nothing OrElse
            (u.UserType<>1 AndAlso u.UserType<>2 AndAlso Request.QueryString("employee")<>u.UserID.ToString() AndAlso Request.QueryString("employee")<>"me") Then
            AcademyStructure.DenyAccess(Me,"هذا الملف غير متاح لحسابك.")
            Return
        End If
        If String.IsNullOrEmpty(Token) Then Session(If(u.UserType=1,"AcademyStructureToken","EmployeeLearningToken"))=Guid.NewGuid().ToString("N")
    End Sub
End Class

' Keep the remote HR call separate from the learning snapshot and its SQL transaction.
Public Class TrackingHire
    Inherits HttpTaskAsyncHandler
    Implements System.Web.SessionState.IReadOnlySessionState
    Public Overrides Async Function ProcessRequestAsync(ctx As HttpContext) As System.Threading.Tasks.Task
        Dim response=ctx.Response
        response.Cache.SetNoStore()
        response.ContentType="application/json"
        response.TrySkipIisCustomErrors=True
        Dim u=SessionManager.GetInstance.Users
        Dim employee As Integer
        If u Is Nothing OrElse CustomerPortalData.Current IsNot Nothing OrElse u.UserType=7 OrElse
           ctx.Request.HttpMethod<>"POST" OrElse Not Integer.TryParse(ctx.Request.Form("employee"),employee) OrElse employee<=0 OrElse
           (u.UserType<>1 AndAlso u.UserID<>employee) Then
            response.StatusCode=403
            Return
        End If
        Dim token=TryCast(ctx.Session(If(u.UserType=1,"AcademyStructureToken","EmployeeLearningToken")),String)
        If String.IsNullOrEmpty(token) OrElse token<>ctx.Request.Headers("X-Academy") Then
            response.StatusCode=403
            Return
        End If
        Dim hired As String=Nothing
        Try
            Dim context=EmployeeHRData.Context(u.UserID,employee)
            Dim record=Await EmployeeHRData.Api(context).Employee(CInt(context("Employee_Number")))
            Dim field=record.GetValue("EmpStarted",StringComparison.OrdinalIgnoreCase)
            Dim day As DateTime
            If field IsNot Nothing AndAlso field.Type=JTokenType.Date Then
                day=field.Value(Of DateTime)()
            ElseIf field IsNot Nothing Then
                DateTime.TryParse(CStr(field),CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,day)
            End If
            If day.Year>1 Then hired=day.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture)
        Catch ex As Exception
            Diagnostics.Trace.TraceWarning("Learning profile, hire date unavailable: {0}",ex.GetType().Name)
        End Try
        response.Write(Newtonsoft.Json.JsonConvert.SerializeObject(New With {.hire=hired}))
    End Function
End Class

Partial Public Class TrainingHandler
    Private Shared Function Epoch(value As Object) As Long
        If IsDBNull(value) Then Return 0
        Return New DateTimeOffset(DateTime.SpecifyKind(CDate(value),DateTimeKind.Utc)).ToUnixTimeSeconds()
    End Function
    Private Shared ReadOnly zone As TimeZoneInfo=TimeZoneInfo.FindSystemTimeZoneById("Jordan Standard Time")
    Private Shared Function LocalDay(t As Long) As String
        Return If(t<=0,"",TimeZoneInfo.ConvertTime(DateTimeOffset.FromUnixTimeSeconds(t),zone).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture))
    End Function
    Private Shared Function DisplayColumn(ar As String,en As String,english As Boolean) As String
        Return If(english,"COALESCE(NULLIF("+en+",N''),"+ar+")",ar)
    End Function
    Private Shared Function Caption(n As JToken,en As Boolean) As String
        Return If(en AndAlso Not String.IsNullOrWhiteSpace(CStr(n("en"))),CStr(n("en")),CStr(n("ar")))
    End Function
    Private Function Tracking(op As String) As Object
        Dim profile=op="profile",en=CStr(data("lang"))="en"
        Dim target As Integer
        If profile Then
            If CStr(data("employee"))="me" Then
                target=actor
            Else
                Check(Integer.TryParse(CStr(data("employee")),target) AndAlso target>0)
            End If
        End If
        Check(role=1 OrElse role=2 OrElse (profile AndAlso target=actor))
        Dim scope="ISNULL(u.IsDeleted,0)=0 AND u.Type NOT IN (1,7)"
        If role<>1 Then
            scope &= " AND u.Brand_ID=@brand"
            If target<>actor Then scope &= " AND u.Branch_ID=(SELECT Branch_ID FROM dbo.UsersMembers WHERE ID=@actor)"
        End If
        If profile Then scope &= " AND u.ID=@p0"
        Dim fields=If(en,"u.Fullname_En,b.Title_En,d.Title_En,br.Title_En,us.Title_En,t.NameEn,r.NameEn,f.NameEn,j.NameEn,g.NameEn","")
        Dim arNames="u.FullName_Ar,b.Title_Ar,d.Title_Ar,br.Title_Ar,us.Title_Ar,t.NameAr,r.NameAr,f.NameAr,j.NameAr,g.NameAr".Split(","c)
        Dim keys="name,branch,department,brand,userStatus,branchType,region,family,job,grade".Split(","c)
        Dim cols=String.Join(",",arNames.Select(Function(a,k) DisplayColumn(a,If(en,fields.Split(","c)(k),a),en) & " [" & keys(k) & "]"))
        Dim sql="SELECT u.ID employee,u.Employee_Number number,u.User_Image photo,u.IsActive active,u.Brand_ID brandId,u.Branch_ID branchId,u.Department_ID deptId,
          c.Started jobDate,u.FullName_Ar arabicName,u.Fullname_En englishName," & cols & ",
          e.ID enrollment,e.AssignedUtc,e.UpdatedUtc,e.ClosedUtc,e.Phase,JSON_MODIFY(e.Progress,'$.exam',NULL) Progress,e.Revision,e.PathID,p.Paused,
          CASE WHEN e.ID IS NOT NULL AND (e.BrandID<>u.Brand_ID OR NOT (" & CurrentJob & ")) THEN 1 ELSE 0 END changed
          FROM dbo.UsersMembers u " & Career & "
          LEFT JOIN dbo.Brands br ON br.ID=u.Brand_ID LEFT JOIN dbo.Branches b ON b.ID=u.Branch_ID
          LEFT JOIN dbo.Departments d ON d.ID=u.Department_ID LEFT JOIN dbo.Users_Status us ON us.ID=u.Status
          LEFT JOIN dbo.BranchTypeLinks bl ON bl.BranchID=b.ID LEFT JOIN dbo.BranchTypes t ON t.ID=bl.TypeID
          LEFT JOIN dbo.AcademyStructure cov ON cov.Kind='coverage' AND cov.Archived=0 AND cov.BranchID=b.ID
          LEFT JOIN dbo.AcademyStructure r ON r.ID=cov.ParentID LEFT JOIN dbo.AcademyStructure f ON f.ID=c.FamilyID
          LEFT JOIN dbo.AcademyStructure j ON j.ID=c.JobID LEFT JOIN dbo.AcademyStructure g ON g.ID=c.GradeID
          LEFT JOIN dbo.LearningEnrollments e ON e.EmployeeID=u.ID " & If(profile,""," AND e.ClosedUtc IS NULL ") &
          If(role=1,""," AND e.BrandID=@brand ") & "
          LEFT JOIN dbo.LearningPaths p ON p.ID=e.PathID WHERE " & scope &
          " OPTION (LOOP JOIN, MAXDOP 1, MAX_GRANT_PERCENT=0.1, NO_PERFORMANCE_SPOOL)"
        ' The full roster is sorted after filtering. Avoid a large sort/hash workspace on small SQL Express instances.
        Dim records=Rows(sql,target)
        If profile Then Check(records.Rows.Count>0)
        Dim items As New List(Of JObject)
        Dim releases As New Dictionary(Of String,JObject)
        Dim histories As New List(Of JObject)
        Dim requested=If(CStr(data("enrollment")),"")
        Dim eventsByLink As New Dictionary(Of String,List(Of DataRow))
        Dim evsql="SELECT a.ID,a.EnrollmentID,a.ActionName,a.CreatedUtc," & If(profile,"a.Details","JSON_MODIFY(a.Details,'$.exam',NULL)") & " Details," & DisplayColumn("v.FullName_Ar","v.Fullname_En",en) & " reviewer
          FROM dbo.LearningActivity a JOIN dbo.LearningEnrollments e ON e.ID=a.EnrollmentID
          JOIN dbo.UsersMembers u ON u.ID=e.EmployeeID LEFT JOIN dbo.UsersMembers v ON v.ID=a.Actor
          WHERE " & scope & If(role=1,""," AND e.BrandID=@brand ") &
          If(profile,""," AND e.ClosedUtc IS NULL AND a.ActionName IN ('begin','submit','evaluate','startFixed','skip','watch') ") & " OPTION (LOOP JOIN, MAXDOP 1, MAX_GRANT_PERCENT=0.1, NO_PERFORMANCE_SPOOL)"
        If records.AsEnumerable().Any(Function(rr) Not rr.IsNull("enrollment")) Then
            For Each ev As DataRow In Rows(evsql,target).Select("", "ID ASC")
                Dim k=ev("EnrollmentID").ToString()
                If Not eventsByLink.ContainsKey(k) Then eventsByLink.Add(k,New List(Of DataRow))
                eventsByLink(k).Add(ev)
            Next
        End If
        For Each row As DataRow In records.Select("", "ClosedUtc ASC, AssignedUtc DESC")
            Dim it As New JObject
            For Each k In keys.Concat({"employee","number","photo","active","brandId","branchId","deptId","arabicName","englishName","enrollment"})
                it(k)=row(k).ToString()
            Next
            it("jobDate")=If(row.IsNull("jobDate"),"",CDate(row("jobDate")).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture))
            it("phase")="unlinked"
            it("status")="unlinked"
            it("linked")="no"
            it("timing")="none"
            it("percent")=0
            Dim link=row("enrollment").ToString()
            If link<>"" Then
                Dim cacheKey=row("PathID").ToString() & ":" & row("Revision").ToString()
                If Not releases.ContainsKey(cacheKey) Then
                    Dim release=Rows("SELECT Body,Levels FROM dbo.LearningReleases WHERE PathID=@p0 AND Revision=@p1",row("PathID"),row("Revision")).Rows(0)
                    releases.Add(cacheKey,New JObject From {{"doc",JObject.Parse(CStr(release("Body")))},{"levels",JArray.Parse(CStr(release("Levels")))}})
                End If
                Dim body=releases(cacheKey)
                Dim evs As List(Of DataRow)=Nothing
                If Not eventsByLink.TryGetValue(link,evs) Then evs=New List(Of DataRow)
                Dim full=profile AndAlso (If(requested="",row.IsNull("ClosedUtc"),link=requested))
                Summarize(it,row,body("doc"),body("levels"),evs,full,en)
                If profile Then histories.Add(New JObject From {{"id",link},{"path",it("path").DeepClone()},{"rev",it("rev").DeepClone()},{"start",it("assigned").DeepClone()},
                    {"closed",it("closed").DeepClone()},{"percent",it("percent").DeepClone()},{"status",it("status").DeepClone()}})
                If profile AndAlso Not full Then
                    If requested="" AndAlso items.Count=0 Then
                        Dim empty As New JObject
                        For Each k In keys.Concat({"employee","number","photo","active","jobDate","brandId","branchId","deptId"})
                            empty(k)=it(k).DeepClone()
                        Next
                        empty("linked")="no"
                        empty("status")="unlinked"
                        items.Add(empty)
                    End If
                    Continue For
                End If
            ElseIf requested<>"" AndAlso profile Then
                Continue For
            End If
            items.Add(it)
        Next
        If profile Then
            Check(items.Count=1)
            Return New With {.person=items(0),.history=histories.OrderByDescending(Function(v) CLng(v("start"))).ToList(),.admin=(role=1),.manager=(role=1 OrElse role=2),.self=(target=actor)}
        End If
        Return FilterTracking(items,op,en)
    End Function
    Private Sub Summarize(it As JObject,row As DataRow,doc As JToken,levels As JToken,events As List(Of DataRow),full As Boolean,en As Boolean)
        Dim st=JObject.Parse(CStr(row("Progress"))), phase=CStr(row("Phase"))
        Dim steps=DirectCast(doc("stages"),JArray), s=CInt(st("s")),m=CInt(st("m")),first=CInt(st("start"))
        Dim assigned=Epoch(row("AssignedUtc")),closed=Epoch(row("ClosedUtc")),updated=Epoch(row("UpdatedUtc"))
        Dim untilTime=If(closed>0,closed,If(phase="done",updated,stamp))
        Dim list As New JArray, log As New JArray, count=0, needed=0, waived=0
        Dim starts(steps.Count-1) As Long,ends(steps.Count-1) As Long,delays(steps.Count-1) As Long
        Dim waiting As Long=0,wait As Long=0,started As Long=0,examStart As Long=0
        Dim status=If(CBool(row("changed")),"changed",If(CBool(row("Paused")),"paused",phase))
        it("linked")="yes"
        it("status")=If(closed>0 AndAlso phase<>"done","closed",status)
        it("phase")=phase
        it("rev")=CInt(row("Revision"))
        it("path")=Caption(doc,en)
        it("pathId")=row("PathID").ToString()
        it("stage")=If(phase="new" OrElse phase="done" OrElse phase="final","","" & Caption(steps(s),en))
        it("level")=If(st("level").Type=JTokenType.Null,"",Caption(levels.ToList().First(Function(l) CStr(l("id"))=CStr(steps(s)("level"))),en))
        it("assigned")=assigned
        it("assignedDate")=LocalDay(assigned)
        it("closed")=closed
        it("updated")=updated
        it("days")=CInt(doc("days"))
        it("demo")=CBool(If(st("demo"),New JValue(0)))
        it("passed")=st("passed").Count()
        it("stageCount")=steps.Count
        If full Then
            Dim requiredChecks=If(CBool(If(doc("noPractical"),New JValue(False))),0,1)
            For Each node As JToken In steps.Skip(first)
                If Not CBool(If(node("noPractical"),New JValue(False))) Then requiredChecks+=1
            Next
            it("requiredChecks")=requiredChecks
        End If
        For Each ev In events
            Dim at=Epoch(ev("CreatedUtc")),action=CStr(ev("ActionName")),detail=JObject.Parse(CStr(ev("Details")))
            If action="review" Then
                Dim slot=CStr(detail("stage")) & "-" & CStr(detail("material"))
                If st("views") Is Nothing Then st("views")=New JObject()
                If st("views")(slot) Is Nothing Then st("views")(slot)=JObject.FromObject(New With {.first=at,.sessions=0,.seconds=0})
                Dim stats=st("views")(slot)
                If CBool(detail("start")) Then
                    stats("sessions")=CInt(stats("sessions"))+1
                    stats("replays")=CInt(If(stats("replays"),New JValue(0)))+1
                End If
                stats("last")=at
                stats("seconds")=CDbl(stats("seconds"))+CDbl(detail("seconds"))
                Continue For
            End If
            If started=0 Then started=at
            Dim entry=New JObject From {{"at",at},{"type",action},{"s",CInt(If(detail("stage"),New JValue(0)))},{"m",CInt(If(detail("material"),New JValue(0)))}}
            Dim index=CInt(entry("s"))
            If action="startFixed" Then starts(first)=at
            If detail("nextPhase") IsNot Nothing AndAlso action<>"evaluate" Then
                Dim afterPhase=CStr(detail("nextPhase")),nextIndex=CInt(detail("nextStage"))
                If afterPhase="pending" OrElse afterPhase="final" Then wait=at
                If action<>"startFixed" AndAlso action<>"begin" AndAlso CStr(detail.SelectToken("result.kind"))<>"new" AndAlso (nextIndex>index OrElse afterPhase="done" OrElse afterPhase="final") Then
                    ends(index)=at
                    If nextIndex>index Then starts(nextIndex)=at
                End If
            End If
            If action="begin" Then
                examStart=at
                entry("kind")=CStr(detail("kind"))
            ElseIf action="submit" Then
                Dim result=detail("result"),kind=CStr(result("kind")),passed=CBool(result("pass"))
                entry("score")=CInt(result("score"))
                entry("recordedScore")=CInt(If(result("recordedScore"),result("score")))
                entry("keepBest")=CBool(If(result("keepBest"),New JValue(False)))
                entry("kind")=kind
                entry("pass")=passed
                entry("expired")=CBool(result("expired"))
                If kind="new" AndAlso passed Then starts(first)=at
                If kind="post" AndAlso passed AndAlso detail("nextPhase") Is Nothing Then wait=at
                If full Then
                    If examStart>0 Then entry("duration")=Math.Max(0L,at-examStart)
                    Dim exam=detail("exam")
                    If examStart>0 AndAlso CLng(exam("deadline"))>0 Then entry("limit")=CLng(exam("deadline"))-examStart
                    Dim bank=If(kind="quick",steps(index)("materials")(CInt(entry("m")))("post"),steps(index)("post"))
                    entry("threshold")=If(kind="new" OrElse kind="pre",0,CInt(bank("pass")))
                    Dim questions As New JArray,correct=0
                    For Each q In exam("questions")
                        Dim n=questions.Count,choice=If(n<exam("answers").Count(),CInt(exam("answers")(n)),-1)
                        If choice>=0 AndAlso CBool(q("options")(choice)("correct")) Then correct+=1
                        Dim info=New JObject From {{"name",Caption(q,en)},{"weight",CInt(q("weight"))}}
                        If role=1 Then
                            info("options")=New JArray(q("options").Select(Function(o) New JObject From {{"label",Caption(o,en)},{"correct",CBool(o("correct"))}}))
                            info("choice")=choice
                        End If
                        questions.Add(info)
                    Next
                    entry("count")=questions.Count
                    entry("correct")=correct
                    If role=1 Then entry("questions")=questions
                End If
                examStart=0
            ElseIf action="evaluate" Then
                Dim decision=detail("decision"),kind=CStr(decision("kind")),passed=CBool(decision("pass"))
                index=CInt(decision("stage"))
                entry("s")=index
                entry("kind")=kind
                entry("pass")=passed
                entry("score")=CInt(decision("score"))
                entry("errors")=CInt(decision("errors"))
                entry("by")=ev("reviewer").ToString()
                If wait>0 Then
                    waiting+=Math.Max(0L,at-wait)
                    If kind="pending" Then delays(index)+=Math.Max(0L,at-wait)
                End If
                wait=If(passed,0L,at)
                If kind="pending" AndAlso passed Then
                    ends(index)=at
                    If index+1<steps.Count Then
                        starts(index+1)=at
                    ElseIf detail("nextPhase") Is Nothing OrElse CStr(detail("nextPhase"))="final" Then
                        wait=at
                    End If
                End If
                If full Then
                    Dim node=If(kind="final",doc,steps(index)),lines As New JArray
                    entry("threshold")=CInt(node("pass"))
                    entry("allowed")=CInt(node("allowedCriticalErrors"))
                    entry("note")=CStr(detail("note"))
                    If role=1 AndAlso detail("evidence") IsNot Nothing Then entry("evidence")=CStr(detail("evidence"))
                    For Each c In node("checks")
                        Dim line=New JObject From {{"label",Caption(c,en)},{"weight",CInt(c("weight"))},{"critical",CBool(If(c("critical"),New JValue(0)))},{"pass",CBool(detail("marks")(lines.Count))}}
                        If TypeOf detail("notes") Is JArray Then line("note")=CStr(detail("notes")(lines.Count))
                        lines.Add(line)
                    Next
                    entry("checks")=lines
                End If
            End If
            If full Then log.Add(entry)
        Next
        If wait>0 Then
            waiting+=Math.Max(0L,untilTime-wait)
            If phase="pending" Then delays(s)+=Math.Max(0L,untilTime-wait)
        End If
        Dim due=assigned+CLng(doc("days"))*86400L+waiting
        Dim remaining=CInt(Math.Ceiling((due-untilTime)/86400.0))
        it("started")=started
        it("waiting")=waiting
        it("due")=due
        it("remaining")=remaining
        it("timing")=If(due<untilTime,"late",If(phase="done","onTime",If(wait>0,"waiting",If(remaining<=2,"soon","onTime"))))
        it("progressState")=CStr(st("phase"))
        For i=0 To steps.Count-1
            Dim node=steps(i),lessons As New JArray
            Dim skipped=i<first,passed=st("passed").Any(Function(t) CInt(t)=i),opened=starts(i)>0 OrElse (i=s AndAlso CStr(st("phase"))<>"new")
            For j=0 To node("materials").Count()-1
                Dim mat=node("materials")(j),key=i & "-" & j
                Dim complete=Not skipped AndAlso (passed OrElse (i=s AndAlso (If(CBool(If(node("freeOrder"),New JValue(False))),st("finishedLessons") IsNot Nothing AndAlso st("finishedLessons").Any(Function(t) CStr(t)=key),j<m) OrElse {"post","pending","final","done"}.Contains(CStr(st("phase"))))))
                If skipped Then
                    waived+=1
                Else
                    needed+=1
                    If complete Then count+=1
                End If
                If full Then
                    Dim u=New JObject From {{"name",Caption(mat,en)},{"passed",complete},{"pct",CInt(If(st("pct")(key),New JValue(0)))},{"pos",CDbl(If(st("pos")(key),New JValue(0)))}}
                    If st("views") IsNot Nothing AndAlso st("views")(key) IsNot Nothing Then u("views")=st("views")(key).DeepClone()
                    lessons.Add(u)
                End If
            Next
            If full Then list.Add(New JObject From {{"name",Caption(node,en)},{"days",CInt(node("days"))},{"level",Caption(levels.ToList().First(Function(l) CStr(l("id"))=CStr(node("level"))),en)},
                {"status",If(skipped,"skipped",If(passed,"passed",If(opened,"current","locked")))},{"materials",lessons},{"started",starts(i)},{"ended",ends(i)},{"waiting",delays(i)}})
        Next
        it("completed")=count
        it("needed")=needed
        it("waived")=waived
        it("percent")=CInt(Math.Round(100.0*count/Math.Max(1,needed),MidpointRounding.AwayFromZero))
        If full Then
            it("stages")=list
            it("events")=log
            it("intro")=CStr(doc(If(en,"descen","descar")))
            it("s")=s
            it("m")=m
            it("start")=first
            it("image")=LearningView.Asset(doc("image"))
        End If
    End Sub
    Private Function FilterTracking(all As List(Of JObject),op As String,en As Boolean) As Object
        Dim input=TryCast(data("filters"),JObject)
        If input Is Nothing Then input=New JObject()
        Dim getF As Func(Of String,String)=Function(k) If(CStr(input(k)),"").Trim()
        Dim choices As New JObject,query=all.AsEnumerable()
        Dim keys="brand,region,branchType,branch,department,family,job,grade,path,level,stage".Split(","c)
        For Each key In keys
            Dim parents=If(key="branch","brand,region,branchType",If(key="department","brand,branch",If(key="grade","brand,family,job",If(key="job","brand,family",If(key="stage","brand,path,level",If(key="level","brand,path",If(key="brand","","brand")))))))
            Dim filters=parents.Split(","c).Where(Function(k) k<>"" AndAlso getF(k)<>"").ToList()
            choices(key)=New JArray(all.Where(Function(x) filters.All(Function(k) CStr(x(k))=getF(k))).Select(Function(x) CStr(x(key))).Where(Function(v) v<>"").Distinct().OrderBy(Function(v) v))
        Next
        For Each key In keys.Concat({"linked","timing","status"})
            Dim field=key,value=getF(key)
            If value<>"" Then query=query.Where(Function(x) CStr(x(field))=value)
        Next
        Dim term=getF("q"),lo=getF("min"),hi=getF("max"),since=getF("from"),untilDay=getF("to")
        If term<>"" Then query=query.Where(Function(x) (CStr(x("arabicName")) & " " & CStr(x("englishName")) & " " & CStr(x("number"))).IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0)
        If lo<>"" Then query=query.Where(Function(x) CStr(x("linked"))="yes" AndAlso CInt(x("percent"))>=Val(lo))
        If hi<>"" Then query=query.Where(Function(x) CStr(x("linked"))="yes" AndAlso CInt(x("percent"))<=Val(hi))
        If since<>"" Then query=query.Where(Function(x) String.CompareOrdinal(CStr(x("assignedDate")),since)>=0)
        If untilDay<>"" Then query=query.Where(Function(x) CStr(x("linked"))="yes" AndAlso String.CompareOrdinal(CStr(x("assignedDate")),untilDay)<=0)
        Dim metrics As New JObject,group=getF("metric")
        For Each k In {"all","unlinked","new","active","waiting","late","done","limit"}
            Dim metric=k
            metrics(metric)=query.Where(Function(x) InGroup(x,metric)).Count()
        Next
        If group<>"" Then query=query.Where(Function(x) InGroup(x,group))
        Dim ordering=If(CStr(data("sort")),"name"),desc=CBool(If(data("desc"),New JValue(0)))
        If Not {"name","percent","assigned","path","number","status","remaining"}.Contains(ordering) Then ordering="name"
        Dim keyOf As Func(Of JObject,IComparable)=Function(x)
            If {"percent","assigned","remaining"}.Contains(ordering) Then Return CLng(If(x(ordering),New JValue(0)))
            If ordering="number" Then Return Val(CStr(x("number")))
            Return CStr(x(ordering))
        End Function
        Dim ordered=If(desc,query.OrderByDescending(keyOf),query.OrderBy(keyOf)).OrderByDescending(Function(x) term<>"" AndAlso CStr(x("number"))=term).ToList()
        If op="exportTracking" Then Return TrackingBook(ordered,en)
        Dim page=Math.Max(0,Math.Min(CInt(If(data("page"),New JValue(0))),Math.Max(0,(ordered.Count-1)\20)))
        Return New With {.rows=ordered.Skip(20*page).Take(20).ToList(),.count=ordered.Count,.page=page,.metrics=metrics,.options=choices,.admin=(role=1)}
    End Function
    Private Shared Function InGroup(x As JObject,k As String) As Boolean
        Dim status=CStr(x("status"))
        Select Case k
            Case "all"
                Return True
            Case "late"
                Return CStr(x("timing"))="late" AndAlso status<>"done"
            Case "active"
                Return {"pre","watch","quick","post"}.Contains(status) OrElse (status="new" AndAlso CLng(If(x("started"),New JValue(0)))>0)
            Case "waiting"
                Return status="pending" OrElse status="final"
            Case "new"
                Return status="new" AndAlso CLng(If(x("started"),New JValue(0)))=0
        End Select
        Return status=k
    End Function
    Private Shared Function TrackingBook(rows As List(Of JObject),en As Boolean) As Byte()
        Using wb As New ClosedXML.Excel.XLWorkbook(),stream As New IO.MemoryStream()
            Dim sheet=wb.Worksheets.Add(If(en,"Training","متابعة الموظفين"))
            sheet.RightToLeft=Not en
            Dim headings=If(en,"No.|Employee|Brand|Branch|Department|Title|Grade|Path|Revision|Level|Stage|Completed|Required|Progress %|Status|Assigned|Due|Waiting hours|Demo",
                "الرقم|الموظف|العلامة|الفرع|القسم|المسمى|الدرجة|المسار|الإصدار|المستوى|المرحلة|المجتاز|المطلوب|الإنجاز %|الحالة|الربط|الموعد المتوقع|ساعات الانتظار|تجريبي").Split("|"c)
            Dim keys="number,name,brand,branch,department,job,grade,path,rev,level,stage,completed,needed,percent,status,assignedDate,due,waiting,demo".Split(","c)
            Dim phases="unlinked,new,watch,pre,quick,post,pending,final,limit,done,changed,paused".Split(","c)
            Dim labels=If(en,"Unlinked,Placement,Watching,Pre-test,Quiz,Post-test,Practical,Final practical,Attempts exhausted,Completed,Needs review,Paused","غير مرتبط,تحديد المستوى,مشاهدة,قبلي,سريع,بعدي,فحص المرحلة,فحص نهائي,استنفد المحاولات,مكتمل,بحاجة لمراجعة,موقوف").Split(","c)
            For j=0 To keys.Length-1
                sheet.Cell(1,j+1).Value=headings(j)
                sheet.Column(j+1).Width=If(j=1 OrElse j=7,34,21)
            Next
            sheet.Row(1).Style.Font.Bold=True
            sheet.SheetView.FreezeRows(1)
            Dim i=1
            For Each x In rows
                i+=1
                For j=0 To keys.Length-1
                    Dim k=keys(j),v=If(CStr(x(k)),"")
                    If v="" Then Continue For
                    If k="status" AndAlso Array.IndexOf(phases,v)>=0 Then v=labels(Array.IndexOf(phases,v))
                    If k="due" Then v=LocalDay(CLng(x(k)))
                    If k="waiting" Then v=Math.Round(CDbl(x(k))/3600,2).ToString()
                    If {"percent","completed","needed","waiting"}.Contains(k) Then
                        If CStr(x("linked"))="yes" Then sheet.Cell(i,j+1).Value=CDbl(v)
                    Else
                        sheet.Cell(i,j+1).Value=If("=+-@".Contains(v.FirstOrDefault().ToString()),"'" & v,v)
                    End If
                Next
            Next
            wb.SaveAs(stream)
            Return stream.ToArray()
        End Using
    End Function
End Class
