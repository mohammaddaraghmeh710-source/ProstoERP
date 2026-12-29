Imports System.Data
Imports System.Data.SqlClient
Imports System.IO
Imports System.Web
Imports System.Xml.Linq

Public NotInheritable Class SupportDeskData
    Public Const EmployeePage As String = "/Modules/SupportDesk/Index.aspx"
    Public Const CustomerPage As String = "/CustomerPortal/Support.aspx"

    Friend Class Viewer
        Public ID As Integer
        Public Customer As Boolean
        Public Admin As Boolean
    End Class

    Friend Shared Function Current() As Viewer
        If CustomerPortalData.Current IsNot Nothing Then
            CustomerPortalData.RequireSession()
            Return New Viewer With {.ID = CustomerPortalData.Current.AccountID, .Customer = True}
        End If
        Dim user = SessionManager.GetInstance.Users
        If user Is Nothing OrElse user.UserType = 7 Then Throw New HttpException(401, "سجّل الدخول مجددًا.")
        Dim users = Read("SELECT Type FROM dbo.UsersMembers WHERE ID=@ID AND IsActive=1 AND ISNULL(IsDeleted,0)=0 AND Type<>7", P("@ID", user.UserID))
        If users.Rows.Count <> 1 Then Throw New HttpException(401, "سجّل الدخول مجددًا.")
        Return New Viewer With {.ID = user.UserID, .Admin = CInt(users.Rows(0)("Type")) = 1}
    End Function

    Private Shared Function Connection() As SqlConnection
        Return New SqlConnection(Global.System.Configuration.ConfigurationManager.ConnectionStrings("Prosto_ERP_ConnectionConnection").ConnectionString)
    End Function

    Friend Shared Function P(name As String, value As Object) As SqlParameter
        Return New SqlParameter(name, If(value, DBNull.Value))
    End Function

    Private Shared Function Command(cn As SqlConnection, tx As SqlTransaction, sql As String, parameters As SqlParameter()) As SqlCommand
        Dim cmd As New SqlCommand(sql, cn, tx)
        cmd.Parameters.AddRange(parameters)
        Return cmd
    End Function

    Friend Shared Function Read(sql As String, ParamArray parameters As SqlParameter()) As DataTable
        Using cn = Connection(), cmd = Command(cn, Nothing, sql, parameters), data As New SqlDataAdapter(cmd)
            Dim rows As New DataTable
            data.Fill(rows)
            Return rows
        End Using
    End Function

    Private Shared Function Scalar(cn As SqlConnection, tx As SqlTransaction, sql As String, ParamArray parameters As SqlParameter()) As Object
        Using cmd = Command(cn, tx, sql, parameters)
            Return cmd.ExecuteScalar()
        End Using
    End Function

    Friend Shared Function Brands(actor As Viewer) As DataTable
        Return Read("SELECT b.ID,b.Title_Ar FROM dbo.Brands b WHERE b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0 " &
            "AND (@Admin=1 OR (@Customer=1 AND EXISTS(SELECT 1 FROM dbo.CRM_Account_Brands a WHERE a.Account_ID=@Actor AND a.Brand_ID=b.ID)) " &
            "OR (@Customer=0 AND EXISTS(SELECT 1 FROM dbo.UsersMembers u WHERE u.ID=@Actor AND u.Brand_ID=b.ID))) ORDER BY b.Title_Ar,b.ID",
            P("@Admin", actor.Admin), P("@Customer", actor.Customer), P("@Actor", actor.ID))
    End Function

    Friend Shared Function Branches(actor As Viewer) As DataTable
        Return Read("SELECT b.ID,b.BrandID,b.Title_Ar FROM dbo.Branches b JOIN dbo.CRM_Account_Branches a ON a.Branch_ID=b.ID AND a.Brand_ID=b.BrandID " &
                    "WHERE a.Account_ID=@Actor AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0 ORDER BY b.Title_Ar,b.ID", P("@Actor", actor.ID))
    End Function

    Friend Shared Function Catalog(topics As Boolean, activeOnly As Boolean) As DataTable
        Dim tableName = If(topics, "SupportTopics", "SupportTypes")
        Return Read("SELECT c.*,b.Title_Ar BrandName FROM dbo." & tableName & " c JOIN dbo.Brands b ON b.ID=c.BrandID " &
                    "WHERE c.IsDeleted=0 AND (@Active=0 OR c.Active=1) ORDER BY c.SortOrder,c.ID", P("@Active", activeOnly))
    End Function

    Friend Shared Sub SaveCatalog(actor As Viewer, topics As Boolean, id As Integer, brand As Integer, typeId As Integer, ar As String, en As String, position As Integer, active As Boolean)
        RequireAdmin(actor)
        If brand < 1 OrElse (topics AndAlso typeId < 1) OrElse ar.Length = 0 OrElse ar.Length > 200 OrElse en.Length = 0 OrElse en.Length > 200 OrElse position < 0 Then
            Throw New ArgumentException("أدخل العلامة والنوع عند الحاجة والاسم باللغتين والترتيب.")
        End If
        Dim tableName = If(topics, "SupportTopics", "SupportTypes"), kind = If(topics, "P", "T")
        Dim insertColumns = If(topics, ",TypeID", ""), insertValues = If(topics, ",@Type", "")
        Dim typeFilter = If(topics, " AND TypeID=@Type", "")
        Using cn = Connection()
            cn.Open()
            Using tx = cn.BeginTransaction()
                Dim sql = "IF NOT EXISTS(SELECT 1 FROM dbo.Brands WITH(HOLDLOCK) WHERE ID=@Brand AND IsActive=1 AND ISNULL(IsDeleted,0)=0) THROW 51530,N'العلامة غير متاحة.',1; "
                If topics Then sql &= "IF NOT EXISTS(SELECT 1 FROM dbo.SupportTypes WITH(HOLDLOCK) WHERE ID=@Type AND BrandID=@Brand AND IsDeleted=0) THROW 51530,N'اختر نوعًا لهذه العلامة.',1; "
                sql &= "IF EXISTS(SELECT 1 FROM dbo." & tableName & " WITH(UPDLOCK,HOLDLOCK) WHERE BrandID=@Brand AND ID<>@ID AND IsDeleted=0" & typeFilter &
                    " AND (NameAr=@Ar OR NameEn=@En)) THROW 51530,N'الاسم العربي أو الإنجليزي مستخدم ضمن هذا التصنيف.',1; "
                sql &= "IF @ID=0 BEGIN INSERT dbo." & tableName & "(BrandID,NameAr,NameEn,SortOrder,Active" & insertColumns & ") VALUES(@Brand,@Ar,@En,@Position,@Active" & insertValues & "); SET @ID=SCOPE_IDENTITY(); END " &
                    "ELSE BEGIN UPDATE dbo." & tableName & " SET NameAr=@Ar,NameEn=@En,SortOrder=@Position,Active=@Active WHERE IsDeleted=0 AND ID=@ID AND BrandID=@Brand" & typeFilter &
                    "; IF @@ROWCOUNT<>1 THROW 51530,N'العنصر غير متاح ضمن العلامة والنوع المحددين.',1; END; " &
                    "INSERT dbo.SupportCatalogEvents(BrandID,Kind,ItemID,ActorID,Action) VALUES(@Brand,@Kind,@ID,@Actor,@Action);"
                Scalar(cn, tx, sql, P("@ID", id), P("@Brand", brand), P("@Type", typeId), P("@Ar", ar), P("@En", en), P("@Position", position),
                       P("@Active", active), P("@Kind", kind), P("@Actor", actor.ID), P("@Action", If(id = 0, "create", "update")))
                tx.Commit()
            End Using
        End Using
    End Sub

    Friend Shared Sub DeleteCatalog(actor As Viewer, topics As Boolean, id As Integer)
        RequireAdmin(actor)
        If id < 1 Then Throw New ArgumentException("اختر سجلًا صحيحًا.")
        Dim tableName = If(topics, "SupportTopics", "SupportTypes")
        Dim sql = "DECLARE @Brand int; SELECT @Brand=BrandID FROM dbo." & tableName & " WITH(UPDLOCK,HOLDLOCK) WHERE ID=@ID AND IsDeleted=0; " &
            "IF @Brand IS NULL THROW 51530,N'السجل غير متاح أو تم حذفه مسبقًا.',1; "
        If Not topics Then
            sql &= "IF EXISTS(SELECT 1 FROM dbo.SupportTopics WITH(HOLDLOCK) WHERE TypeID=@ID AND IsDeleted=0) THROW 51530,N'يرتبط النوع بمواضيع. أوقف النوع أو راجع مواضيعه قبل الحذف.',1; "
        End If
        sql &= "IF EXISTS(SELECT 1 FROM dbo.SupportRequests WITH(HOLDLOCK) WHERE " & If(topics,"TopicID","TypeID") & "=@ID) THROW 51530,N'لا يمكن حذف سجل مرتبط بطلبات سابقة. يمكنك إيقافه من التعديل.',1; " &
            "UPDATE dbo." & tableName & " SET Active=0,IsDeleted=1 WHERE ID=@ID; " &
            "INSERT dbo.SupportCatalogEvents(BrandID,Kind,ItemID,ActorID,Action) VALUES(@Brand,@Kind,@ID,@Actor,'delete');"
        Using cn=Connection()
            cn.Open()
            Using tx=cn.BeginTransaction()
                Scalar(cn,tx,sql,P("@ID",id),P("@Kind",If(topics,"P","T")),P("@Actor",actor.ID))
                tx.Commit()
            End Using
        End Using
    End Sub

    Friend Shared Function Submit(actor As Viewer, operation As Guid, brand As Integer, branch As Integer, typeId As Integer, topic As Integer,
                                  title As String, details As String, anonymous As Boolean, files As XElement) As Integer
        If actor.Admin OrElse brand < 1 OrElse typeId < 1 OrElse topic < 1 OrElse title.Length < 1 OrElse title.Length > 300 OrElse details.Length < 1 OrElse details.Length > 10000 Then
            Throw New ArgumentException("أكمل العلامة والنوع والموضوع والعنوان والتفاصيل.")
        End If
        Using cn = Connection()
            cn.Open()
            Using tx = cn.BeginTransaction(IsolationLevel.Serializable)
                Dim previous = Scalar(cn, tx, "SELECT ID FROM dbo.SupportRequests WITH(UPDLOCK,HOLDLOCK) WHERE Customer=@Customer AND OwnerID=@Actor AND Operation=@Operation",
                                      P("@Customer", actor.Customer), P("@Actor", actor.ID), P("@Operation", operation))
                If previous IsNot Nothing Then
                    tx.Commit()
                    Return -CInt(previous)
                End If
                Dim sql = "IF NOT EXISTS(SELECT 1 FROM dbo.Brands b WHERE b.ID=@Brand AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0 AND " &
                    "((@Customer=1 AND EXISTS(SELECT 1 FROM dbo.CRM_Account_Brands a WHERE a.Account_ID=@Actor AND a.Brand_ID=b.ID)) OR " &
                    "(@Customer=0 AND EXISTS(SELECT 1 FROM dbo.UsersMembers u WHERE u.ID=@Actor AND u.Brand_ID=b.ID AND u.IsActive=1 AND ISNULL(u.IsDeleted,0)=0 AND u.Type NOT IN(1,7))))) " &
                    "THROW 51530,N'اختر علامة تجارية متاحة لحسابك.',1; " &
                    "IF @Branch IS NOT NULL AND (@Customer=0 OR NOT EXISTS(SELECT 1 FROM dbo.Branches b JOIN dbo.CRM_Account_Branches a ON a.Branch_ID=b.ID AND a.Brand_ID=b.BrandID WHERE a.Account_ID=@Actor AND b.ID=@Branch AND b.BrandID=@Brand AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0)) " &
                    "THROW 51530,N'اختر فرعًا متاحًا لهذه العلامة أو اترك الفرع فارغًا.',1; " &
                    "IF NOT EXISTS(SELECT 1 FROM dbo.SupportTopics p WITH(HOLDLOCK) JOIN dbo.SupportTypes t WITH(HOLDLOCK) ON t.ID=p.TypeID AND t.BrandID=p.BrandID WHERE p.ID=@Topic AND t.ID=@Type AND t.BrandID=@Brand AND t.Active=1 AND p.Active=1 AND p.IsDeleted=0 AND t.IsDeleted=0) THROW 51530,N'اختر نوعًا وموضوعًا متاحين لهذه العلامة.',1; " &
                    "INSERT dbo.SupportRequests(BrandID,BranchID,TypeID,TopicID,Customer,OwnerID,Anonymous,Title,Details,Operation) VALUES(@Brand,@Branch,@Type,@Topic,@Customer,@Actor,@Anonymous,@Title,@Details,@Operation); " &
                    "DECLARE @ID int=SCOPE_IDENTITY(); INSERT dbo.SupportEvents(RequestID,EventType,ActorID,ActorCustomer) VALUES(@ID,1,@Actor,@Customer); DECLARE @Event bigint=SCOPE_IDENTITY(); " &
                    "INSERT dbo.SupportNotices(RequestID,EventID,Customer,RecipientID,Kind) SELECT @ID,@Event,0,ID,1 FROM dbo.UsersMembers WHERE Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0; " &
                    "INSERT dbo.SupportAttachments(RequestID,StoragePath,OriginalName,SizeBytes) SELECT @ID,x.n.value('@name','nvarchar(260)'),x.n.value('@original','nvarchar(255)'),x.n.value('@size','int') FROM @Files.nodes('/files/file') x(n); SELECT @ID;"
                Dim fileParam As New SqlParameter("@Files", SqlDbType.Xml) With {.Value = files.ToString()}
                Dim id = CInt(Scalar(cn, tx, sql, P("@Brand", brand), P("@Branch", If(branch = 0, Nothing, CObj(branch))), P("@Type", typeId), P("@Topic", topic),
                                    P("@Customer", actor.Customer), P("@Actor", actor.ID), P("@Anonymous", anonymous), P("@Title", title), P("@Details", details),
                                    P("@Operation", operation), fileParam))
                tx.Commit()
                Return id
            End Using
        End Using
    End Function

    Private Const Access As String = "(@Admin=1 OR (r.Customer=@Customer AND r.OwnerID=@Actor))"
    Private Const Labels As String = " JOIN dbo.Brands b ON b.ID=r.BrandID JOIN dbo.SupportTypes t ON t.ID=r.TypeID JOIN dbo.SupportTopics p ON p.ID=r.TopicID"

    Friend Shared Function Listing(actor As Viewer, source As Boolean, search As String, status As Integer, page As Integer, Optional brand As Integer = 0) As DataTable
        Return Read("SELECT r.ID,r.Title,r.Status,r.CreatedUtc,b.Title_Ar Brand,t.NameAr TypeName,COUNT_BIG(*) OVER() Total FROM dbo.SupportRequests r" & Labels &
                    " WHERE r.Customer=@Source AND " & Access & " AND (@Search='' OR CHARINDEX(@Search,r.Title)>0 OR CONVERT(nvarchar(20),r.ID)=@Search) " &
                    "AND (@Brand=0 OR r.BrandID=@Brand) AND (@Status=0 OR r.Status=@Status) ORDER BY r.ID DESC OFFSET @Offset ROWS FETCH NEXT 25 ROWS ONLY",
                    P("@Source", source), P("@Admin", actor.Admin), P("@Customer", actor.Customer), P("@Actor", actor.ID), P("@Search", search),
                    P("@Status", status), P("@Brand", brand), P("@Offset", (page - 1) * 25))
    End Function

    Friend Shared Function RequestCounts(actor As Viewer, customers As Boolean, brand As Integer) As DataTable
        RequireAdmin(actor)
        Return Read("SELECT Status, COUNT_BIG(*) Total FROM dbo.SupportRequests WHERE Customer=@Customer " &
                    "AND (@Brand=0 OR BrandID=@Brand) GROUP BY Status", P("@Customer", customers), P("@Brand", brand))
    End Function

    Friend Shared Function Detail(actor As Viewer, id As Integer) As DataRow
        Dim table = Read("SELECT r.ID,r.Customer,r.Title,r.Details,r.Status,r.CreatedUtc,r.Anonymous,r.Revision,b.Title_Ar Brand,t.NameAr TypeName,p.NameAr Topic, " &
                         "CASE WHEN r.Anonymous=0 OR @Admin=0 THEN br.Title_Ar END Branch,CASE WHEN r.Anonymous=0 THEN COALESCE(u.FullName_Ar,a.Name_AR) END Applicant " &
                         "FROM dbo.SupportRequests r" & Labels & " LEFT JOIN dbo.Branches br ON br.ID=r.BranchID " &
                         "LEFT JOIN dbo.UsersMembers u ON r.Customer=0 AND r.Anonymous=0 AND u.ID=r.OwnerID LEFT JOIN dbo.CRM_Accounts a ON r.Customer=1 AND r.Anonymous=0 AND a.ID=r.OwnerID " &
                         "WHERE r.ID=@ID AND " & Access, P("@ID", id), P("@Admin", actor.Admin), P("@Customer", actor.Customer), P("@Actor", actor.ID))
        If table.Rows.Count <> 1 Then Throw New HttpException(404, "الطلب غير متاح.")
        Return table.Rows(0)
    End Function

    Friend Shared Sub RecordAccess(actor As Viewer, id As Integer, eventType As Integer)
        Read("INSERT dbo.SupportEvents(RequestID,EventType,ActorID,ActorCustomer) SELECT r.ID,@Event,@Actor,@Customer FROM dbo.SupportRequests r WHERE r.ID=@ID AND " & Access &
             "; UPDATE dbo.SupportNotices SET ReadUtc=SYSUTCDATETIME() WHERE @Event=2 AND RequestID=@ID AND Customer=@Customer AND RecipientID=@Actor AND ReadUtc IS NULL;",
             P("@Event", eventType), P("@ID", id), P("@Admin", actor.Admin), P("@Customer", actor.Customer), P("@Actor", actor.ID))
    End Sub

    Friend Shared Function Events(actor As Viewer, id As Integer) As DataTable
        Return Read("SELECT e.EventType,e.Body,e.CreatedUtc,CASE WHEN e.ActorCustomer=r.Customer AND e.ActorID=r.OwnerID THEN " &
                    "CASE WHEN r.Anonymous=1 THEN N'هوية مخفية' ELSE N'صاحب الطلب' END WHEN @Admin=1 THEN u.FullName_Ar ELSE N'إدارة النظام' END ActorName " &
                    "FROM dbo.SupportRequests r JOIN dbo.SupportEvents e ON e.RequestID=r.ID LEFT JOIN dbo.UsersMembers u ON e.ActorCustomer=0 AND u.ID=e.ActorID " &
                    "WHERE r.ID=@ID AND " & Access & " AND (@Admin=1 OR e.EventType IN(3,4)) ORDER BY e.ID",
                    P("@ID", id), P("@Admin", actor.Admin), P("@Customer", actor.Customer), P("@Actor", actor.ID))
    End Function

    Friend Shared Function Attachments(actor As Viewer, requestId As Integer, fileId As Integer) As DataTable
        Return Read("SELECT f.ID,f.RequestID,f.StoragePath,f.SizeBytes,CASE WHEN r.Anonymous=1 AND @Admin=1 THEN N'مرفق-' + CONVERT(nvarchar(20),f.ID) + SUBSTRING(f.StoragePath,CHARINDEX('.',f.StoragePath),10) ELSE f.OriginalName END DisplayName " &
                    "FROM dbo.SupportAttachments f JOIN dbo.SupportRequests r ON r.ID=f.RequestID WHERE (@Request=0 OR f.RequestID=@Request) AND (@File=0 OR f.ID=@File) AND " & Access & " ORDER BY f.ID",
                    P("@Request", requestId), P("@File", fileId), P("@Admin", actor.Admin), P("@Customer", actor.Customer), P("@Actor", actor.ID))
    End Function

    Friend Shared Sub Reply(actor As Viewer, id As Integer, revision As Byte(), body As String, close As Boolean)
        RequireAdmin(actor)
        If revision Is Nothing OrElse revision.Length <> 8 OrElse body.Length > 10000 OrElse (body.Length = 0 AndAlso Not close) Then Throw New ArgumentException("أدخل الرد قبل الحفظ.")
        Using cn = Connection()
            cn.Open()
            Using tx = cn.BeginTransaction()
                Dim sql = "UPDATE dbo.SupportRequests SET Status=CASE WHEN @Close=1 THEN 3 ELSE 2 END WHERE ID=@ID AND Revision=@Version AND Status<>3; " &
                    "IF @@ROWCOUNT<>1 THROW 51530,N'تم تحديث الطلب. أعد فتحه قبل الرد.',1; " &
                    "IF @Body<>N'' BEGIN INSERT dbo.SupportEvents(RequestID,EventType,ActorID,ActorCustomer,Body) VALUES(@ID,3,@Actor,0,@Body); DECLARE @Event bigint=SCOPE_IDENTITY(); " &
                    "INSERT dbo.SupportNotices(RequestID,EventID,Customer,RecipientID,Kind) SELECT ID,@Event,Customer,OwnerID,2 FROM dbo.SupportRequests WHERE ID=@ID; END; " &
                    "IF @Close=1 INSERT dbo.SupportEvents(RequestID,EventType,ActorID,ActorCustomer) VALUES(@ID,4,@Actor,0);"
                Scalar(cn, tx, sql, P("@ID", id), P("@Version", revision), P("@Actor", actor.ID), P("@Body", body), P("@Close", close))
                tx.Commit()
            End Using
        End Using
    End Sub

    Friend Shared Function Notices(actor As Viewer) As DataTable
        Return Read("IF OBJECT_ID(N'dbo.SupportNotices','U') IS NULL RETURN; SELECT TOP(50) r.ID,r.Title,r.Customer SourceCustomer,t.NameAr TypeName,n.Kind NotificationType,n.CreatedUtc SendDate " &
                    "FROM dbo.SupportNotices n JOIN dbo.SupportRequests r ON r.ID=n.RequestID JOIN dbo.SupportTypes t ON t.ID=r.TypeID " &
                    "WHERE n.Customer=@Customer AND n.RecipientID=@Actor AND n.ReadUtc IS NULL ORDER BY n.ID DESC", P("@Customer", actor.Customer), P("@Actor", actor.ID))
    End Function

    Friend Shared Sub RequireAdmin(actor As Viewer)
        If Not actor.Admin Then Throw New HttpException(403, "هذه الصفحة متاحة لمدير النظام.")
    End Sub
End Class
