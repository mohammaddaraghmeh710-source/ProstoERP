Imports Newtonsoft.Json.Linq
Imports System.Linq
Imports System.Web

' Operates on one immutable release. Only PublicState may leave the server.
Friend Class LearningRun
    Friend ReadOnly Doc As JObject
    Friend ReadOnly Levels As JArray
    Friend ReadOnly State As JObject
    Friend ReadOnly Stages As JArray
    Friend ReadOnly Clock As Long
    Friend Activity As JObject
    Private Shared ReadOnly Draw As New Random()

    Public Shared Function Initial() As JObject
        Return JObject.Parse("{phase:'new',s:0,m:0,start:0,level:null,passed:[],pos:{},pct:{},attempt:0,extra:0,retry:0}")
    End Function

    Public Sub New(content As JObject, bounds As JArray, progress As JObject, seconds As Long)
        Doc=content
        Levels=bounds
        LearningRules.ExpandLevelRanges(Levels)
        State=progress
        Clock=seconds
        Stages=DirectCast(Doc("stages"),JArray)
    End Sub

    Public Shared Sub Require(ok As Boolean, message As String)
        If Not ok Then Throw New ArgumentException(message)
    End Sub

    Friend ReadOnly Property Phase As String
        Get
            Return CStr(State("phase"))
        End Get
    End Property
    Friend ReadOnly Property StageIndex As Integer
        Get
            Return CInt(State("s"))
        End Get
    End Property
    Friend ReadOnly Property MaterialIndex As Integer
        Get
            Return CInt(State("m"))
        End Get
    End Property

    Friend Function OpenStage(i As Integer) As Boolean
        Return Phase<>"new" AndAlso i>=0 AndAlso i<=StageIndex
    End Function
    Friend Function OpenLesson(i As Integer, j As Integer) As Boolean
        Return OpenStage(i) AndAlso j>=0 AndAlso j<Stages(i)("materials").Count() AndAlso
            (Phase="done" OrElse i<StageIndex OrElse (Phase<>"pre" AndAlso (j<=MaterialIndex OrElse CBool(If(Stages(i)("freeOrder"),New JValue(False))))))
    End Function
    Friend Function PracticalNode() As JToken
        If Phase="pending" Then Return Stages(StageIndex)
        If Phase="final" Then Return Doc
        Return Nothing
    End Function
    Friend Function Assessor() As Integer
        Dim node=PracticalNode()
        Return If(node Is Nothing,0,CInt(node("assessor")))
    End Function
    Private Sub Place(level As Integer)
        Require(level>=0,"راجع حدود المستويات.")
        Dim first=Stages.ToList().FindIndex(Function(x) CStr(x("level"))=CStr(Levels(level)("id")))
        Require(first>=0,"لم يتم تعريف مرحلة لهذا المستوى.")
        For i As Integer=0 To first-1
            Dim unit=Stages(i)
            If CBool(If(unit("mandatory"),New JValue(False))) OrElse Levels.Any(Function(l) CStr(l("id"))=CStr(unit("level")) AndAlso CBool(If(l("mandatory"),New JValue(False)))) Then
                first=i
                Exit For
            End If
        Next
        State("start")=first
        State("s")=first
        State("level")=level
        Advance("watch")
    End Sub

    Public Sub StartFixed()
        Require(Phase="new" AndAlso CBool(If(Doc("noPlacement"),New JValue(False))) AndAlso State("exam") Is Nothing,"مسار غير متاح.")
        Place(Levels.ToList().FindIndex(Function(l) CStr(l("id"))=CStr(Doc("startLevel"))))
        Activity=New JObject From {{"stage",StageIndex},{"level",State("level")}}
    End Sub

    Public Sub SkipExam()
        Require(Phase<>"new" AndAlso State("exam") Is Nothing AndAlso Banks().Any(Function(b) CStr(b("mode"))="optional"),"هذا الاختبار إلزامي أو قيد التنفيذ.")
        Activity=New JObject From {{"stage",StageIndex},{"material",MaterialIndex},{"phase",Phase},{"skipped",True}}
        StepForward()
    End Sub

    Public Sub ChooseMaterial(index As Integer)
        Require(Phase="watch" AndAlso CBool(If(Stages(StageIndex)("freeOrder"),New JValue(False))) AndAlso OpenLesson(StageIndex,index),"أكمل متطلبات المادة الحالية.")
        Require(Not FinishedMaterial(index),"المادة مكتملة.")
        State("m")=index
        State.Remove("lastPing")
        State.Remove("credit")
        State.Remove("feedback")
        Activity=New JObject From {{"stage",StageIndex},{"material",index}}
    End Sub
    Private Function FinishedMaterial(index As Integer) As Boolean
        Return State("finishedLessons") IsNot Nothing AndAlso State("finishedLessons").Any(Function(t) CStr(t)=StageIndex & "-" & index)
    End Function
    Private Sub StepForward()
        Select Case Phase
            Case "pre"
                Advance("watch")
            Case "quick"
                If CBool(If(Stages(StageIndex)("freeOrder"),New JValue(False))) Then
                    If State("finishedLessons") Is Nothing Then State("finishedLessons")=New JArray()
                    DirectCast(State("finishedLessons"),JArray).Add(StageIndex & "-" & MaterialIndex)
                    For j As Integer=0 To Stages(StageIndex)("materials").Count()-1
                        If Not FinishedMaterial(j) Then
                            State("m")=j
                            Advance("watch")
                            Return
                        End If
                    Next
                    Advance("post")
                ElseIf MaterialIndex+1<Stages(StageIndex)("materials").Count() Then
                    State("m")=MaterialIndex+1
                    Advance("watch")
                Else
                    Advance("post")
                End If
            Case "post"
                Advance("pending")
            Case "pending"
                DirectCast(State("passed"),JArray).Add(StageIndex)
                If StageIndex+1=Stages.Count Then
                    Advance("final")
                Else
                    State("s")=StageIndex+1
                    State("m")=0
                    Advance("pre")
                End If
            Case "final"
                Advance("done")
        End Select
    End Sub

    Private Sub Advance(value As String)
        State("phase")=value
        State("attempt")=0
        State("extra")=0
        State("retry")=0
        State.Remove("exam")
        State.Remove("feedback")
        State.Remove("lastPing")
        State.Remove("credit")
        State.Remove("seenQuestions")
        State.Remove("bestScore")
        If value="done" Then State("completedAt")=Clock
        If value="pending" OrElse value="final" Then
            If CBool(If(PracticalNode()("noPractical"),New JValue(False))) Then StepForward()
        ElseIf Banks().Any(Function(b) CStr(b("mode"))="off") Then
            StepForward()
        End If
    End Sub

    ' The server bounds playback by both the MP4 duration and elapsed viewing time.
    Public Sub Watch(seconds As Double, duration As Double, starting As Boolean, finished As Boolean)
        Require(Phase="watch" AndAlso duration>0 AndAlso seconds>=0 AndAlso seconds<=duration+2,"راجع موضع الفيديو.")
        Dim key=StageIndex & "-" & MaterialIndex
        Dim old=If(State("pos")(key) Is Nothing,0.0,CDbl(State("pos")(key)))
        Dim elapsed=If(starting OrElse State("lastPing") Is Nothing,0L,Math.Max(0L,Math.Min(30L,Clock-CLng(State("lastPing")))))
        If State("views") Is Nothing Then State("views")=New JObject()
        If State("views")(key) Is Nothing Then State("views")(key)=JObject.FromObject(New With {.first=Clock,.sessions=0,.seconds=0,.duration=duration})
        Dim stats=State("views")(key)
        If starting Then stats("sessions")=CInt(stats("sessions"))+1
        stats("last")=Clock
        stats("seconds")=CLng(stats("seconds"))+elapsed
        State("lastPing")=Clock
        Dim rate=If(CBool(If(Stages(StageIndex)("materials")(MaterialIndex)("allowSpeed"),New JValue(False))),2.0,1.0)
        Dim credit=If(starting,0.0,CDbl(If(State("credit"),New JValue(0))))+elapsed*rate
        Dim current=Math.Max(old,Math.Min(Math.Min(duration,seconds),old+credit))
        State("credit")=Math.Max(0.0,Math.Min(2.0,credit-(current-old)))
        State("pos")(key)=current
        State("pct")(key)=Math.Min(99,Math.Floor(100*current/duration))
        If finished AndAlso current>0 AndAlso seconds>=duration-0.05 AndAlso current>=duration-0.05 Then
            State("pos")(key)=duration
            State("pct")(key)=100
            Activity=JObject.FromObject(New With {.stage=StageIndex,.material=MaterialIndex,.seconds=current})
            Advance("quick")
        End If
    End Sub

    Private Function Banks() As IEnumerable(Of JToken)
        Dim stage=Stages(StageIndex)
        Select Case Phase
            Case "new"
                If CBool(If(Doc("noPlacement"),New JValue(False))) Then Return Enumerable.Empty(Of JToken)()
                Return Stages.Select(Function(x) x("pre")).Where(Function(b) CStr(b("mode"))<>"off")
            Case "pre","post"
                Return {stage(Phase)}
            Case "quick"
                Return {stage("materials")(MaterialIndex)("post")}
        End Select
        Return Enumerable.Empty(Of JToken)()
    End Function

    Private Function ExamPolicy() As JObject
        Dim pools=Banks().ToList()
        If pools.Count=0 Then Return Nothing
        Dim minutes=pools.Sum(Function(b) CInt(b("minutes")))
        Dim total=pools.Sum(Function(b) CInt(b("count")))
        Dim left=pools.Min(Function(b) CInt(b("tries")))+CInt(State("extra"))-CInt(State("attempt"))
        Dim threshold=If(Phase="pre" OrElse Phase="new",0,CInt(pools.First()("pass")))
        Return JObject.FromObject(New With {.minutes=minutes,.count=total,.remaining=left,.pass=threshold,
            .optionalExam=Phase<>"new" AndAlso CStr(pools.First()("mode"))="optional",
            .noBack=pools.Any(Function(b) CBool(If(b("noBack"),New JValue(False)))),
            .wait=pools.Max(Function(b) CInt(b("wait"))),.retry=State("retry")})
    End Function

    Private Shared Function Shuffled(items As IEnumerable(Of JToken)) As List(Of JToken)
        Dim result=items.ToList()
        SyncLock Draw
            For i As Integer=result.Count-1 To 1 Step -1
                Dim j=Draw.Next(i+1)
                Dim tmp=result(i)
                result(i)=result(j)
                result(j)=tmp
            Next
        End SyncLock
        Return result
    End Function

    ' Each choice represents one complete ordering or one set of pairs.
    Private Shared Sub BuildArrangements(q As JObject)
        Dim original=q("options").ToList()
        Dim matching=CStr(q("kind"))="match"
        Dim options As New JArray()
        Dim seen As New HashSet(Of String)()
        For i As Integer=0 To 24
            Dim order=If(i=0,original,Shuffled(original))
            If i=1 Then order=original.AsEnumerable().Reverse().ToList()
            Dim name=String.Join("  /  ",order.Select(Function(o,j) If(matching,CStr(original(j)("ar")) & " ← " & CStr(o("matchar")),(j+1).ToString() & ". " & CStr(o("ar")))))
            If seen.Add(name) Then options.Add(New JObject From {{"ar",name},{"correct",i=0}})
            If options.Count>=4 OrElse (original.Count=2 AndAlso options.Count=2) Then Exit For
        Next
        q("options")=New JArray(Shuffled(options))
    End Sub
    Public Sub BeginExam()
        Dim policy=ExamPolicy()
        Require(policy IsNot Nothing AndAlso State("exam") Is Nothing,"لا يمكن بدء هذا الاختبار الآن.")
        Require(CInt(policy("remaining"))>0 AndAlso Clock>=CLng(State("retry")),"راجع المحاولات المتاحة ووقت الإعادة.")
        Dim picked As New JArray()
        For Each bank In Banks()
            Dim questions=DirectCast(bank("questions"),JArray)
            Dim mix=CBool(bank("mix"))
            For Each difficulty In If(mix,{"easy","medium","hard"},{"any"})
                Dim k=difficulty
                Dim n=CInt(bank(If(mix,k,"count")))
                If n=0 Then Continue For
                Dim pool=questions.Where(Function(q) Not CBool(If(q("inactive"),New JValue(False))) AndAlso (Not mix OrElse CStr(q("difficulty"))=k))
                Dim seen=If(TryCast(State("seenQuestions"),JArray),New JArray())
                Dim drawn=Shuffled(pool).OrderBy(Function(z) seen.Any(Function(a) CStr(a)=CStr(z("ar")))).Take(n).ToList()
                If CBool(If(bank("fixedOrder"),New JValue(False))) Then drawn=drawn.OrderBy(Function(z) questions.IndexOf(z)).ToList()
                For Each item In drawn
                    Dim q=DirectCast(item.DeepClone(),JObject)
                    If CStr(q("kind"))="order" OrElse CStr(q("kind"))="match" Then
                        BuildArrangements(q)
                    ElseIf CBool(bank("shuffle")) Then
                        q("options")=New JArray(Shuffled(DirectCast(q("options"),JArray)))
                    End If
                    ' Answer indexes remain private until grading.

                    q("reveal")=CBool(bank("show"))
                    picked.Add(q)
                Next
            Next
        Next
        Require(picked.Count=CInt(policy("count")) AndAlso picked.Count>0,"بنك الأسئلة غير مكتمل.")
        State("seenQuestions")=New JArray(picked.Select(Function(z) CStr(z("ar"))))
        Dim limit=CInt(policy("minutes"))
        State("exam")=New JObject From {{"questions",If(Banks().Any(Function(b) CBool(If(b("fixedOrder"),New JValue(False)))),picked,New JArray(Shuffled(picked)))},{"deadline",If(limit=0,0L,Clock+60L*limit)},{"answers",New JArray()}}
        State.Remove("feedback")
        State.Remove("decision")
    End Sub

    Public Function Expired() As Boolean
        Return State("exam") IsNot Nothing AndAlso CLng(State("exam")("deadline"))>0 AndAlso Clock>=CLng(State("exam")("deadline"))
    End Function

    Public Sub Answer(index As Integer, choice As Integer)
        Dim exam=State("exam")
        Require(exam IsNot Nothing AndAlso Not Expired(),"انتهى الاختبار.")
        Dim items=DirectCast(exam("questions"),JArray)
        Require(index>=0 AndAlso index<items.Count AndAlso choice>=0 AndAlso choice<items(index)("options").Count(),"خيار غير صالح.")
        Dim answers=DirectCast(exam("answers"),JArray)
        If CBool(ExamPolicy()("noBack")) Then Require(index>=answers.Count-1 AndAlso index<=answers.Count,"لا يمكنك الرجوع إلى السؤال السابق.")
        While answers.Count<=index
            answers.Add(-1)
        End While
        answers(index)=choice
    End Sub

    Public Sub FinishExam()
        Dim policy=ExamPolicy(), exam=TryCast(State("exam"),JObject)
        Require(exam IsNot Nothing AndAlso policy IsNot Nothing,"لا يوجد اختبار مفتوح.")
        Dim late=Expired()
        Dim answered=DirectCast(exam("answers"),JArray)
        Dim total As Long=0, earned As Long=0, review As New JArray()
        Dim incomplete=False, idx=0, criticalErrors=0
        For Each q As JToken In exam("questions")
            Dim chosen=If(idx<answered.Count,CInt(answered(idx)),-1)
            If chosen<0 Then incomplete=True
            Dim weight=CInt(q("weight"))
            total+=weight
            If chosen>=0 AndAlso CBool(q("options")(chosen)("correct")) Then
                earned+=weight
            ElseIf CBool(If(q("critical"),New JValue(False))) Then
                criticalErrors+=1
            End If
            If CBool(q("reveal")) Then
                Dim right=q("options").First(Function(o) CBool(o("correct")))
                review.Add(New JObject From {{"question",CStr(q("ar"))},{"answer",CStr(right("ar"))},{"explanation",CStr(q("explainar"))}})
            End If
            idx+=1
        Next
        Require(total>0 AndAlso (late OrElse Not incomplete),"أجب عن كل الأسئلة قبل التسليم.")
        Dim score=CInt(Math.Round(100.0*earned/total,MidpointRounding.AwayFromZero))
        Dim passed=If(Phase="new" OrElse Phase="pre",Not incomplete,score>=CInt(policy("pass")))
        Dim firstBank=Banks().First()
        If Phase<>"new" AndAlso Phase<>"pre" AndAlso firstBank("criticalLimit") IsNot Nothing Then passed=passed AndAlso criticalErrors<=CInt(firstBank("criticalLimit"))
        If Not passed AndAlso Banks().Any(Function(b) CBool(If(b("showAfterPass"),New JValue(False)))) Then review.Clear()
        Dim feedback=New JObject From {{"criticalErrors",criticalErrors},{"optionalExam",policy("optionalExam")},{"kind",Phase},{"score",score},{"pass",passed},{"expired",late},{"review",review}}
        If Phase="post" OrElse Phase="quick" Then
            Dim keepBest=CBool(If(firstBank("bestScore"),New JValue(False)))
            State("bestScore")=Math.Max(score,CInt(If(State("bestScore"),New JValue(0))))
            feedback("recordedScore")=If(keepBest,CInt(State("bestScore")),score)
            feedback("keepBest")=keepBest
        End If
        Activity=New JObject From {{"stage",StageIndex},{"material",MaterialIndex},{"result",feedback.DeepClone()},{"exam",exam.DeepClone()}}
        State.Remove("exam")
        If Not passed Then
            State("attempt")=CInt(State("attempt"))+1
            State("retry")=Clock+60L*CInt(policy("wait"))
        Else
            Select Case Phase
                Case "new"
                    Dim level=Levels.ToList().FindIndex(Function(x) score>=CInt(x("min")) AndAlso score<=CInt(x("max")))
                    Place(level)
                Case Else
                    StepForward()
            End Select
        End If
        State("feedback")=feedback
    End Sub

    Public Function Status() As String
        Dim policy=ExamPolicy()
        If PracticalLimit() Then Return "limit"
        If policy IsNot Nothing AndAlso Not CBool(policy("optionalExam")) AndAlso CInt(policy("remaining"))=0 Then Return "limit"
        Return Phase
    End Function

    Public Function PracticalLimit() As Boolean
        Dim node=PracticalNode()
        If node Is Nothing OrElse node("practicalTries") Is Nothing Then Return False
        Dim limit=CInt(node("practicalTries"))
        Return limit>0 AndAlso CInt(State("attempt"))>=limit+CInt(State("extra"))
    End Function
    Public Sub ExtraAttempt()
        Dim policy=ExamPolicy()
        Require(PracticalLimit() OrElse (policy IsNot Nothing AndAlso CInt(policy("remaining"))=0),"لا تزال هناك محاولة متاحة.")
        State("extra")=CInt(State("extra"))+1
        State("retry")=0
        Activity=New JObject From {{"stage",StageIndex},{"material",MaterialIndex},{"phase",Phase}}
    End Sub

    Public Sub Evaluate(marks As JArray)
        Dim node=PracticalNode()
        Require(node IsNot Nothing AndAlso marks IsNot Nothing AndAlso marks.Count=node("checks").Count(),"أكمل بنود الفحص.")
        Require(Not PracticalLimit() AndAlso Clock>=CLng(State("retry")),"راجع المحاولات المتاحة ووقت إعادة الفحص.")
        Dim score=0, errors=0
        For i As Integer=0 To marks.Count-1
            If CBool(If(node("retryFailed"),New JValue(False))) AndAlso State("previousMarks") IsNot Nothing AndAlso CBool(State("previousMarks")(i)) Then marks(i)=True
            Require(marks(i).Type=JTokenType.Boolean,"اختر نتيجة كل بند.")
            Dim item=node("checks")(i)
            If CBool(marks(i)) Then
                score+=CInt(item("weight"))
            ElseIf CBool(If(item("critical"),New JValue(False))) Then
                errors+=1
            End If
        Next
        Dim passed=score>=CInt(node("pass")) AndAlso errors<=CInt(node("allowedCriticalErrors"))
        Dim decision=New JObject From {{"score",score},{"errors",errors},{"pass",passed},{"kind",Phase},{"stage",StageIndex}}
        Activity=New JObject From {{"decision",decision.DeepClone()},{"marks",marks}}
        State.Remove("feedback")
        If passed Then
            State.Remove("previousMarks")
            StepForward()
        Else
            State("previousMarks")=marks.DeepClone()
            State("attempt")=CInt(State("attempt"))+1
            State("retry")=Clock+60L*CInt(If(node("practicalWait"),New JValue(0)))
        End If
        State("decision")=decision
    End Sub

    Friend Function PublicState() As JObject
        Dim result=New JObject()
        For Each key In {"phase","s","m","start","level","pos","pct","passed","feedback","decision","completedAt","finishedLessons"}
            If State(key) IsNot Nothing Then result(key)=State(key).DeepClone()
        Next
        Dim policy=ExamPolicy()
        If policy IsNot Nothing Then result("policy")=policy
        Dim exam=State("exam")
        If exam IsNot Nothing Then
            Dim items As New JArray()
            For Each q As JToken In exam("questions")
                items.Add(New JObject From {{"q",CStr(q("ar"))},{"image",LearningView.Asset(q("image"))},
                    {"pictures",New JArray(q("options").Select(Function(o) LearningView.Asset(o("image"))))},{"choices",New JArray(q("options").Select(Function(o) CStr(o("ar"))))}})
            Next
            result("exam")=New JObject From {{"deadline",exam("deadline")},{"items",items},{"a",exam("answers").DeepClone()}}
        End If
        Return result
    End Function
End Class
