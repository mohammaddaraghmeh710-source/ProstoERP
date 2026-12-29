Imports System.Web
Imports System.Web.SessionState
Imports System.Data
Imports System.Data.SqlClient
Imports System.IO
Imports Newtonsoft.Json
Imports Newtonsoft.Json.Linq
Imports System.Linq

Public Class LearningHandler
    Implements IHttpHandler, IReadOnlySessionState
    Private cn As SqlConnection
    Private tx As SqlTransaction
    Private actor As Integer
    Private brand As Integer
    Private pathId As Guid
    Private rev As Integer
    Private ctx As HttpContext
    Private Const Area As String = "Academy"

    Public ReadOnly Property IsReusable As Boolean Implements IHttpHandler.IsReusable
        Get
            Return False
        End Get
    End Property

    Private Function Query(sql As String, ParamArray args As Object()) As SqlCommand
        Dim cmd As New SqlCommand(sql,cn,tx)
        cmd.Parameters.AddWithValue("@b",brand)
        cmd.Parameters.AddWithValue("@actor",actor)
        cmd.Parameters.AddWithValue("@id",pathId)
        cmd.Parameters.AddWithValue("@r",rev)
        For i As Integer=0 To args.Length-1
            cmd.Parameters.AddWithValue("@p" & i,args(i))
        Next
        Return cmd
    End Function

    Private Function Rows(sql As String) As DataTable
        Dim dt As New DataTable()
        Using ad As New SqlDataAdapter(Query(sql))
            ad.Fill(dt)
        End Using
        Return dt
    End Function

    Public Sub ProcessRequest(context As HttpContext) Implements IHttpHandler.ProcessRequest
        ctx=context
        Dim req=ctx.Request, res=ctx.Response
        res.Cache.SetNoStore()
        res.TrySkipIisCustomErrors=True
        res.ContentType="application/json"
        res.Headers("X-Content-Type-Options")="nosniff"
        Try
            Dim account=SessionManager.GetInstance.Users
            If account Is Nothing OrElse CustomerPortalData.Current IsNot Nothing Then Throw New HttpException(403,"أعد تسجيل الدخول.")
            actor=CInt(account.UserID)
            ContentManagementData.RequireAdmin(actor)
            Using db As New SqlConnection(Global.System.Configuration.ConfigurationManager.ConnectionStrings("Prosto_ERP_ConnectionConnection").ConnectionString)
                cn=db
                cn.Open()
                If req.HttpMethod="GET" Then
                    If req.QueryString("bank") IsNot Nothing Then
                        pathId=Guid.Parse(req.QueryString("bank"))
                        brand=Integer.Parse(req.QueryString("brand"))
                        rev=Integer.Parse(req.QueryString("rev"))
                        Dim raw=Query("SELECT Body FROM dbo.LearningPaths WHERE ID=@id AND BrandID=@b AND Revision=@r").ExecuteScalar()
                        If raw Is Nothing Then Throw New ArgumentException("حدّث البيانات قبل التصدير.")
                        Dim course=JObject.Parse(CStr(raw))
                        Dim stage=course("stages")(Integer.Parse(req.QueryString("s")))
                        Dim m=Integer.Parse(req.QueryString("m"))
                        Dim bank=If(m>=0,stage("materials")(m)("post"),stage(If(req.QueryString("pre")="1","pre","post")))
                        ExcelTemplate(DirectCast(bank("questions"),JArray))
                    ElseIf req.QueryString("template")="1" Then
                        ExcelTemplate()
                    Else
                        Media()
                    End If
                    Return
                End If
                Dim token=TryCast(ctx.Session("AcademyStructureToken"),String)
                If req.HttpMethod<>"POST" OrElse String.IsNullOrEmpty(token) OrElse token<>req.Headers("X-Academy") Then Throw New HttpException(403,"انتهت الجلسة.")
                Dim data=JObject.Parse(req.Unvalidated.Form("data"))
                Dim op=CStr(data("op"))
                brand=CInt(If(data("brand"),New JValue(0)))
                Guid.TryParse(CStr(data("id")),pathId)
                rev=CInt(If(data("rev"),New JValue(0)))
                Dim result As Object
                Select Case op
                    Case "brands"
                        result=Rows("SELECT ID id,Title_Ar ar,Title_En en FROM dbo.Brands WHERE IsActive=1 AND ISNULL(IsDeleted,0)=0 ORDER BY Title_Ar")
                    Case "upload"
                        result=Upload()
                    Case "import"
                        result=ImportExcel()
                    Case Else
                        Using work=cn.BeginTransaction()
                            tx=work
                            If Query("SELECT ID FROM dbo.Brands WITH(UPDLOCK,HOLDLOCK) WHERE ID=@b AND IsActive=1 AND ISNULL(IsDeleted,0)=0").ExecuteScalar() Is Nothing Then Throw New ArgumentException("اختر علامة تجارية فعالة.")
                            result=Manage(op,data)
                            work.Commit()
                        End Using
                End Select
                res.Write(JsonConvert.SerializeObject(New With {.result=result}))
            End Using
        Catch ex As Exception
            res.Clear()
            res.ContentType="application/json"
            Dim code=If(TypeOf ex Is HttpException,DirectCast(ex,HttpException).GetHttpCode(),400)
            res.StatusCode=code
            If Not (TypeOf ex Is ArgumentException OrElse TypeOf ex Is HttpException) Then Diagnostics.Trace.TraceError(ex.ToString())
            res.Write(JsonConvert.SerializeObject(New With {.[error]=If(TypeOf ex Is ArgumentException OrElse code=409,ex.Message,If(code=403,"انتهت صلاحية الجلسة.","تعذّر تنفيذ الطلب. راجع البيانات والملفات وحاول مجددًا."))}))
        End Try
    End Sub

    Private Function AssessorTypes() As DataTable
        Return Rows("SELECT t.ID id,t.Title_Ar ar,CAST(CASE WHEN EXISTS(
            SELECT 1 FROM dbo.UsersMembers u
            WHERE u.Type=t.ID AND u.IsActive=1 AND ISNULL(u.IsDeleted,0)=0
              AND (t.ID=1 OR u.Brand_ID=@b)
              AND (t.ID<>6 OR u.Department_ID IS NOT NULL)
              AND (t.ID<>3 OR u.Shif_ID IS NOT NULL)
        ) THEN 1 ELSE 0 END AS bit) available
        FROM dbo.Users_Types t WHERE t.IsActive=1 AND ISNULL(t.IsDeleted,0)=0 AND t.ID<>4 ORDER BY t.ID")
    End Function

    Private Sub VerifyAssessors(doc As JObject,publish As Boolean)
        Dim types=AssessorTypes().Rows.Cast(Of DataRow)().ToDictionary(Function(r) CStr(r("id")),Function(r) CBool(r("available")))
        For Each node In {doc}.Concat(doc("stages").Cast(Of JObject)())
            If CBool(If(node("noPractical"),New JValue(False))) Then Continue For
            Dim selected=CStr(node("assessor"))
            If String.IsNullOrEmpty(selected) AndAlso Not publish Then Continue For
            If String.IsNullOrEmpty(selected) OrElse Not types.ContainsKey(selected) Then Throw New ArgumentException("اختر نوع مستخدم فعّالًا غير الموظف لمسؤول الفحص.")
            If publish AndAlso Not types(selected) Then Throw New ArgumentException("لا يوجد مقيّم فعال مطابق للعلامة في " & CStr(node("ar")))
        Next
    End Sub

    Private Shared Function QuestionIndex(bank As JToken) As JArray
        Dim items As New JArray()
        For Each q As JObject In bank("questions")
            items.Add(New JObject From {{"ar",q("ar")},{"en",q("en")},{"kind",q("kind")},
                {"category",q("category")},{"inactive",q("inactive")},{"difficulty",q("difficulty")},{"weight",q("weight")},{"answers",q("options").Count()}})
        Next
        Return items
    End Function

    Private Function Manage(op As String,data As JObject) As Object
        Dim lr=Rows("SELECT Revision,Body FROM dbo.LearningLevels WHERE BrandID=@b")
        Dim levels=If(lr.Rows.Count=0,New JArray(),JArray.Parse(CStr(lr.Rows(0)("Body"))))
        LearningRules.ExpandLevelRanges(levels)
        Dim version=If(lr.Rows.Count=0,0,CInt(lr.Rows(0)("Revision")))
        Const conflict As String="حفظ مستخدم آخر تغييرات. أعد فتح الصفحة قبل المتابعة."
        If op="defaults" Then
            Dim cfg=TryCast(data("settings"),JObject)
            LearningRules.CheckDefaults(cfg)
            Dim found=Query("SELECT Revision FROM dbo.LearningDefaults WHERE BrandID=@b").ExecuteScalar()
            If If(found Is Nothing,0,CInt(found))<>rev Then Throw New HttpException(409,conflict)
            Query(If(rev=0,"INSERT dbo.LearningDefaults(BrandID,Revision,Body,Actor) VALUES(@b,1,@p0,@actor)","UPDATE dbo.LearningDefaults SET Revision=Revision+1,Body=@p0,Actor=@actor,Updated=SYSUTCDATETIME() WHERE BrandID=@b"),cfg.ToString(Formatting.None)).ExecuteNonQuery()
            Return rev+1
        End If
        If op="release" Then
            Dim raw=Query("SELECT r.Body FROM dbo.LearningReleases r JOIN dbo.LearningPaths p ON p.ID=r.PathID WHERE p.BrandID=@b AND p.ID=@id AND r.Revision=@r").ExecuteScalar()
            If raw Is Nothing Then Throw New ArgumentException("الإصدار غير موجود.")
            Return JObject.Parse(CStr(raw))
        End If
        If op="versions" Then
            Return Rows("SELECT r.Revision rev,r.Created created,r.Actor actor,JSON_VALUE(r.Body,'$.ar') title
                FROM dbo.LearningReleases r JOIN dbo.LearningPaths p ON p.ID=r.PathID
                WHERE p.BrandID=@b AND p.ID=@id ORDER BY r.Created DESC,r.Revision DESC")
        End If
        If op="list" Then
            Dim listing = Rows("SELECT ID id,TitleAr ar,TitleEn en,Position pos,Revision rev,Published pub,Paused paused FROM dbo.LearningPaths WHERE BrandID=@b ORDER BY Position,Updated DESC")
            If Not {"levels","settings"}.Contains(CStr(data("catalog"))) Then
                Dim lookup = listing.AsEnumerable().ToDictionary(Function(r) CStr(r("id").ToString()))
                listing.Columns.Add("outline", GetType(String))
                listing.Columns.Add("days",GetType(Integer))
                For Each record As DataRow In Rows("SELECT ID,Body FROM dbo.LearningPaths WHERE BrandID=@b").Rows
                    Dim outline As New JArray()
                    Dim course=JObject.Parse(CStr(record("Body")))
                    lookup(record("ID").ToString())("days")=CInt(course("days"))
                    For Each unit As JObject In course("stages")
                        Dim lessons As New JArray()
                        For Each lesson As JObject In unit("materials")
                            lessons.Add(New JObject From {{"id",lesson("id")},{"ar",lesson("ar")},{"en",lesson("en")},{"questions",lesson("post")("questions").Count()},{"files",lesson("files").Count()},{"video",TypeOf lesson("video") Is JObject}})
                        Next
                        outline.Add(New JObject From {{"id",unit("id")},{"ar",unit("ar")},{"en",unit("en")},{"level",unit("level")},{"days",unit("days")},{"pre",unit("pre")("questions").Count()},{"post",unit("post")("questions").Count()},{"materials",lessons}})
                    Next
                    If CStr(data("catalog"))="questions" Then
                        For i As Integer=0 To outline.Count-1
                            Dim node=course("stages")(i)
                            outline(i)("before")=QuestionIndex(node("pre"))
                            outline(i)("after")=QuestionIndex(node("post"))
                            For j As Integer=0 To node("materials").Count()-1
                                outline(i)("materials")(j)("quick")=QuestionIndex(node("materials")(j)("post"))
                            Next
                        Next
                    End If
                    lookup(record("ID").ToString())("outline")=outline.ToString(Formatting.None)
                Next
            End If
            Dim cfg=Rows("SELECT Body,Revision FROM dbo.LearningDefaults WHERE BrandID=@b")
            Return New With {.levels=levels,.rev=version,.roles=AssessorTypes(),.paths=listing,
                .settings=If(cfg.Rows.Count=0,New JObject(),JObject.Parse(CStr(cfg.Rows(0)(0)))),
                .settingsRev=If(cfg.Rows.Count=0,0,CInt(cfg.Rows(0)(1)))}
        End If
        If op="levels" Then
            If version<>rev Then Throw New HttpException(409,conflict)
            Dim items=DirectCast(data("levels"),JArray)
            LearningRules.CheckLevels(items)
            For Each row As DataRow In Rows("SELECT Body FROM dbo.LearningPaths WHERE BrandID=@b").Rows
                For Each stage As JObject In JObject.Parse(CStr(row(0)))("stages")
                    If Not String.IsNullOrEmpty(CStr(stage("level"))) AndAlso levels.Any(Function(l) CStr(l("id"))=CStr(stage("level"))) AndAlso Not items.Any(Function(l) CStr(l("id"))=CStr(stage("level"))) Then Throw New ArgumentException("لا يمكن حذف مستوى مرتبط بمرحلة.")
                Next
            Next
            Query(If(version=0,"INSERT dbo.LearningLevels(BrandID,Revision,Body,Actor) VALUES(@b,1,@p0,@actor)","UPDATE dbo.LearningLevels SET Revision=Revision+1,Body=@p0,Actor=@actor,Updated=SYSUTCDATETIME() WHERE BrandID=@b"),items.ToString(Formatting.None)).ExecuteNonQuery()
            Return version+1
        End If
        If op="order" Then
            Dim items=DirectCast(data("paths"),JArray)
            If items.Count<>CInt(Query("SELECT COUNT(*) FROM dbo.LearningPaths WHERE BrandID=@b").ExecuteScalar()) OrElse items.Select(Function(x) Guid.Parse(CStr(x("id")))).Distinct().Count()<>items.Count Then Throw New HttpException(409,conflict)
            For i As Integer=0 To items.Count-1
                If Query("UPDATE dbo.LearningPaths SET Position=@p1,Updated=SYSUTCDATETIME(),Actor=@actor,Revision=Revision+1 WHERE BrandID=@b AND ID=@p0 AND Revision=@p2",Guid.Parse(CStr(items(i)("id"))),i+1,CInt(items(i)("rev"))).ExecuteNonQuery()<>1 Then Throw New HttpException(409,conflict)
            Next
            Return True
        End If
        If pathId=Guid.Empty Then Throw New ArgumentException("معرّف المسار غير صحيح.")
        Dim current=Rows("SELECT Revision,Published,Paused,Position FROM dbo.LearningPaths WHERE ID=@id AND BrandID=@b")
        If op="get" AndAlso current.Rows.Count=1 Then
            Dim r=current.Rows(0)
            Dim doc=JObject.Parse(CStr(Query("SELECT Body FROM dbo.LearningPaths WHERE ID=@id AND BrandID=@b").ExecuteScalar()))
            For Each unit As JObject In doc("stages")
                For Each lesson As JObject In unit("materials")
                    lesson.Remove("optional")
                Next
            Next
            doc("pos")=CInt(r("Position"))
            Return New With {.body=doc,.rev=r("Revision"),.pub=r("Published"),.paused=r("Paused")}
        End If
        If rev<>If(current.Rows.Count=0,0,CInt(current.Rows(0)("Revision"))) Then Throw New HttpException(409,conflict)
        If op="delete" Then
            If current.Rows.Count=0 Then Throw New HttpException(409,conflict)
            If Not IsDBNull(current.Rows(0)("Published")) Then Throw New ArgumentException("للمسار نسخة منشورة. يمكنك إيقاف النشر مع الاحتفاظ بالسجل.")
            Dim draft=JObject.Parse(CStr(Query("SELECT Body FROM dbo.LearningPaths WHERE ID=@id AND BrandID=@b").ExecuteScalar()))
            If draft("stages").Any() Then Throw New ArgumentException("لا يمكن حذف مسار مرتبط بمراحل. راجع مراحل المسار التعليمي أولًا.")
            If Query("DELETE FROM dbo.LearningPaths WHERE ID=@id AND BrandID=@b AND Revision=@r AND Published IS NULL AND NOT EXISTS(SELECT 1 FROM dbo.LearningReleases WHERE PathID=@id)").ExecuteNonQuery()<>1 Then Throw New HttpException(409,conflict)
            Return True
        End If
        If op="pause" Then
            If Query("UPDATE dbo.LearningPaths SET Paused=1,Actor=@actor,Updated=SYSUTCDATETIME() WHERE ID=@id AND BrandID=@b AND Published IS NOT NULL").ExecuteNonQuery()<>1 Then Throw New ArgumentException("المسار غير منشور.")
            Return True
        End If
        If op<>"save" AndAlso op<>"publish" Then Throw New ArgumentException("عملية غير متاحة.")
        Dim docBody=DirectCast(data("body"),JObject)
        Dim publish=op="publish"
        If publish AndAlso CInt(data("levelRev"))<>version Then Throw New HttpException(409,conflict)
        Dim mediaIds=LearningRules.CheckPath(docBody,levels,publish)
        VerifyAssessors(docBody,publish)
        If mediaIds.Count>0 Then
            Dim ids=String.Join("",mediaIds.Select(Function(a) a.Key).Distinct().Select(Function(g) "<i>" & g.ToString() & "</i>"))
            Dim files As New Dictionary(Of Guid,String)
            Using cmd=Query("DECLARE @x xml=@p0; SELECT a.ID,a.RelativePath FROM @x.nodes('/i') AS n(i) JOIN dbo.LearningAssets a ON a.ID=n.i.value('.','uniqueidentifier')",ids), reader=cmd.ExecuteReader()
                While reader.Read()
                    files(reader.GetGuid(0))=reader.GetString(1)
                End While
            End Using
            For Each asset In mediaIds
                Dim file As String=Nothing
                If Not files.TryGetValue(asset.Key,file) OrElse (asset.Value="video" AndAlso Not file.EndsWith(".mp4")) OrElse (asset.Value="image" AndAlso Not (file.EndsWith(".png") OrElse file.EndsWith(".jpg"))) OrElse (publish AndAlso Not IO.File.Exists(FileManagerStorage.PhysicalPath(Area,file))) Then Throw New ArgumentException("راجع الملفات المرفوعة.")
            Next
        End If
        Dim body=docBody.ToString(Formatting.None)
        Dim sql=If(rev=0,"INSERT dbo.LearningPaths(ID,BrandID,Revision,TitleAr,TitleEn,Position,Body,Actor) VALUES(@id,@b,1,@p0,@p1,@p2,@p3,@actor)","UPDATE dbo.LearningPaths SET Revision=Revision+1,TitleAr=@p0,TitleEn=@p1,Position=@p2,Body=@p3,Actor=@actor,Updated=SYSUTCDATETIME() WHERE ID=@id AND BrandID=@b")
        Query(sql,CStr(docBody("ar")),CStr(docBody("en")),If(String.IsNullOrEmpty(CStr(docBody("pos"))),0,CInt(docBody("pos"))),body).ExecuteNonQuery()
        If publish Then
            Query("INSERT dbo.LearningReleases(PathID,Revision,Body,Levels,Actor) VALUES(@id,@r+1,@p0,@p1,@actor); UPDATE dbo.LearningPaths SET Published=@r+1,Paused=0 WHERE ID=@id",body,levels.ToString(Formatting.None)).ExecuteNonQuery()
        End If
        Return rev+1
    End Function

    Private Function Upload() As Object
        Dim f=ctx.Request.Files(0)
        Dim name=Path.GetFileName(f.FileName)
        Dim ext=Path.GetExtension(name).ToLowerInvariant()
        If ext=".jpeg" Then ext=".jpg"
        If f.ContentLength<12 OrElse name.Length>255 OrElse f.ContentLength>If(ext=".mp4",512,20)*1024*1024 Then Throw New ArgumentException("الحد الأقصى للفيديو 512 ميغابايت وللملف 20 ميغابايت.")
        Dim bytes(11) As Byte
        f.InputStream.Read(bytes,0,12)
        f.InputStream.Position=0
        Dim sig=BitConverter.ToString(bytes)
        Dim mime As String=""
        Select Case ext
            Case ".mp4"
                If Text.Encoding.ASCII.GetString(bytes,4,4)="ftyp" Then mime="video/mp4"
            Case ".png"
                If sig.StartsWith("89-50-4E-47-0D-0A-1A-0A") Then mime="image/png"
            Case ".jpg"
                If sig.StartsWith("FF-D8-FF") Then mime="image/jpeg"
            Case ".pdf"
                If sig.StartsWith("25-50-44-46-2D") Then mime="application/pdf"
            Case ".docx",".xlsx",".pptx"
                CheckPackage(f,ext)
                mime="application/octet-stream"
        End Select
        If mime="" Then Throw New ArgumentException("نوع الملف أو محتواه غير مدعوم.")
        Dim id=Guid.NewGuid()
        Dim relative=FileManagerStorage.CreatePath(Area,ext)
        Dim staged As New List(Of String)
        Try
            FileManagerStorage.Save(Area,relative,f.InputStream,staged)
            Query("INSERT dbo.LearningAssets(ID,RelativePath,OriginalName,Mime,Actor) VALUES(@p0,@p1,@p2,@p3,@actor)",id,relative,name,mime).ExecuteNonQuery()
        Catch
            FileManagerStorage.RemoveUncommitted(staged)
            Throw
        End Try
        Return New With {.id=id,.name=name}
    End Function

    Private Sub Media()
        pathId=Guid.Parse(ctx.Request.QueryString("asset"))
        Dim t=Rows("SELECT RelativePath,OriginalName,Mime FROM dbo.LearningAssets WHERE ID=@id")
        If t.Rows.Count<>1 Then Throw New HttpException(404,"")
        SendMedia(ctx,t.Rows(0))
    End Sub

    Friend Shared Sub SendMedia(ctx As HttpContext,row As DataRow)
        Dim physical=FileManagerStorage.PhysicalPath(Area,CStr(row(0)))
        Dim size=New FileInfo(physical).Length
        Dim res=ctx.Response
        res.ContentType=CStr(row(2))
        res.BufferOutput=False
        If ctx.Request.QueryString("download")="1" OrElse res.ContentType="application/octet-stream" OrElse res.ContentType="application/pdf" Then res.AddHeader("Content-Disposition","attachment; filename*=UTF-8''" & Uri.EscapeDataString(CStr(row(1))))
        res.AddHeader("Accept-Ranges","bytes")
        Dim first As Long=0,last As Long=size-1
        Dim m=Text.RegularExpressions.Regex.Match(If(ctx.Request.Headers("Range"),""),"^bytes=(\d+)-(\d*)$")
        If m.Success Then
            first=Long.Parse(m.Groups(1).Value)
            If m.Groups(2).Length>0 Then last=Math.Min(last,Long.Parse(m.Groups(2).Value))
            If first>last Then
                res.StatusCode=416
                Return
            End If
            res.StatusCode=206
            res.AddHeader("Content-Range","bytes " & first & "-" & last & "/" & size)
        End If
        res.AddHeader("Content-Length",(last-first+1).ToString())
        res.TransmitFile(physical,first,last-first+1)
    End Sub

    Private Sub CheckPackage(f As HttpPostedFile,ext As String)
        Using zip As New Compression.ZipArchive(f.InputStream,Compression.ZipArchiveMode.Read,True)
            Dim main=If(ext=".xlsx","xl/workbook.xml",If(ext=".docx","word/document.xml","ppt/presentation.xml"))
            If zip.GetEntry(main) Is Nothing OrElse zip.Entries.Count>3000 OrElse zip.Entries.Sum(Function(x) x.Length)>80000000 OrElse zip.Entries.Any(Function(x) x.FullName.ToLowerInvariant().EndsWith("vbaproject.bin")) Then Throw New ArgumentException("ملف Office غير صالح أو كبير جدًا.")
        End Using
        f.InputStream.Position=0
    End Sub

    Private Shared ReadOnly columns As String()={"السؤال بالعربية","Question","النوع single / boolean","الصعوبة easy / medium / hard","الوزن","خيار 1","Option 1","خيار 2","Option 2","خيار 3","Option 3","خيار 4","Option 4","رقم الإجابة الصحيحة"}
    Private Sub ExcelTemplate(Optional questions As JArray=Nothing)
        Using wb As New ClosedXML.Excel.XLWorkbook(), stream As New MemoryStream()
            Dim sheet=wb.Worksheets.Add("Questions")
            For i As Integer=0 To columns.Length-1
                sheet.Cell(1,i+1).Value=columns(i)
                sheet.Column(i+1).Width=30
            Next
            If questions IsNot Nothing Then
                Dim row=2
                For Each question As JObject In questions
                    Dim col=1
                    For Each field In {"ar","en","kind","difficulty","weight"}
                        sheet.Cell(row,col).Value=CStr(question(field))
                        col+=1
                    Next
                    Dim options=DirectCast(question("options"),JArray)
                    For j As Integer=0 To options.Count-1
                        Dim first=If(j<4,6+2*j,15+2*(j-4))
                        If j>=4 Then
                            sheet.Cell(1,first).Value="خيار " & (j+1)
                            sheet.Cell(1,first+1).Value="Option " & (j+1)
                        End If
                        sheet.Cell(row,first).Value=CStr(options(j)("ar"))
                        sheet.Cell(row,first+1).Value=CStr(options(j)("en"))
                        If CBool(options(j)("correct")) Then sheet.Cell(row,14).Value=j+1
                    Next
                    row+=1
                Next
            End If
            sheet.Row(1).Style.Font.Bold=True
            wb.SaveAs(stream)
            ctx.Response.ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
            ctx.Response.AddHeader("Content-Disposition","attachment; filename=Questions.xlsx")
            ctx.Response.BinaryWrite(stream.ToArray())
        End Using
    End Sub

    Private Function ImportExcel() As Object
        Dim f=ctx.Request.Files(0)
        If f.ContentLength>5242880 Then Throw New ArgumentException("حجم ملف الأسئلة يتجاوز 5 ميغابايت.")
        CheckPackage(f,".xlsx")
        Dim output As New List(Of String())
        Using wb As New ClosedXML.Excel.XLWorkbook(f.InputStream)
            Dim sheet=wb.Worksheet(1)
            Dim last=sheet.LastRowUsed().RowNumber()
            If last>501 OrElse last<2 Then Throw New ArgumentException("أدخل من 1 إلى 500 سؤال في القالب.")
            For i As Integer=1 To last
                Dim values(columns.Length-1) As String
                For j As Integer=1 To columns.Length
                    Dim cell=sheet.Cell(i,j)
                    If cell.HasFormula Then Throw New ArgumentException("استخدم قيماً ثابتة في الصف " & i)
                    values(j-1)=cell.GetString().Trim()
                    If i=1 AndAlso j=3 AndAlso values(2)="النوع single / multi / boolean" Then values(2)=columns(2)
                    If i=1 AndAlso j=14 AndAlso values(13)="أرقام الإجابات الصحيحة مثل 1,3" Then values(13)=columns(13)
                    If i=1 AndAlso values(j-1)<>columns(j-1) Then Throw New ArgumentException("استخدم القالب المعتمد دون تغيير العناوين.")
                Next
                If i>1 Then output.Add(values)
            Next
        End Using
        Return output
    End Function
End Class
