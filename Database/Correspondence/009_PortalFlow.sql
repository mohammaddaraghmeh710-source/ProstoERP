IF COL_LENGTH('dbo.Correspondence_Notifications','EventType') IS NULL ALTER TABLE dbo.Correspondence_Notifications ADD EventType varchar(20) NOT NULL CONSTRAINT DF_Correspondence_NoticeEvent DEFAULT('updated');
IF COL_LENGTH('dbo.Correspondence_Notifications','ActorID') IS NULL ALTER TABLE dbo.Correspondence_Notifications ADD ActorID int NULL;
GO
CREATE OR ALTER PROCEDURE dbo.Correspondence_PublishNotice @Actor int,@ThreadID int,@EventType varchar(20),@MessageID int=NULL AS
BEGIN
 SET NOCOUNT ON;
 IF @@TRANCOUNT=0 THROW 51400,N'يلزم نشر الإشعار ضمن حركة المراسلة.',1;
 IF @EventType NOT IN('created','reply','read','closed','transfer','archived') THROW 51400,N'حركة إشعار غير صالحة.',1;
 IF @EventType='transfer' SET @EventType='closed';
 IF @EventType NOT IN('created','closed') RETURN;
 INSERT dbo.Correspondence_Notifications(UserID,ThreadID,MessageID,SendDate,IsRead,EventType,ActorID)
 SELECT p.UserID,t.ID,@MessageID,GETUTCDATE(),0,@EventType,@Actor FROM dbo.Correspondence_Threads t CROSS APPLY(VALUES(t.SenderID),(t.ReceiverID))p(UserID) WHERE t.ID=@ThreadID AND (@EventType='closed' OR p.UserID=t.ReceiverID);
END;
GO

CREATE OR ALTER FUNCTION dbo.Correspondence_AllowedRecipients(@Actor int,@Brand int)
RETURNS TABLE AS RETURN
SELECT b.ID,b.FullName_Ar,b.User_Image,b.Type,b.Brand_ID,b.Branch_ID,b.Shif_ID
FROM dbo.UsersMembers a JOIN dbo.UsersMembers b ON a.ID<>b.ID
WHERE a.ID=@Actor AND a.IsActive=1 AND ISNULL(a.IsDeleted,0)=0
AND a.Type IN(1,2,3) AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0 AND b.Type<>1
AND (
 (a.Type=1 AND @Brand>0 AND b.Brand_ID=@Brand AND EXISTS(SELECT 1 FROM dbo.Brands br WHERE br.ID=@Brand AND ISNULL(br.IsDeleted,0)=0 AND ISNULL(br.IsActive,1)=1))
 OR (a.Type=2 AND ((b.Type IN(3,4) AND b.Branch_ID=a.Branch_ID) OR (b.Type=2 AND b.Brand_ID=a.Brand_ID)))
 OR (a.Type=3 AND b.Branch_ID=a.Branch_ID AND (b.Type=2 OR (b.Type=4 AND b.Shif_ID=a.Shif_ID)))
);

GO

CREATE OR ALTER PROCEDURE dbo.Correspondence_Detail @Actor int,@ThreadID int,@Supervisory bit=0
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.Correspondence_Access(@Actor) WHERE ID=@ThreadID AND (@Supervisory=0 OR IsAdmin=1))
  THROW 51400,N'المحادثة غير متاحة لك.',1;
 SELECT o.*,a.IsParticipant,a.IsAdmin,
 CAST(CASE WHEN a.IsParticipant=1 AND @Supervisory=0 AND o.CloseDate IS NULL AND o.ArchivedAt IS NULL THEN 1 ELSE 0 END AS bit) CanReply,
 CAST(CASE WHEN o.CreatedBy=@Actor AND @Supervisory=0 AND o.CloseDate IS NULL AND o.ArchivedAt IS NULL AND EXISTS(SELECT 1 FROM dbo.Correspondence_Thread_Messages lastMessage WHERE lastMessage.ID=(SELECT MAX(ID) FROM dbo.Correspondence_Thread_Messages WHERE ThreadID=o.ID) AND lastMessage.SenderID<>o.CreatedBy AND lastMessage.ReceivedID=o.CreatedBy) THEN 1 ELSE 0 END AS bit) CanClose,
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
  IF @Type NOT IN(1,2,3) THROW 51400,N'يمكنك الرد على المحادثات الواردة فقط.',1;
  IF NULLIF(LTRIM(RTRIM(@Title)),'') IS NULL THROW 51400,N'أدخل عنوان المحادثة.',1;
  IF NULLIF(LTRIM(RTRIM(@Body)),'') IS NULL AND ISNULL(@Files.exist('/files/file'),0)=0 THROW 51400,N'أدخل الرسالة الأولى أو أرفق ملفًا.',1;
  IF @Type=4 AND (@RequiresCompletion=1 OR @DueDate IS NOT NULL) THROW 51400,N'تحديد الإنجاز والموعد متاح للمدير فقط.',1;
  IF @DueDate IS NOT NULL AND @DueDate<=@Now THROW 51400,N'يجب أن يكون الموعد المحدد في المستقبل.',1;
  DECLARE @Targets TABLE(ID int PRIMARY KEY);
  INSERT @Targets SELECT DISTINCT x.n.value('@id','int') FROM @Recipients.nodes('/items/item') x(n);
  DECLARE @Count int=(SELECT COUNT(*) FROM @Targets),@Batch uniqueidentifier=NULL;
  IF @Count=0 OR (@Type=4 AND @Count<>1) THROW 51400,N'اختر المستلم المناسب.',1;
  IF @Count>1 SET @Batch=NEWID();

  BEGIN TRANSACTION;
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
  IF @ClosureKind NOT IN('normal','transfer') OR @ClosureKind IS NULL
   BEGIN ROLLBACK;THROW 51400,N'سبب الإغلاق غير صحيح.',1;END;
  IF @ClosureKind='transfer' AND (@Required<>1 OR NULLIF(LTRIM(RTRIM(@CloseReason)),'') IS NULL)
   BEGIN ROLLBACK;THROW 51400,N'نقل المسؤولية خاص بالتكليف ويتطلب توضيح السبب.',1;END;
  UPDATE dbo.Correspondence_Threads SET ClosureReasonID=@ClosureReasonID,ClosureReasonName=@ClosureReasonName,ClosureKind=@ClosureKind,CloseReason=@CloseReason,CloseDate=@Now,Status=3,IsCompleted=CASE WHEN @Required=1 THEN @IsCompleted ELSE NULL END,ModifyUser=@Actor,ModifyDate=@Now WHERE ID=@ThreadID;
  DECLARE @Event varchar(20)=CASE WHEN @ClosureKind='transfer' THEN 'transfer' ELSE 'closed' END;EXEC dbo.Correspondence_PublishNotice @Actor,@ThreadID,@Event,NULL;
  COMMIT;RETURN;
END;

GO

CREATE OR ALTER PROCEDURE dbo.Update_Correspondence_Messages_Read
 @Actor int,@ThreadID int,@MessageIDs xml
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @Type int,@Now datetime=GETUTCDATE(),@Sender int,@Receiver int,@Creator int,@Closed datetime,@Required bit,@Message int,@Target int;
 SELECT @Type=Type FROM dbo.UsersMembers WHERE ID=@Actor AND IsActive=1 AND ISNULL(IsDeleted,0)=0;
 IF @Type IS NULL THROW 51400,N'الحساب غير متاح لاستخدام المراسلات.',1;
 BEGIN TRANSACTION;
 SELECT @Sender=SenderID,@Receiver=ReceiverID,@Creator=CreatedBy,@Closed=CloseDate,@Required=RequiresCompletion
 FROM dbo.Correspondence_Threads WITH(UPDLOCK,HOLDLOCK) WHERE ID=@ThreadID AND ISNULL(IsDeleted,0)=0 AND @Actor IN(SenderID,ReceiverID);
 IF @Sender IS NULL BEGIN ROLLBACK;THROW 51400,N'المحادثة غير متاحة لك.',1;END;
  UPDATE dbo.Correspondence_Thread_Messages SET IsRead=1,ReadDate=ISNULL(ReadDate,@Now)
   WHERE ThreadID=@ThreadID AND ReceivedID=@Actor AND ISNULL(IsRead,0)=0
   AND ID IN(SELECT x.n.value('@id','int') FROM @MessageIDs.nodes('/items/item') x(n));
  IF @@ROWCOUNT>0 EXEC dbo.Correspondence_PublishNotice @Actor,@ThreadID,'read',NULL;
  -- Bell acknowledgement is separate and never generates another notification.
  COMMIT;RETURN;
END;

GO

CREATE OR ALTER PROCEDURE dbo.Correspondence_Archive @Actor int,@ThreadID int,@Reason nvarchar(1000)
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 IF NULLIF(LTRIM(RTRIM(@Reason)),'') IS NULL THROW 51400,N'سبب الأرشفة الإدارية مطلوب.',1;
 BEGIN TRAN;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WITH(UPDLOCK,HOLDLOCK) WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  BEGIN ROLLBACK;THROW 51400,N'الأرشفة متاحة لمدير النظام فقط.',1;END;
 DECLARE @Creator int;
 SELECT @Creator=CreatedBy FROM dbo.Correspondence_Threads WITH(UPDLOCK,HOLDLOCK)
 WHERE ID=@ThreadID AND CloseDate IS NULL AND ArchivedAt IS NULL AND ISNULL(IsDeleted,0)=0;
 IF @Creator IS NULL OR EXISTS(SELECT 1 FROM dbo.UsersMembers WITH(UPDLOCK,HOLDLOCK) WHERE ID=@Creator AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  BEGIN ROLLBACK;THROW 51400,N'الأرشفة متاحة للمراسلة المفتوحة إذا كان حساب منشئها معطلاً فقط.',1;END;
 UPDATE dbo.Correspondence_Threads SET ArchivedAt=GETUTCDATE(),ArchivedBy=@Actor,ArchiveReason=@Reason,IsCompleted=NULL,ModifyUser=@Actor,ModifyDate=GETUTCDATE() WHERE ID=@ThreadID;
 INSERT dbo.Correspondence_Audit(ThreadID,ActorID,ActorName,Action,EventID,Note)
 SELECT @ThreadID,ID,FullName_Ar,'archive',NEWID(),@Reason FROM dbo.UsersMembers WHERE ID=@Actor;
 EXEC dbo.Correspondence_PublishNotice @Actor,@ThreadID,'archived',NULL;
 COMMIT;
END;

GO
CREATE OR ALTER PROCEDURE dbo.Correspondence_PortalNotices @Actor int AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND IsActive=1 AND ISNULL(IsDeleted,0)=0) THROW 51400,N'سجّل الدخول بحساب فعال.',1;
 SELECT TOP(100) t.ID,t.Title,n.ID NoticeID,n.EventType,n.SendDate,n.ActorID,u.FullName_Ar ActorName FROM dbo.Correspondence_Notifications n JOIN dbo.Correspondence_Threads t ON t.ID=n.ThreadID LEFT JOIN dbo.UsersMembers u ON u.ID=n.ActorID
 WHERE n.UserID=@Actor AND ISNULL(n.IsRead,0)=0 AND ISNULL(t.IsDeleted,0)=0 AND @Actor IN(t.SenderID,t.ReceiverID) AND (n.EventType='closed' OR (n.EventType='created' AND n.UserID=t.ReceiverID)) ORDER BY n.ID DESC;
END;
GO
CREATE OR ALTER PROCEDURE dbo.Correspondence_ReadNotice @Actor int,@NoticeID int AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND IsActive=1 AND ISNULL(IsDeleted,0)=0) THROW 51400,N'سجّل الدخول بحساب فعال.',1;
 UPDATE n SET IsRead=1,ReadDate=ISNULL(ReadDate,GETUTCDATE()) FROM dbo.Correspondence_Notifications n JOIN dbo.Correspondence_Threads t ON t.ID=n.ThreadID WHERE n.ID=@NoticeID AND n.UserID=@Actor AND @Actor IN(t.SenderID,t.ReceiverID) AND ISNULL(t.IsDeleted,0)=0;
END;
GO
CREATE OR ALTER PROCEDURE dbo.Correspondence_AttachmentAccess @Actor int,@FileName nvarchar(255) AS
BEGIN
 SET NOCOUNT ON;
 SELECT TOP(1) f.FileName FROM dbo.Correspondence_Message_Attachments f JOIN dbo.Correspondence_Thread_Messages m ON m.ID=f.MessageID JOIN dbo.Correspondence_Access(@Actor) a ON a.ID=m.ThreadID WHERE f.FileName=@FileName;
END;
GO
