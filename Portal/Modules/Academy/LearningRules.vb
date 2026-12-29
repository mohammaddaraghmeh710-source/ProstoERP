Imports Newtonsoft.Json.Linq
Imports System.Linq
Imports System.Text.RegularExpressions

Friend NotInheritable Class LearningRules
    Private Shared Sub Require(ok As Boolean,message As String)
        If Not ok Then Throw New ArgumentException(message)
    End Sub

    Private Shared Sub Bilingual(o As JToken, label As String, Optional prefix As String="")
        Dim ar=If(CStr(o(prefix & "ar")),""),en=If(CStr(o(prefix & "en")),"")
        Require(Regex.IsMatch(Regex.Replace(ar,"<[^>]*>",""),"[ء-ي]") AndAlso Regex.IsMatch(Regex.Replace(en,"<[^>]*>",""),"[A-Za-z]"),label & " مطلوب بالعربية والإنجليزية.")
    End Sub

    Private Shared Function Num(o As JToken,k As String,lo As Integer,Optional hi As Integer=100) As Integer
        Dim n As Integer
        Require(o(k) IsNot Nothing AndAlso Integer.TryParse(CStr(o(k)),n) AndAlso n>=lo AndAlso n<=hi,"راجع القيم الرقمية في " & CStr(o("ar")) & " (" & lo & " – " & hi & ").")
        Return n
    End Function

    ' Older definitions stored only inclusive lower bounds.
    Public Shared Sub ExpandLevelRanges(items As JArray)
        For i As Integer=0 To items.Count-1
            If items(i)("max") Is Nothing Then
                items(i)("max")=If(i+1<items.Count,CInt(items(i+1)("min"))-1,100)
            End If
        Next
    End Sub

    Public Shared Sub CheckLevels(items As JArray)
        Dim prev=-1
        Dim ids As New HashSet(Of Guid)
        Dim names As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For Each l As JObject In items
            Bilingual(l,"اسم المستوى")
            Require(ids.Add(Guid.Parse(CStr(l("id")))) AndAlso names.Add(CStr(l("ar")).Trim()) AndAlso names.Add(CStr(l("en")).Trim()),"لا تكرر اسم المستوى.")
            Dim n=Num(l,"min",0), upper=Num(l,"max",0)
            Require(n<=upper,"حد البداية أكبر من حد النهاية في " & CStr(l("ar")))
            Require(n=prev+1,"يجب أن يبدأ مستوى " & CStr(l("ar")) & " من " & (prev+1) & "% دون تداخل أو فجوات.")
            Require(Regex.IsMatch(CStr(l("color")),"^#[a-fA-F0-9]{6}$"),"اختر لون المستوى.")
            prev=upper
        Next
        Require(prev>=0,"أضف مستوى واحدًا على الأقل.")
        Require(prev=100,"يجب أن ينتهي المستوى الأخير عند 100%.")
    End Sub

    Public Shared Sub CheckDefaults(cfg As JObject)
        Require(cfg IsNot Nothing,"أدخل إعدادات الأكاديمية.")
        For Each k In {"preMode","postMode","quickMode"}
            Require({"required","optional","off"}.Contains(CStr(cfg(k))),"راجع سياسة الاختبار.")
        Next
        Num(cfg,"pass",1)
        Num(cfg,"count",1,500)
        Num(cfg,"tries",1,100)
        Num(cfg,"minutes",0,1440)
        Num(cfg,"wait",0,525600)
    End Sub

    Private Shared Sub Practical(o As JObject)
        Num(o,"pass",1)
        Dim critical=DirectCast(o("checks"),JArray).Where(Function(c) CBool(If(c("critical"),New JValue(False)))).Count()
        Num(o,"allowedCriticalErrors",0,critical)
        Dim total=0
        For Each item As JObject In o("checks")
            Bilingual(item,"بند الفحص")
            total+=Num(item,"weight",0)
        Next
        Require(total=100,"يجب أن يكون مجموع أوزان الفحص 100 في " & CStr(o("ar")))
    End Sub

    Private Shared Sub Bank(b As JObject, placement As Boolean)
        Dim count=Num(b,"count",1,500)
        Dim questions=DirectCast(b("questions"),JArray).Where(Function(q) Not CBool(If(q("inactive"),New JValue(False)))).ToList()
        If b("criticalLimit") IsNot Nothing Then Num(b,"criticalLimit",0,500)
        Require(questions.Count>=count,"عدد أسئلة البنك أقل من العدد المطلوب.")
        If Not placement Then Num(b,"pass",1)
        Num(b,"tries",1,100)
        Num(b,"minutes",0,1440)
        Num(b,"wait",0,525600)
        Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For Each q As JObject In questions
            Bilingual(q,"السؤال")
            Require(seen.Add(CStr(q("ar")).Trim()),"يوجد سؤال مكرر في البنك.")
            Num(q,"weight",0)
            Require({"easy","medium","hard"}.Contains(CStr(q("difficulty"))),"راجع صعوبة السؤال.")
            Dim choices=DirectCast(q("options"),JArray)
            Dim correct=0
            Dim labels As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For Each opt As JObject In choices
                Bilingual(opt,"الخيار")
                Require(labels.Add(CStr(opt("ar")).Trim()) AndAlso labels.Add(CStr(opt("en")).Trim()),"راجع الخيارات المتكررة.")
                If CBool(opt("correct")) Then correct+=1
            Next
            Dim kind=CStr(q("kind"))
            If kind="match" Then
                For Each answer As JObject In choices
                    Bilingual(answer,"المطابقة","match")
                Next
                Require(choices.Select(Function(o) CStr(o("matchar")).Trim()).Distinct().Count()=choices.Count,"لا تكرر المطابقات.")
            End If
            If kind="order" OrElse kind="match" Then
                Require(choices.Count>=2 AndAlso choices.Count<=10,"أدخل من عنصرين إلى عشرة.")
                Continue For
            End If
            Require({"single","boolean"}.Contains(kind) AndAlso choices.Count>=2 AndAlso (kind<>"boolean" OrElse choices.Count=2) AndAlso correct=1,"راجع الإجابات الصحيحة للسؤال " & CStr(q("ar")))
        Next
        Dim total=0,positive=False
        For Each difficulty In {"easy","medium","hard","any"}
            Dim needed=If(CBool(b("mix")),If(difficulty="any",0,Num(b,difficulty,0,500)),If(difficulty="any",count,0))
            If needed=0 Then Continue For
            Dim pool=questions.Where(Function(q) difficulty="any" OrElse CStr(q("difficulty"))=difficulty).ToList()
            Require(pool.Count>=needed,"الأسئلة غير كافية لتوزيع الصعوبة.")
            If pool.Where(Function(q) CInt(q("weight"))=0).Count()<needed Then positive=True
            total+=needed
        Next
        Require(total=count AndAlso positive,"راجع توزيع الأسئلة وتأكد أن وزن الاختبار لا يمكن أن يكون صفرًا.")
    End Sub

    Private Shared Sub Asset(o As JObject,key As String,target As List(Of KeyValuePair(Of Guid,String)),required As Boolean)
        Dim f=o(key)
        If f Is Nothing OrElse f.Type=JTokenType.Null Then
            Require(Not required,"الفيديو مطلوب في " & CStr(o("ar")))
            Return
        End If
        target.Add(New KeyValuePair(Of Guid,String)(Guid.Parse(CStr(f("id"))),key))
    End Sub

    Public Shared Function CheckPath(doc As JObject,levels As JArray,publish As Boolean) As List(Of KeyValuePair(Of Guid,String))
        Dim assets As New List(Of KeyValuePair(Of Guid,String))
        Dim ids As New HashSet(Of Guid)
        Dim stages=DirectCast(doc("stages"),JArray)
        Dim prev=-1
        Require(Not publish OrElse stages.Count>0,"أضف مرحلة للمسار.")
        Dim nodes As New List(Of JObject) From {doc}
        nodes.AddRange(stages.Cast(Of JObject)())
        For Each node In nodes
            Dim stage=node IsNot doc
            Require(CStr(node("ar")).Length<=200 AndAlso CStr(node("en")).Length<=200,"الحد الأقصى للاسم 200 حرف.")
            Asset(node,"image",assets,False)
            Asset(node,"video",assets,publish AndAlso Not stage)
            For Each k In {"descar","descen","goalar","goalen","outar","outen"}
                node(k)=InformationPagesData.CleanGuideHtml(CStr(node(k)))
            Next
            If publish Then
                Bilingual(node,"الاسم")
                Bilingual(node,"الوصف أو الملخص","desc")
                For Each key In {"goals","outcomes"}
                    Dim label=If(key="goals","الأهداف","النتائج المتوقعة")
                    Dim entries=TryCast(node(key),JArray)
                    Require(entries IsNot Nothing AndAlso entries.Count>0,"أضف بندًا في قائمة " & label)
                    For Each entry As JObject In entries
                        Bilingual(entry,label)
                    Next
                Next
                Num(node,"days",1,36500)
                If Not CBool(If(node("noPractical"),New JValue(False))) Then
                    Practical(node)
                    If node("practicalTries") IsNot Nothing Then Num(node,"practicalTries",0)
                    If node("practicalWait") IsNot Nothing Then Num(node,"practicalWait",0,525600)
                End If
                If Not stage Then Num(node,"pos",1,1000000)
            End If
            If Not stage Then Continue For
            Require(ids.Add(Guid.Parse(CStr(node("id")))),"مرحلة مكررة.")
            Dim materials=DirectCast(node("materials"),JArray)
            Dim banks As New List(Of JObject) From {DirectCast(node("pre"),JObject),DirectCast(node("post"),JObject)}
            If publish Then
                Dim ix=levels.ToList().FindIndex(Function(l) CStr(l("id"))=CStr(node("level")))
                Require(ix>=0 AndAlso ix>=prev AndAlso ix<=prev+1,"رتّب المراحل حسب المستويات من الأدنى دون تخطي أي مستوى.")
                prev=ix
                Require(materials.Count>0,"أضف مادة تعليمية واحدة على الأقل لكل مرحلة.")
            End If
            For Each mat As JObject In materials
                mat.Remove("optional")
                Require(ids.Add(Guid.Parse(CStr(mat("id")))),"مادة مكررة.")
                If publish Then Bilingual(mat,"اسم المادة")
                Asset(mat,"video",assets,publish)
                Asset(mat,"image",assets,False)
                For Each f As JObject In mat("files")
                    assets.Add(New KeyValuePair(Of Guid,String)(Guid.Parse(CStr(f("id"))),"file"))
                Next
                banks.Add(DirectCast(mat("post"),JObject))
            Next
            For Each b In banks
                If publish Then
                    Require(b("mode") Is Nothing OrElse {"required","optional","off"}.Contains(CStr(b("mode"))),"راجع حالة الاختبار.")
                    If CStr(b("mode"))<>"off" Then Bank(b,b Is node("pre"))
                End If
                For Each q As JObject In b("questions")
                    Asset(q,"image",assets,False)
                    For Each opt As JObject In q("options")
                        Asset(opt,"image",assets,False)
                    Next
                Next
            Next
        Next
        Require(Not publish OrElse prev=levels.Count-1,"يجب أن يكون لكل مستوى مرحلة بداية.")
        If publish Then
            If CBool(If(doc("noPlacement"),New JValue(False))) Then
                Require(levels.Any(Function(l) CStr(l("id"))=CStr(doc("startLevel"))),"حدّد مستوى البداية.")
            Else
                Require(stages.Any(Function(s) CStr(s("pre")("mode"))<>"off"),"فعّل بنكًا قبليًا واحدًا على الأقل لتحديد المستوى.")
            End If
        End If
        Return assets
    End Function
End Class
