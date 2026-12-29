-- Apply after 010 with one connection, abort on first error.
SET XACT_ABORT ON;
BEGIN TRANSACTION;
GO
IF OBJECT_ID('dbo.Correspondence_Policy') IS NULL
 CREATE TABLE dbo.Correspondence_Policy(BrandID int PRIMARY KEY REFERENCES dbo.Brands(ID),Config nvarchar(max) NOT NULL CHECK (ISJSON(Config)=1),Revision int NOT NULL DEFAULT 1);
IF OBJECT_ID('dbo.Correspondence_PolicyAudit') IS NULL
 CREATE TABLE dbo.Correspondence_PolicyAudit(ID bigint IDENTITY PRIMARY KEY,BrandID int NOT NULL,ActorID int NOT NULL,ChangedUtc datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),Operation varchar(12) NOT NULL,SourceBrand int,BeforeJson nvarchar(max) NOT NULL,AfterJson nvarchar(max) NOT NULL);
GO
-- flags: create, task, due, priority, files, multiple, close, transfer.
-- scopes indexed by recipient type minus one: off, brand, branch, department, shift, department+shift.
CREATE OR ALTER FUNCTION dbo.Correspondence_DefaultPolicy() RETURNS nvarchar(max) AS
BEGIN
 RETURN N'{"roles":[{"id":2,"flags":255,"scopes":[0,1,2,2,0,2]},{"id":3,"flags":255,"scopes":[0,2,0,4,0,4]},{"id":4,"flags":81,"scopes":[0,2,4,0,0,3]},{"id":5,"flags":16,"scopes":[0,0,0,0,0,0]},{"id":6,"flags":255,"scopes":[0,2,2,3,0,0]}],"notices":1022}';
END;
GO
INSERT dbo.Correspondence_Policy(BrandID,Config)
 SELECT ID,dbo.Correspondence_DefaultPolicy() FROM dbo.Brands b WHERE ISNULL(IsDeleted,0)=0 AND NOT EXISTS(SELECT 1 FROM dbo.Correspondence_Policy WHERE BrandID=b.ID);
GO
CREATE OR ALTER FUNCTION dbo.Correspondence_Flags(@Actor int) RETURNS int AS
BEGIN
 DECLARE @f int;
 SELECT @f=CASE WHEN u.Type=1 THEN 255 ELSE ISNULL(r.flags,16) END
 FROM dbo.UsersMembers u LEFT JOIN dbo.Correspondence_Policy p ON p.BrandID=u.Brand_ID
 OUTER APPLY (SELECT flags FROM OPENJSON(ISNULL(p.Config,dbo.Correspondence_DefaultPolicy()),'$.roles') WITH(id int,flags int) WHERE id=u.Type) r
 WHERE u.ID=@Actor AND u.IsActive=1 AND ISNULL(u.IsDeleted,0)=0;
 RETURN ISNULL(@f,0);
END;
GO
CREATE OR ALTER PROCEDURE dbo.Correspondence_MyFlags @Actor int AS
 SELECT dbo.Correspondence_Flags(@Actor) AS Flags;
GO
CREATE OR ALTER FUNCTION dbo.Correspondence_RecipientsFor(@Actor int,@Brand int,@Draft nvarchar(max))
RETURNS TABLE AS RETURN
SELECT b.ID,b.FullName_Ar,b.User_Image,b.Type,b.Brand_ID,b.Branch_ID,b.Shif_ID
FROM dbo.UsersMembers a JOIN dbo.UsersMembers b ON a.ID<>b.ID
JOIN dbo.Brands br ON br.ID=b.Brand_ID AND ISNULL(br.IsDeleted,0)=0 AND ISNULL(br.IsActive,1)=1
LEFT JOIN dbo.Correspondence_Policy p ON p.BrandID=a.Brand_ID
OUTER APPLY (
 SELECT TRY_CONVERT(int,s.value) AS ScopeID FROM OPENJSON(COALESCE(@Draft,p.Config,dbo.Correspondence_DefaultPolicy()),'$.roles')
 WITH(id int,flags int,scopes nvarchar(max) AS JSON) r CROSS APPLY OPENJSON(r.scopes) s
 WHERE r.id=a.Type AND r.flags&1=1 AND TRY_CONVERT(int,s.[key])+1=b.Type
) scopeRule
WHERE a.ID=@Actor AND a.IsActive=1 AND ISNULL(a.IsDeleted,0)=0 AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0
AND ((a.Type=1 AND b.Brand_ID=@Brand AND b.Type<>1)
 OR (a.Type<>1 AND a.Brand_ID=b.Brand_ID AND (scopeRule.ScopeID=1 OR
 (a.Branch_ID=b.Branch_ID AND (scopeRule.ScopeID=2 OR
 (scopeRule.ScopeID IN(3,5) AND a.Department_ID=b.Department_ID AND (scopeRule.ScopeID=3 OR a.Shif_ID=b.Shif_ID))
 OR (scopeRule.ScopeID=4 AND a.Shif_ID=b.Shif_ID))))));
GO
CREATE OR ALTER FUNCTION dbo.Correspondence_AllowedRecipients(@Actor int,@Brand int)
RETURNS TABLE AS RETURN SELECT * FROM dbo.Correspondence_RecipientsFor(@Actor,@Brand,NULL);
GO
CREATE OR ALTER PROCEDURE dbo.Correspondence_Policies @Actor int,@Operation varchar(12)='load',@Brand int=0,@Revision int=0,@Source int=0,@Config nvarchar(max)=NULL AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0) THROW 51400,N'غير مسموح.',1;
 IF @Operation='brands' BEGIN SELECT ID,Title_Ar FROM dbo.Brands WHERE ISNULL(IsDeleted,0)=0 AND ISNULL(IsActive,1)=1 ORDER BY Title_Ar; RETURN; END;
 IF NOT EXISTS(SELECT 1 FROM dbo.Brands WHERE ID=@Brand AND ISNULL(IsDeleted,0)=0 AND ISNULL(IsActive,1)=1) THROW 51400,N'اختر علامة تجارية فعالة.',1;
 IF @Operation='defaults' BEGIN SELECT dbo.Correspondence_DefaultPolicy() Config; RETURN; END;
 IF @Operation='people' BEGIN
 SELECT u.ID,u.FullName_Ar,u.Type,b.Title_Ar Branch,d.Title_Ar Dept,s.Title_Ar ShiftName FROM dbo.UsersMembers u
 LEFT JOIN dbo.Branches b ON b.ID=u.Branch_ID LEFT JOIN dbo.Departments d ON d.ID=u.Department_ID LEFT JOIN dbo.Shift s ON s.ID=u.Shif_ID
 WHERE u.Brand_ID=@Brand AND u.IsActive=1 AND ISNULL(u.IsDeleted,0)=0 AND u.Type BETWEEN 2 AND 6 ORDER BY u.FullName_Ar; RETURN; END;
 IF @Operation='preview' BEGIN
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Source AND Type BETWEEN 2 AND 6 AND Brand_ID=@Brand) THROW 51400,N'اختر حسابًا من العلامة المحددة.',1;
 SELECT r.FullName_Ar,r.Type,b.Title_Ar Branch FROM dbo.Correspondence_RecipientsFor(@Source,@Brand,@Config) r LEFT JOIN dbo.Branches b ON b.ID=r.Branch_ID ORDER BY r.Type,r.FullName_Ar; RETURN; END;
 IF @Operation='audit' BEGIN SELECT TOP(100) h.ID,h.Operation,h.SourceBrand,h.BeforeJson,h.AfterJson,CONVERT(varchar(19),h.ChangedUtc,120) AS Stamp,u.FullName_Ar FROM dbo.Correspondence_PolicyAudit h LEFT JOIN dbo.UsersMembers u ON u.ID=h.ActorID WHERE h.BrandID=@Brand ORDER BY h.ID DESC; RETURN; END;
 IF @Operation IN('save','copy','reset') BEGIN
 BEGIN TRAN;
 DECLARE @before nvarchar(max),@rev int;
 SELECT @before=Config,@rev=Revision FROM dbo.Correspondence_Policy WITH(UPDLOCK,HOLDLOCK) WHERE BrandID=@Brand;
 IF ISNULL(@rev,0)<>@Revision THROW 51400,N'عدّل مدير آخر الإعدادات. حدّث الصفحة قبل الحفظ.',1;
 IF @Operation='reset' SET @Config=dbo.Correspondence_DefaultPolicy();
 IF @Operation='copy' BEGIN
 IF @Source=@Brand OR NOT EXISTS(SELECT 1 FROM dbo.Brands WHERE ID=@Source AND IsActive=1 AND ISNULL(IsDeleted,0)=0) THROW 51400,N'اختر علامة أخرى للنسخ.',1;
 IF ISNULL(@Config,'')<>ISNULL((SELECT Config FROM dbo.Correspondence_Policy WHERE BrandID=@Source),dbo.Correspondence_DefaultPolicy()) THROW 51400,N'تغيّرت صلاحيات المصدر. أعد تحميل المعاينة.',1; END;
 IF ISNULL(ISJSON(@Config),0)=0 OR ISNULL(TRY_CONVERT(int,JSON_VALUE(@Config,'$.notices')),-1) NOT BETWEEN 0 AND 1023 THROW 51400,N'إعدادات التنبيه غير صحيحة.',1;
 IF (SELECT COUNT(*) FROM OPENJSON(@Config,'$.roles'))<>5 OR
 (SELECT COUNT(DISTINCT id) FROM OPENJSON(@Config,'$.roles') WITH(id int,flags int,scopes nvarchar(max) AS JSON) r
 WHERE id BETWEEN 2 AND 6 AND flags BETWEEN 0 AND 255 AND (SELECT COUNT(*) FROM OPENJSON(scopes) WHERE TRY_CONVERT(int,[key]) BETWEEN 0 AND 5 AND TRY_CONVERT(int,value) BETWEEN 0 AND 5)=6 AND (SELECT COUNT(*) FROM OPENJSON(scopes))=6)<>5 THROW 51400,N'راجع صلاحيات الأدوار.',1;
 IF @rev IS NULL INSERT dbo.Correspondence_Policy(BrandID,Config) VALUES(@Brand,@Config);
 ELSE UPDATE dbo.Correspondence_Policy SET Config=@Config,Revision=Revision+1 WHERE BrandID=@Brand;
 INSERT dbo.Correspondence_PolicyAudit(BrandID,ActorID,Operation,SourceBrand,BeforeJson,AfterJson) VALUES(@Brand,@Actor,@Operation,NULLIF(@Source,0),ISNULL(@before,dbo.Correspondence_DefaultPolicy()),@Config);
 COMMIT;
 END;
 SELECT ISNULL(p.Config,dbo.Correspondence_DefaultPolicy()) Config,ISNULL(p.Revision,0) Revision FROM (SELECT @Brand id) b LEFT JOIN dbo.Correspondence_Policy p ON p.BrandID=b.id;
END;
GO
CREATE OR ALTER PROCEDURE dbo.Correspondence_Detail @Actor int,@ThreadID int,@Supervisory bit=0
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.Correspondence_Access(@Actor) WHERE ID=@ThreadID AND (@Supervisory=0 OR IsAdmin=1))
  THROW 51400,N'المحادثة غير متاحة لك.',1;
 SELECT o.*,a.IsParticipant,a.IsAdmin,
 CAST(CASE WHEN a.IsParticipant=1 AND @Supervisory=0 AND o.CloseDate IS NULL AND o.ArchivedAt IS NULL THEN 1 ELSE 0 END AS bit) CanReply,
 CAST(CASE WHEN dbo.Correspondence_Flags(@Actor)&64=64 AND o.CreatedBy=@Actor AND @Supervisory=0 AND o.CloseDate IS NULL AND o.ArchivedAt IS NULL AND EXISTS(SELECT 1 FROM dbo.Correspondence_Thread_Messages lastMessage WHERE lastMessage.ID=(SELECT MAX(ID) FROM dbo.Correspondence_Thread_Messages WHERE ThreadID=o.ID) AND lastMessage.SenderID<>o.CreatedBy AND lastMessage.ReceivedID=o.CreatedBy) THEN 1 ELSE 0 END AS bit) CanClose,
 CAST(CASE WHEN a.IsAdmin=1 AND o.InactiveCreator=1 AND o.CloseDate IS NULL AND o.ArchivedAt IS NULL THEN 1 ELSE 0 END AS bit) CanArchive,
 CASE WHEN @Supervisory=1 OR a.IsParticipant=0 THEN o.SenderName+N' ← '+o.ReceiverName WHEN o.SenderID=@Actor THEN o.ReceiverName ELSE o.SenderName END OtherName,
 CASE WHEN o.SenderID=@Actor THEN o.ReceiverImage ELSE o.SenderImage END OtherImage
 FROM dbo.Correspondence_Overview o JOIN dbo.Correspondence_Access(@Actor) a ON a.ID=o.ID WHERE o.ID=@ThreadID;
END;
GO
CREATE OR ALTER PROCEDURE dbo.Insert_Correspondence_Thread
 @Actor int,@Brand int,@Recipients xml,@Title nvarchar(200),@Brief nvarchar(2000),@Body nvarchar(4000),@RequiresCompletion bit,@DueDate datetime,@Files xml,@Priority int=1,@RelatedThreadID int=NULL
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @Type int,@Now datetime=GETUTCDATE(),@Sender int,@Receiver int,@Creator int,@Closed datetime,@Required bit,@Message int,@Target int;
 SELECT @Type=Type FROM dbo.UsersMembers WHERE ID=@Actor AND IsActive=1 AND ISNULL(IsDeleted,0)=0;
 IF @Type IS NULL THROW 51400,N'الحساب غير متاح لاستخدام المراسلات.',1;
 DECLARE @ThreadID int;
  IF NULLIF(LTRIM(RTRIM(@Title)),'') IS NULL THROW 51400,N'أدخل عنوان المحادثة.',1;
  IF NULLIF(LTRIM(RTRIM(@Body)),'') IS NULL AND ISNULL(@Files.exist('/files/file'),0)=0 THROW 51400,N'أدخل الرسالة الأولى أو أرفق ملفًا.',1;
  IF @DueDate IS NOT NULL AND @DueDate<=@Now THROW 51400,N'يجب أن يكون الموعد المحدد في المستقبل.',1;
  DECLARE @Targets TABLE(ID int PRIMARY KEY);
  INSERT @Targets SELECT DISTINCT x.n.value('@id','int') FROM @Recipients.nodes('/items/item') x(n);
  DECLARE @Count int=(SELECT COUNT(*) FROM @Targets),@Batch uniqueidentifier=NULL;
  IF @Count=0 THROW 51400,N'اختر المستلم المناسب.',1;
  IF @Count>1 SET @Batch=NEWID();
  BEGIN TRANSACTION;
  DECLARE @flags int=dbo.Correspondence_Flags(@Actor);
  IF @flags&1=0 OR (@Count>1 AND @flags&32=0) OR (@RequiresCompletion=1 AND @flags&2=0)
   OR (@DueDate IS NOT NULL AND (@flags&4=0 OR ISNULL(@RequiresCompletion,0)=0))
   OR (@RelatedThreadID IS NOT NULL AND @flags&128=0)
   OR (@flags&16=0 AND @Files.exist('/files/file')=1)
   BEGIN ROLLBACK;THROW 51400,N'الإجراء غير متاح ضمن صلاحيات المراسلات الحالية.',1;END;
  IF @flags&8=0 SET @Priority=(SELECT TOP(1) ID FROM dbo.Correspondence_Catalog WHERE Kind='P' AND IsActive=1 AND IsDeleted=0 ORDER BY IsUrgent,CASE WHEN ID=1 THEN 0 ELSE 1 END,SortOrder,ID);
  DECLARE @PriorityName nvarchar(200),@PriorityRank int,@PriorityUrgent bit;
  SELECT @PriorityName=Title,@PriorityRank=SortOrder,@PriorityUrgent=IsUrgent FROM dbo.Correspondence_Catalog WITH(UPDLOCK,HOLDLOCK) WHERE ID=@Priority AND Kind='P' AND IsActive=1 AND IsDeleted=0;
  IF @PriorityName IS NULL BEGIN ROLLBACK;THROW 51400,N'اختر أولوية فعالة؛ قد تكون الخيارات قد تغيرت.',1;END;
  IF @RelatedThreadID IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.Correspondence_Threads WITH(UPDLOCK,HOLDLOCK)
   WHERE ID=@RelatedThreadID AND CreatedBy=@Actor AND RequiresCompletion=1 AND CloseDate IS NOT NULL
    AND ArchivedAt IS NULL AND ClosureKind='transfer' AND ISNULL(IsDeleted,0)=0)
   BEGIN ROLLBACK;THROW 51400,N'التكليف السابق غير متاح لنقل المسؤولية.',1;END;
  IF @RelatedThreadID IS NOT NULL AND @RequiresCompletion<>1
   BEGIN ROLLBACK;THROW 51400,N'نقل المسؤولية يتطلب تكليفًا جديدًا.',1;END;
  IF EXISTS(SELECT 1 FROM @Targets r WHERE NOT EXISTS(SELECT 1 FROM dbo.Correspondence_AllowedRecipients(@Actor,@Brand) a WHERE a.ID=r.ID))
  BEGIN ROLLBACK; THROW 51400,N'أحد المستلمين خارج نطاق المراسلة المسموح لك.',1; END;
  DECLARE @Created TABLE(ID int);
  DECLARE recipients CURSOR LOCAL FAST_FORWARD FOR SELECT ID FROM @Targets;
  OPEN recipients;FETCH NEXT FROM recipients INTO @Target;
  WHILE @@FETCH_STATUS=0
  BEGIN
   INSERT dbo.Correspondence_Threads(Title,Brief,SenderID,ReceiverID,RequiresCompletion,DueDate,Status,CreatedDate,CreatedBy,IsDeleted,IsBroadcast,BroadcastID,Priority,RelatedThreadID,PriorityName,PriorityRank,PriorityUrgent)
    VALUES(@Title,@Brief,@Actor,@Target,@RequiresCompletion,@DueDate,1,@Now,@Actor,0,CASE WHEN @Count>1 THEN 1 ELSE 0 END,@Batch,@Priority,@RelatedThreadID,@PriorityName,@PriorityRank,@PriorityUrgent);
   SET @ThreadID=SCOPE_IDENTITY(); INSERT @Created VALUES(@ThreadID);
   INSERT dbo.Correspondence_Parties(ThreadID,UserID,FullName,UserType,BrandID,BrandName,BranchID,BranchName,DepartmentID,DepartmentName,JobTitleID,JobTitleName,ShiftID,ShiftName,CapturedAt)
   SELECT @ThreadID,u.ID,u.FullName_Ar,u.Type,u.Brand_ID,b.Title_Ar,u.Branch_ID,br.Title_Ar,u.Department_ID,d.Title_Ar,u.JobTitle_ID,j.Title_Ar,u.Shif_ID,s.Title_Ar,@Now
   FROM dbo.UsersMembers u LEFT JOIN dbo.Brands b ON b.ID=u.Brand_ID LEFT JOIN dbo.Branches br ON br.ID=u.Branch_ID
   LEFT JOIN dbo.Departments d ON d.ID=u.Department_ID LEFT JOIN dbo.JobTitles j ON j.ID=u.JobTitle_ID LEFT JOIN dbo.Shift s ON s.ID=u.Shif_ID
   WHERE u.ID IN(@Actor,@Target);
   INSERT dbo.Correspondence_Thread_Messages(ThreadID,SenderID,ReceivedID,Body,CreatedDate,IsRead) VALUES(@ThreadID,@Actor,@Target,@Body,@Now,0);
   SET @Message=SCOPE_IDENTITY();
   INSERT dbo.Correspondence_Message_Attachments(MessageID,FileName,File_Type,FileSize,CreatedDate)
    SELECT @Message,x.n.value('@name','nvarchar(255)'),x.n.value('@type','nvarchar(100)'),x.n.value('@size','bigint'),@Now FROM @Files.nodes('/files/file') x(n);
   EXEC dbo.Correspondence_PublishNotice @Actor,@ThreadID,'created',@Message;
   FETCH NEXT FROM recipients INTO @Target;
  END;
  CLOSE recipients;DEALLOCATE recipients;COMMIT;
  SELECT ID FROM @Created;RETURN;
END;
GO
CREATE OR ALTER PROCEDURE dbo.Insert_Correspondence_Thread_Message
 @Actor int,@ThreadID int,@Body nvarchar(4000),@Files xml
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @Type int,@Now datetime=GETUTCDATE(),@Sender int,@Receiver int,@Creator int,@Closed datetime,@Required bit,@Message int,@Target int;
 SELECT @Type=Type FROM dbo.UsersMembers WHERE ID=@Actor AND IsActive=1 AND ISNULL(IsDeleted,0)=0;
 IF @Type IS NULL THROW 51400,N'الحساب غير متاح لاستخدام المراسلات.',1;
 IF dbo.Correspondence_Flags(@Actor)&16=0 AND @Files.exist('/files/file')=1 THROW 51400,N'لا تملك صلاحية إرسال المرفقات.',1;
 BEGIN TRANSACTION;
 SELECT @Sender=SenderID,@Receiver=ReceiverID,@Creator=CreatedBy,@Closed=COALESCE(CloseDate,ArchivedAt),@Required=RequiresCompletion
 FROM dbo.Correspondence_Threads WITH(UPDLOCK,HOLDLOCK) WHERE ID=@ThreadID AND ISNULL(IsDeleted,0)=0 AND @Actor IN(SenderID,ReceiverID);
 IF @Sender IS NULL BEGIN ROLLBACK;THROW 51400,N'المحادثة غير متاحة لك.',1;END;
 IF @Closed IS NOT NULL BEGIN ROLLBACK;THROW 51400,N'المحادثة منتهية؛ لا يمكن إضافة ردود أو إغلاقها مرة أخرى.',1;END;
 SET @Target=CASE WHEN @Actor=@Sender THEN @Receiver ELSE @Sender END;
 IF NULLIF(LTRIM(RTRIM(@Body)),'') IS NULL AND ISNULL(@Files.exist('/files/file'),0)=0 BEGIN ROLLBACK;THROW 51400,N'اكتب الرد أو أرفق ملفًا.',1;END;
 INSERT dbo.Correspondence_Thread_Messages(ThreadID,SenderID,ReceivedID,Body,CreatedDate,IsRead) VALUES(@ThreadID,@Actor,@Target,@Body,@Now,0);
 SET @Message=SCOPE_IDENTITY();
 INSERT dbo.Correspondence_Message_Attachments(MessageID,FileName,File_Type,FileSize,CreatedDate)
  SELECT @Message,x.n.value('@name','nvarchar(255)'),x.n.value('@type','nvarchar(100)'),x.n.value('@size','bigint'),@Now FROM @Files.nodes('/files/file') x(n);
 EXEC dbo.Correspondence_PublishNotice @Actor,@ThreadID,'reply',@Message;
 UPDATE dbo.Correspondence_Threads SET ModifyUser=@Actor,ModifyDate=@Now WHERE ID=@ThreadID;
 COMMIT;SELECT @Message ID;
END;
GO
CREATE OR ALTER PROCEDURE dbo.Update_Correspondence_Thread_Close
 @Actor int,@ThreadID int,@IsCompleted bit,@ClosureKind varchar(12)='normal',@CloseReason nvarchar(1000)=NULL,@ClosureReasonID int=NULL
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @Type int,@Now datetime=GETUTCDATE(),@Sender int,@Receiver int,@Creator int,@Closed datetime,@Required bit,@Message int,@Target int;
 SELECT @Type=Type FROM dbo.UsersMembers WHERE ID=@Actor AND IsActive=1 AND ISNULL(IsDeleted,0)=0;
 IF @Type IS NULL THROW 51400,N'الحساب غير متاح لاستخدام المراسلات.',1;
 BEGIN TRANSACTION;
 DECLARE @ClosureReasonName nvarchar(200);
 IF @ClosureReasonID IS NULL SET @ClosureReasonID=CASE @ClosureKind WHEN 'normal' THEN 3 WHEN 'transfer' THEN 4 END;
 SELECT @ClosureReasonName=Title,@ClosureKind=Behavior FROM dbo.Correspondence_Catalog WITH(UPDLOCK,HOLDLOCK) WHERE ID=@ClosureReasonID AND Kind='R' AND IsActive=1 AND IsDeleted=0;
 IF @ClosureReasonName IS NULL BEGIN ROLLBACK;THROW 51400,N'اختر سبب إنهاء فعالًا؛ قد تكون الخيارات قد تغيرت.',1;END;
 SELECT @Sender=SenderID,@Receiver=ReceiverID,@Creator=CreatedBy,@Closed=COALESCE(CloseDate,ArchivedAt),@Required=RequiresCompletion
 FROM dbo.Correspondence_Threads WITH(UPDLOCK,HOLDLOCK) WHERE ID=@ThreadID AND ISNULL(IsDeleted,0)=0 AND @Actor IN(SenderID,ReceiverID);
 IF @Sender IS NULL BEGIN ROLLBACK;THROW 51400,N'المحادثة غير متاحة لك.',1;END;
 IF @Closed IS NOT NULL BEGIN ROLLBACK;THROW 51400,N'المحادثة منتهية؛ لا يمكن إضافة ردود أو إغلاقها مرة أخرى.',1;END;
 SET @Target=CASE WHEN @Actor=@Sender THEN @Receiver ELSE @Sender END;
  IF @Actor<>@Creator BEGIN ROLLBACK;THROW 51400,N'منشئ المحادثة فقط يستطيع إغلاقها.',1;END;
  IF NOT EXISTS(SELECT 1 FROM dbo.Correspondence_Thread_Messages WHERE ID=(SELECT MAX(ID) FROM dbo.Correspondence_Thread_Messages WHERE ThreadID=@ThreadID) AND SenderID<>@Creator AND ReceivedID=@Creator)
  BEGIN ROLLBACK;THROW 51400,N'لا يمكن الإنهاء قبل رد المستلم على آخر رسالة من المنشئ.',1;END;
  IF @Required=1 AND @IsCompleted IS NULL BEGIN ROLLBACK;THROW 51400,N'حدد هل تم الإنجاز أم لا.',1;END;
  IF dbo.Correspondence_Flags(@Actor)&64=0 OR (@ClosureKind='transfer' AND dbo.Correspondence_Flags(@Actor)&128=0)
   BEGIN ROLLBACK;THROW 51400,N'لا تملك صلاحية الإنهاء أو النقل.',1;END;
  IF @ClosureKind NOT IN('normal','transfer') OR @ClosureKind IS NULL
   BEGIN ROLLBACK;THROW 51400,N'سبب الإغلاق غير صحيح.',1;END;
  IF @ClosureKind='transfer' AND (@Required<>1 OR NULLIF(LTRIM(RTRIM(@CloseReason)),'') IS NULL)
   BEGIN ROLLBACK;THROW 51400,N'نقل المسؤولية خاص بالتكليف ويتطلب توضيح السبب.',1;END;
  UPDATE dbo.Correspondence_Threads SET ClosureReasonID=@ClosureReasonID,ClosureReasonName=@ClosureReasonName,ClosureKind=@ClosureKind,CloseReason=@CloseReason,CloseDate=@Now,Status=3,IsCompleted=CASE WHEN @Required=1 THEN @IsCompleted ELSE NULL END,ModifyUser=@Actor,ModifyDate=@Now WHERE ID=@ThreadID;
  DECLARE @Event varchar(20)=CASE WHEN @ClosureKind='transfer' THEN 'transfer' ELSE 'closed' END;EXEC dbo.Correspondence_PublishNotice @Actor,@ThreadID,@Event,NULL;
  COMMIT;RETURN;
END;
GO
CREATE OR ALTER PROCEDURE dbo.Correspondence_PublishNotice @Actor int,@ThreadID int,@EventType varchar(20),@MessageID int=NULL AS
BEGIN
 SET NOCOUNT ON;
 IF @@TRANCOUNT=0 THROW 51400,N'يلزم نشر الإشعار ضمن حركة المراسلة.',1;
 IF @EventType='transfer' SET @EventType='closed';
 IF @EventType NOT IN ('created','reply','closed') RETURN;
 DECLARE @mask int=CASE @EventType WHEN 'created' THEN 1 WHEN 'reply' THEN 4 ELSE 16 END;
 INSERT dbo.Correspondence_Notifications(UserID,ThreadID,MessageID,SendDate,IsRead,EventType,ActorID)
 SELECT v.UserID,t.ID,@MessageID,GETUTCDATE(),0,@EventType,@Actor
 FROM dbo.Correspondence_Threads t JOIN dbo.UsersMembers dest ON dest.ID=t.ReceiverID
 LEFT JOIN dbo.Correspondence_Parties snap ON snap.ThreadID=t.ID AND snap.UserID=t.ReceiverID
 LEFT JOIN dbo.Correspondence_Policy p ON p.BrandID=ISNULL(snap.BrandID,dest.Brand_ID)
 CROSS APPLY(VALUES(t.SenderID,1),(t.ReceiverID,2))v(UserID,SideNo)
 WHERE t.ID=@ThreadID AND v.UserID<>@Actor AND (ISNULL(TRY_CONVERT(int,JSON_VALUE(p.Config,'$.notices')),1022)&(@mask*v.SideNo))<>0;
END;
GO
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.Correspondence_Notifications') AND name='IX_CorrNoticeEvent')
 CREATE INDEX IX_CorrNoticeEvent ON dbo.Correspondence_Notifications(UserID,ThreadID,EventType);
GO
CREATE OR ALTER PROCEDURE dbo.Correspondence_PortalNotices @Actor int AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND IsActive=1 AND ISNULL(IsDeleted,0)=0) THROW 51400,N'سجّل الدخول بحساب فعال.',1;
 DECLARE @now datetime=GETUTCDATE();
 INSERT dbo.Correspondence_Notifications(UserID,ThreadID,SendDate,IsRead,EventType)
 SELECT @Actor,t.ID,@now,0,v.EventName
 FROM dbo.Correspondence_Threads t JOIN dbo.UsersMembers dest ON dest.ID=t.ReceiverID
 LEFT JOIN dbo.Correspondence_Parties snap ON snap.ThreadID=t.ID AND snap.UserID=t.ReceiverID
 LEFT JOIN dbo.Correspondence_Policy p ON p.BrandID=ISNULL(snap.BrandID,dest.Brand_ID)
 CROSS APPLY(SELECT CASE WHEN t.DueDate<=@now THEN 'overdue' ELSE 'soon' END EventName,CASE WHEN t.DueDate<=@now THEN 256 ELSE 64 END * CASE WHEN t.SenderID=@Actor THEN 1 ELSE 2 END MaskValue)v
 WHERE @Actor IN(t.SenderID,t.ReceiverID) AND t.CloseDate IS NULL AND t.ArchivedAt IS NULL AND ISNULL(t.IsDeleted,0)=0 AND t.RequiresCompletion=1
 AND t.DueDate<=DATEADD(hour,24,@now) AND (ISNULL(TRY_CONVERT(int,JSON_VALUE(p.Config,'$.notices')),1022)&v.MaskValue)<>0
 AND NOT EXISTS(SELECT 1 FROM dbo.Correspondence_Notifications n WITH(UPDLOCK,HOLDLOCK) WHERE n.UserID=@Actor AND n.ThreadID=t.ID AND n.EventType=v.EventName);
 SELECT TOP(100) t.ID,t.Title,n.ID NoticeID,n.EventType,n.SendDate,n.ActorID,ISNULL(u.FullName_Ar,N'النظام') ActorName FROM dbo.Correspondence_Notifications n JOIN dbo.Correspondence_Threads t ON t.ID=n.ThreadID LEFT JOIN dbo.UsersMembers u ON u.ID=n.ActorID
 WHERE n.UserID=@Actor AND ISNULL(n.IsRead,0)=0 AND ISNULL(t.IsDeleted,0)=0 AND @Actor IN(t.SenderID,t.ReceiverID)
 AND (n.EventType IN('created','reply','closed') AND n.ActorID<>@Actor OR n.EventType IN('soon','overdue') AND t.CloseDate IS NULL AND t.ArchivedAt IS NULL AND (n.EventType='overdue' OR t.DueDate>@now)) ORDER BY n.ID DESC;
END;
GO
COMMIT;
