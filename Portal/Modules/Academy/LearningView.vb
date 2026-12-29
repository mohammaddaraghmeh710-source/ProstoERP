Imports Newtonsoft.Json.Linq
Imports System.Linq
Imports System.IO

Friend NotInheritable Class LearningView
    Public Shared Function Asset(file As JToken) As String
        If Not TypeOf file Is JObject Then Return ""
        Return Guid.Parse(CStr(file("id"))).ToString()
    End Function

    Public Shared Function Outline(doc As JObject, expanded As Boolean) As JObject
        Dim info=New JObject From {{"name",CStr(doc("ar"))},{"en",CStr(doc("en"))},{"days",CInt(doc("days"))},
            {"intro",CStr(doc("descar"))},{"image",Asset(doc("image"))}}
        If doc("stages") IsNot Nothing Then
            info("n")=doc("stages").Count()
            info("m")=doc("stages").Sum(Function(s) s("materials").Count())
        End If
        If expanded Then
            For Each k In {"goals","outcomes"}
                info(k)=New JArray(doc(k).Select(Function(x) CStr(x("ar"))))
            Next
            info("video")=Asset(doc("video"))
        End If
        Return info
    End Function

    Public Shared Function Details(run As LearningRun) As JObject
        Return Course(run.Doc,run.Levels,run)
    End Function

    ' A catalog preview has no run and never contains lesson media or assessment data.
    Public Shared Function Explore(doc As JObject, levels As JArray) As JObject
        Return Course(doc,levels,Nothing)
    End Function

    Private Shared Function Course(doc As JObject,levels As JArray,run As LearningRun) As JObject
        Dim nodes=DirectCast(doc("stages"),JArray)
        Dim result=Outline(doc,True)
        For Each key In {"noPlacement","noPractical","certificate","validDays","noReview"}
            If doc(key) IsNot Nothing Then result(key)=doc(key).DeepClone()
        Next
        Dim stages As New JArray()
        For i As Integer=0 To nodes.Count-1
            Dim stage=DirectCast(nodes(i),JObject)
            Dim item=Outline(stage,True)
            item("freeOrder")=CBool(If(stage("freeOrder"),New JValue(False)))
            item("level")=levels.ToList().FindIndex(Function(l) CStr(l("id"))=CStr(stage("level")))
            Dim materials As New JArray()
            For j As Integer=0 To stage("materials").Count()-1
                Dim mat=stage("materials")(j)
                Dim available=run IsNot Nothing AndAlso run.OpenLesson(i,j) AndAlso Not (run.Phase="done" AndAlso CBool(If(doc("noReview"),New JValue(False))))
                Dim lesson=New JObject From {{"name",CStr(mat("ar"))},{"available",available}}
                If available Then
                    lesson("summary")=CStr(mat("summaryar"))
                    lesson("image")=Asset(mat("image"))
                    lesson("allowSpeed")=CBool(If(mat("allowSpeed"),New JValue(False)))
                    lesson("quick")=CStr(mat("post")("mode"))<>"off"
                    lesson("video")=Asset(mat("video"))
                    Dim files As New JArray()
                    For Each f As JToken In If(CBool(If(mat("noDownload"),New JValue(False))),New JArray(),DirectCast(mat("files"),JArray))
                        files.Add(New JObject From {{"id",Asset(f)},{"name",CStr(f("name"))}})
                    Next
                    lesson("files")=files
                End If
                materials.Add(lesson)
            Next
            item("materials")=materials
            stages.Add(item)
        Next
        result("stages")=stages
        result("levels")=New JArray(levels.Select(Function(l) New JObject From {{"name",If(CStr(l("symbol")),"") & CStr(l("ar"))},{"description",CStr(l("descar"))},{"min",CInt(l("min"))},{"max",CInt(l("max"))}}))
        Return result
    End Function

    Public Shared Function Practical(run As LearningRun) As JObject
        Dim node=run.PracticalNode()
        If node Is Nothing Then Return Nothing
        Dim checks As New JArray()
        For Each item As JToken In node("checks")
            checks.Add(New JObject From {{"retained",CBool(If(node("retryFailed"),New JValue(False))) AndAlso run.State("previousMarks") IsNot Nothing AndAlso CBool(run.State("previousMarks")(checks.Count))},{"groupName",CStr(item("groupName"))},{"instruction",CStr(item("instruction"))},{"name",CStr(item("ar"))},{"weight",CInt(item("weight"))},{"critical",CBool(If(item("critical"),New JValue(False)))}})
        Next
        Return New JObject From {{"limited",run.PracticalLimit()},{"retry",run.State("retry")},{"instructions",CStr(node("notesar"))},{"evidenceRequired",CBool(If(node("evidenceRequired"),New JValue(False)))},{"reasonRequired",CBool(If(node("reasonRequired"),New JValue(False)))},{"name",CStr(node("ar"))},{"pass",CInt(node("pass"))},
            {"allowed",CInt(node("allowedCriticalErrors"))},{"checks",checks},{"final",run.Phase="final"}}
    End Function

    Public Shared Function IntroAsset(doc As JObject, id As String) As Boolean
        If String.IsNullOrEmpty(id) Then Return False
        If Asset(doc("image"))=id OrElse Asset(doc("video"))=id Then Return True
        Return doc("stages").Any(Function(stage) Asset(stage("image"))=id OrElse Asset(stage("video"))=id)
    End Function

    ' Introductory media is independent of progress. Lessons and exams stay gated.
    Public Shared Function CanRead(run As LearningRun, id As String) As Boolean
        If IntroAsset(run.Doc,id) Then Return True
        If run.Phase="done" AndAlso CBool(If(run.Doc("noReview"),New JValue(False))) Then Return False
        For i As Integer=0 To run.StageIndex
            If Not run.OpenStage(i) Then Exit For
            Dim s=run.Stages(i)
            For j As Integer=0 To s("materials").Count()-1
                If Not run.OpenLesson(i,j) Then Exit For
                Dim m=s("materials")(j)
                If Asset(m("video"))=id OrElse Asset(m("image"))=id OrElse (Not CBool(If(m("noDownload"),New JValue(False))) AndAlso m("files").Any(Function(f) Asset(f)=id)) Then Return True
            Next
        Next
        Return run.Phase<>"done" AndAlso run.State("exam") IsNot Nothing AndAlso Not run.Expired() AndAlso run.State("exam")("questions").Any(Function(q) Asset(q("image"))=id OrElse q("options").Any(Function(o) Asset(o("image"))=id))
    End Function

    ' Movie header holds the timescale and duration. Skip mdat without reading video bytes.
    Private Shared Function Number(reader As BinaryReader, size As Integer) As Long
        Dim value As Long=0
        For i As Integer=1 To size
            value=value*256+reader.ReadByte()
        Next
        Return value
    End Function

    Public Shared Function Duration(file As String) As Double
        Using stream=IO.File.Open(file,FileMode.Open,FileAccess.Read,FileShare.Read), reader As New BinaryReader(stream)
            Dim limit=stream.Length, movie=False
            While stream.Position+8<=limit
                Dim start=stream.Position, size=Number(reader,4)
                Dim atom=Text.Encoding.ASCII.GetString(reader.ReadBytes(4))
                If size=1 Then size=Number(reader,8)
                If size=0 Then size=limit-start
                If size<stream.Position-start OrElse size>limit-start Then Exit While
                If atom="moov" AndAlso Not movie Then
                    movie=True
                    limit=start+size
                ElseIf movie AndAlso atom="mvhd" Then
                    Dim version=reader.ReadByte()
                    If version>1 Then Exit While
                    Dim width=If(version=0,4,8)
                    If stream.Position+7+width*3>start+size Then Exit While
                    stream.Position+=3+width*2
                    Dim scale=Number(reader,4), ticks=Number(reader,width)
                    If scale>0 AndAlso ticks>0 Then Return ticks/scale
                    Exit While
                Else
                    stream.Position=start+size
                End If
            End While
        End Using
        Throw New ArgumentException("تعذّر قراءة مدة الفيديو. راجع مسؤول الأكاديمية.")
    End Function
End Class
