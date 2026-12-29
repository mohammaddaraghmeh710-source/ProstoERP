Imports System.Data
Imports System.Data.SqlClient
Imports System.Web
Imports System.Web.Script.Serialization

Public Class AcademyStructure
    Inherits PageBase

    Protected ReadOnly Property Token As String
        Get
            Return CStr(Session("AcademyStructureToken"))
        End Get
    End Property

    Protected Overrides Sub OnInit(e As EventArgs)
        MyBase.OnInit(e)
        Dim account = SessionManager.GetInstance.Users
        If account Is Nothing Then
            Response.Redirect("~/Login.aspx")
            Return
        End If
        Response.Cache.SetNoStore()
        Try
            ContentManagementData.RequireAdmin(account.UserID)
        Catch ex As HttpException When ex.GetHttpCode() = 403
            DenyAccess(Me, "هذه الصفحة مخصّصة لمدير النظام.")
            Return
        End Try
        If Token Is Nothing Then Session("AcademyStructureToken") = Guid.NewGuid().ToString("N")
    End Sub

    Friend Shared Sub DenyAccess(page As System.Web.UI.Page, reason As String)
        ' Stop before the administrative master page, token and controls are rendered.
        Dim response = page.Response
        response.Cache.SetNoStore()
        response.Clear()
        response.StatusCode = 403
        response.TrySkipIisCustomErrors = True
        response.ContentType = "text/html"
        response.Write("<!doctype html><html dir='rtl' lang='ar'><meta charset='utf-8'><meta name='viewport' content='width=device-width,initial-scale=1'>" &
                           "<title>الوصول غير متاح</title><main style='margin:12vh auto;padding:1rem;max-width:30rem;font:1rem/1.8 system-ui;text-align:center'>" &
                           "<h1>الوصول غير متاح</h1><p>" & HttpUtility.HtmlEncode(reason) & "</p>" &
                           "<a href='" & page.ResolveUrl("~/Modules/Employees/Dashboard.aspx") & "'>العودة إلى بوابة الموظف</a></main></html>")
        response.End()
    End Sub
End Class

Public Class AcademyStructureData
    Inherits PageBase

    Private Function Number(key As String) As Integer
        Dim n As Integer
        If Not Integer.TryParse(Request.Form(key), n) OrElse n < 0 Then Throw New ArgumentException("راجع الترتيب والاختيارات.")
        Return n
    End Function

    Private Function Field(key As String, limit As Integer, arabic As Boolean) As String
        Dim value = If(Request.Form(key), "").Trim()
        Dim pattern = If(arabic, "[ء-ي]", "[a-zA-Z]")
        If value.Length > limit OrElse Not System.Text.RegularExpressions.Regex.IsMatch(value, pattern) Then
            Throw New ArgumentException(If(arabic, "أدخل الاسم والوصف بالعربية.", "أدخل الاسم والوصف بالإنجليزية."))
        End If
        Return value
    End Function

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        Response.ContentType = "application/json"
        Response.Cache.SetNoStore()
        Response.TrySkipIisCustomErrors = True
        Dim serializer As New JavaScriptSerializer With {.MaxJsonLength = 16000000}
        Try
            Dim account = SessionManager.GetInstance.Users
            Dim token = TryCast(Session("AcademyStructureToken"), String)
            If account Is Nothing OrElse Request.HttpMethod <> "POST" OrElse String.IsNullOrEmpty(token) OrElse token <> Request.Headers("X-Academy") Then Throw New HttpException(403,"انتهت الجلسة. أعد فتح الصفحة.")
            ContentManagementData.RequireAdmin(account.UserID)
            Dim brand = Number("brand"), op = Request.Form("operation")
            Using cn As New SqlConnection(Global.System.Configuration.ConfigurationManager.ConnectionStrings("Prosto_ERP_ConnectionConnection").ConnectionString)
                cn.Open()
                If op="orderGrades" Then
                    Dim grades As New System.Xml.Linq.XElement("grades")
                    Dim position As Integer = 0
                    For Each pair In If(Request.Form("grades"),"").Split(","c)
                        Dim parts=pair.Split(":"c)
                        Dim id,revision As Integer
                        If parts.Length<>2 OrElse Not Integer.TryParse(parts(0),id) OrElse Not Integer.TryParse(parts(1),revision) OrElse id<=0 OrElse revision<=0 Then Throw New ArgumentException("راجع قائمة الدرجات.")
                        position+=1
                        grades.Add(New System.Xml.Linq.XElement("g",New System.Xml.Linq.XAttribute("id",id),New System.Xml.Linq.XAttribute("rev",revision),New System.Xml.Linq.XAttribute("pos",position)))
                    Next
                    Using tx=cn.BeginTransaction()
                        Using cmd As New SqlCommand("
                        DECLARE @items TABLE(id int,rev int,pos int);
                        INSERT @items SELECT x.value('@id','int'),x.value('@rev','int'),x.value('@pos','int') FROM @grades.nodes('/grades/g') t(x);
                        IF NOT EXISTS(SELECT 1 FROM dbo.Brands WITH(UPDLOCK,HOLDLOCK) WHERE ID=@brand AND IsActive=1 AND IsDeleted=0)
                          OR NOT EXISTS(SELECT 1 FROM dbo.AcademyStructure WITH(HOLDLOCK) WHERE ID=@job AND Kind='job' AND BrandID=@brand AND Archived=0)
                          OR EXISTS(SELECT id FROM @items GROUP BY id HAVING COUNT(*)>1)
                          OR EXISTS(SELECT 1 FROM (SELECT ID,Revision FROM dbo.AcademyStructure WITH(UPDLOCK,HOLDLOCK)
                            WHERE BrandID=@brand AND Kind='grade' AND ParentID=@job AND Archived=0) g
                            FULL JOIN @items i ON i.id=g.ID AND i.rev=g.Revision WHERE i.id IS NULL OR g.ID IS NULL)
                          THROW 52004,N'تغيّرت الدرجات. حدّث الصفحة وأعد ترتيبها.',1;
                        DECLARE @changed TABLE(id int);
                        UPDATE g SET SortOrder=i.pos,Revision=Revision+1,ModifiedBy=@actor,ModifiedUtc=SYSUTCDATETIME()
                        OUTPUT inserted.ID INTO @changed
                        FROM dbo.AcademyStructure g JOIN @items i ON i.id=g.ID
                        WHERE g.BrandID=@brand AND g.Kind='grade' AND g.ParentID=@job AND g.Archived=0 AND g.SortOrder<>i.pos;
                        INSERT dbo.AcademyStructureHistory(RecordID,Revision,Operation,Actor,RecordedUtc,NameAr,NameEn,DescriptionAr,DescriptionEn,ParentID,BranchID,SortOrder,Active)
                        SELECT ID,Revision,'save',ModifiedBy,ModifiedUtc,NameAr,NameEn,DescriptionAr,DescriptionEn,ParentID,BranchID,SortOrder,Active
                        FROM dbo.AcademyStructure WHERE ID IN(SELECT id FROM @changed);",cn,tx)
                            cmd.Parameters.AddWithValue("@brand",brand)
                            cmd.Parameters.AddWithValue("@job",Number("job"))
                            cmd.Parameters.AddWithValue("@actor",CInt(account.UserID))
                            cmd.Parameters.Add("@grades",SqlDbType.Xml).Value=grades.ToString()
                            cmd.ExecuteNonQuery()
                            tx.Commit()
                        End Using
                    End Using
                    Response.Write("{""ok"":true}")
                ElseIf op="branchTypes" Then
                    Dim rows As New DataSet
                    Using adapter As New SqlDataAdapter("SELECT t.ID,'branchTypes' Kind,t.NameAr,t.NameEn,t.SortOrder,t.Active,t.Revision,t.Category,t.AllBrands,(SELECT COUNT(*) FROM dbo.BranchTypeLinks l WHERE l.TypeID=t.ID) Linked FROM dbo.BranchTypes t WHERE t.Archived=0 ORDER BY t.SortOrder,t.NameAr;
                        SELECT b.ID,b.Title_Ar NameAr,b.IsActive Active FROM dbo.Brands b WHERE ISNULL(b.IsDeleted,0)=0 AND (b.IsActive=1 OR EXISTS(SELECT 1 FROM dbo.BranchTypeBrands s WHERE s.BrandID=b.ID)) ORDER BY b.Title_Ar;
                        SELECT s.TypeID,s.BrandID FROM dbo.BranchTypeBrands s JOIN dbo.BranchTypes t ON t.ID=s.TypeID WHERE t.Archived=0;",cn)
                        adapter.Fill(rows)
                    End Using
                    Response.Write(serializer.Serialize(New With {.rows=ContentManagementData.Records(rows.Tables(0)),.brands=ContentManagementData.Records(rows.Tables(1)),.scope=ContentManagementData.Records(rows.Tables(2))}))
                ElseIf op="list" Then
                    Dim data As New DataSet
                    Const query As String = "SELECT ID,Title_Ar NameAr,Title_En NameEn FROM dbo.Brands WHERE IsActive=1 AND ISNULL(IsDeleted,0)=0 ORDER BY Title_Ar;
                        IF @brand=0 SELECT TOP 1 @brand=ID FROM dbo.Brands WHERE IsActive=1 AND ISNULL(IsDeleted,0)=0 ORDER BY Title_Ar;
                        IF NOT EXISTS(SELECT 1 FROM dbo.Brands WHERE ID=@brand AND IsActive=1 AND ISNULL(IsDeleted,0)=0) SET @brand=0;
                        SELECT ID,Kind,NameAr,NameEn,DescriptionAr,DescriptionEn,SortOrder,ParentID,BranchID,Active,Revision FROM dbo.AcademyStructure WHERE BrandID=@brand AND Archived=0 ORDER BY SortOrder,NameAr,ID;
                        SELECT b.ID,b.Title_Ar NameAr,b.Title_En NameEn,t.Category,t.NameAr TypeName FROM dbo.Branches b LEFT JOIN dbo.BranchTypeLinks l ON l.BranchID=b.ID LEFT JOIN dbo.BranchTypes t ON t.ID=l.TypeID WHERE b.BrandID=@brand AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0 ORDER BY b.Title_Ar;
                        SELECT d.ID,d.BranchID,d.Title_Ar NameAr,d.Title_En NameEn FROM dbo.Departments d JOIN dbo.Branches b ON b.ID=d.BranchID WHERE b.BrandID=@brand AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0 AND d.IsActive=1 AND ISNULL(d.IsDeleted,0)=0 ORDER BY d.Title_Ar;
                        SELECT @brand;"
                    Using adapter As New SqlDataAdapter(query,cn)
                        adapter.SelectCommand.Parameters.Add("@brand",SqlDbType.Int).Value = brand
                        adapter.Fill(data)
                    End Using
                    Response.Write(serializer.Serialize(New With {
                        .brands=ContentManagementData.Records(data.Tables(0)), .rows=ContentManagementData.Records(data.Tables(1)),
                        .branches=ContentManagementData.Records(data.Tables(2)), .departments=ContentManagementData.Records(data.Tables(3)),
                        .brand=CInt(data.Tables(4).Rows(0)(0))}))
                ElseIf op="candidates" Then
                    Dim rows As New DataTable
                    Using adapter As New SqlDataAdapter("SELECT u.ID,u.FullName_Ar NameAr,u.Fullname_En NameEn,u.Employee_Number Num
                        FROM dbo.UsersMembers u JOIN dbo.Departments d ON d.ID=u.Department_ID AND d.BranchID=u.Branch_ID
                        JOIN dbo.Branches b ON b.ID=d.BranchID AND b.BrandID=u.Brand_ID
                        LEFT JOIN dbo.JobTitles j ON j.ID=u.JobTitle_ID AND j.DepartmentID=d.ID AND j.IsActive=1 AND j.IsDeleted=0
                        WHERE u.Type NOT IN(1,7) AND u.Brand_ID=@brand AND u.Branch_ID=@branch AND u.Department_ID=@dept
                        AND u.IsActive=1 AND u.IsDeleted=0 AND b.IsActive=1 AND b.IsDeleted=0 AND d.IsActive=1 AND d.IsDeleted=0
                        AND (j.ID IS NOT NULL OR (u.Type<>4 AND ISNULL(u.JobTitle_ID,0)=0)) AND (u.Type<>4 OR ISNULL(u.Shif_ID,0)>0) AND NOT EXISTS(SELECT 1 FROM dbo.EmployeeCareer c WHERE c.EmployeeID=u.ID AND c.IsCurrent=1)
                        ORDER BY u.FullName_Ar",cn)
                        adapter.SelectCommand.Parameters.AddWithValue("@brand",brand)
                        adapter.SelectCommand.Parameters.AddWithValue("@branch",Number("branch"))
                        adapter.SelectCommand.Parameters.AddWithValue("@dept",Number("dept"))
                        adapter.Fill(rows)
                    End Using
                    Response.Write(serializer.Serialize(New With {.people=ContentManagementData.Records(rows)}))
                ElseIf op="assign" Then
                    Dim ids As New SortedSet(Of Integer)
                    For Each entry In If(Request.Form("employees"),"").Split(","c)
                        Dim id As Integer
                        If Not Integer.TryParse(entry,id) OrElse id<=0 Then Throw New ArgumentException("اختر الموظفين.")
                        ids.Add(id)
                    Next
                    Dim branchId=Number("branch"),deptId=Number("dept")
                    If branchId=0 OrElse deptId=0 OrElse ids.Count=0 Then Throw New ArgumentException("حدّد الفرع والقسم والموظفين.")
                    Using tx=cn.BeginTransaction()
                        For Each staffId As Integer In ids
                            StaffCareer.Assign(cn,tx,staffId,brand,Number("family"),Number("job"),Number("grade"),Request.Form("started"),0,branchId,deptId)
                        Next
                        tx.Commit()
                    End Using
                    Response.Write(serializer.Serialize(New With {.count=ids.Count}))
                Else
                    Dim kind=Request.Form("kind")
                    If (op<>"save" AndAlso op<>"archive") OrElse String.IsNullOrEmpty(kind) OrElse kind.Length>16 Then Throw New ArgumentException("إجراء غير متاح.")
                    If kind="branchTypes" Then
                        Using cmd As New SqlCommand("dbo.SaveBranchType",cn)
                            cmd.CommandType=CommandType.StoredProcedure
                            cmd.Parameters.AddWithValue("@Actor",CInt(account.UserID))
                            cmd.Parameters.AddWithValue("@Operation",op)
                            If op="save" Then
                                Dim access=Request.Form("access")
                                If access<>"all" AndAlso access<>"selected" Then Throw New ArgumentException("اختر نطاق العلامات التجارية.")
                                Dim brands As New System.Xml.Linq.XElement("brands")
                                If access="selected" Then
                                    For Each item In If(Request.Form("brandIds"),"").Split(New Char() {","c},StringSplitOptions.RemoveEmptyEntries)
                                        Dim value As Integer
                                        If Not Integer.TryParse(item,value) OrElse value<=0 Then Throw New ArgumentException("علامة تجارية غير صالحة.")
                                        brands.Add(New System.Xml.Linq.XElement("b",New System.Xml.Linq.XAttribute("id",value)))
                                    Next
                                End If
                                cmd.Parameters.AddWithValue("@AllBrands",access="all")
                                cmd.Parameters.Add("@Brands",SqlDbType.Xml).Value=brands.ToString()
                            End If
                            For Each key In {"ID","Revision","Category","Sort"}
                                cmd.Parameters.AddWithValue("@" & key,Number(key))
                            Next
                            cmd.Parameters.AddWithValue("@Ar",If(op="save",Field("Ar",150,True),""))
                            cmd.Parameters.AddWithValue("@En",If(op="save",Field("En",150,False),""))
                            cmd.Parameters.AddWithValue("@Active",Request.Form("active")="1")
                            Response.Write(serializer.Serialize(New With {.id=CInt(cmd.ExecuteScalar())}))
                        End Using
                        Return
                    End If
                    If Not {"family","job","grade","region"}.Contains(kind) Then Throw New ArgumentException("إجراء غير متاح.")
                    Dim details=op="save"
                    Using cmd As New SqlCommand("dbo.AcademyStructureSave",cn)
                        cmd.CommandType=CommandType.StoredProcedure
                        cmd.Parameters.AddWithValue("@Actor",CInt(account.UserID))
                        cmd.Parameters.AddWithValue("@Brand",brand)
                        cmd.Parameters.AddWithValue("@Kind",kind)
                        cmd.Parameters.AddWithValue("@Operation",op)
                        For Each key In {"ID","Revision","Parent","Branch","Sort"}
                            cmd.Parameters.AddWithValue("@" & key, Number(key))
                        Next
                        cmd.Parameters.AddWithValue("@Active",Request.Form("active")="1")
                        For Each key In {"Ar","En","DescAr","DescEn"}
                            cmd.Parameters.AddWithValue("@" & key, If(details,Field(key,If(key.Length=2,150,2000),key.EndsWith("Ar")),""))
                        Next
                        Dim saved=CInt(cmd.ExecuteScalar())
                        Response.Write(serializer.Serialize(New With {.id=saved}))
                    End Using
                End If
            End Using
        Catch ex As Exception
            Dim sql=TryCast(ex,SqlException)
            Dim denied=TypeOf ex Is HttpException
            Dim invalid=TypeOf ex Is ArgumentException OrElse (sql IsNot Nothing AndAlso sql.Number>=52001 AndAlso (sql.Number<=52012 OrElse (sql.Number>=52201 AndAlso sql.Number<=52210) OrElse (sql.Number>=52400 AndAlso sql.Number<=52409)))
            Response.StatusCode=If(denied,403,If(invalid,400,500))
            Dim message=If(denied,"لا يمكن الوصول. أعد تسجيل الدخول.",If(invalid,ex.Message,"تعذر إكمال العملية. حدّث الصفحة وأعد المحاولة."))
            Response.Write(serializer.Serialize(New With {.[error]=message}))
        End Try
    End Sub
End Class
