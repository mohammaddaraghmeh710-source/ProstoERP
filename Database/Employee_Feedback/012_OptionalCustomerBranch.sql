-- Run after the branded feedback workspace in a transaction.
SET XACT_ABORT ON;
IF @@TRANCOUNT=0 THROW 51910,N'Run the optional customer branch migration in a transaction.',1;
IF EXISTS(SELECT 1 FROM sys.check_constraints WHERE name='CK_EF_Request_ApplicantSource')
 ALTER TABLE dbo.Employee_Feedback_Requests DROP CONSTRAINT CK_EF_Request_ApplicantSource;
ALTER TABLE dbo.Employee_Feedback_Requests WITH CHECK ADD CONSTRAINT CK_EF_Request_ApplicantSource
 CHECK((SourceType=1 AND EmployeeID IS NOT NULL) OR
 (SourceType=2 AND EmployeeID IS NULL AND ApplicantEmployeeNumber IS NULL AND Brand_ID IS NOT NULL
 AND NULLIF(LTRIM(RTRIM(ApplicantName)),N'') IS NOT NULL
 AND NULLIF(LTRIM(RTRIM(ApplicantMobile)),N'') IS NOT NULL));
GO
ALTER PROCEDURE dbo.Insert_Customer_Feedback_Request
 @Type int,@Topic int,@Brand int,@Branch int,@Name nvarchar(200),@Mobile nvarchar(30),@Email nvarchar(254)=NULL,
 @Title nvarchar(300),@Details nvarchar(max),@Disclose bit,@Files xml,@CreatedID int=NULL OUTPUT,@ReturnResult bit=1
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 SET @Branch=NULLIF(@Branch,0);
 IF NULLIF(LTRIM(RTRIM(@Name)),N'') IS NULL OR NULLIF(LTRIM(RTRIM(@Mobile)),N'') IS NULL
 OR NULLIF(LTRIM(RTRIM(@Title)),N'') IS NULL OR NULLIF(LTRIM(RTRIM(@Details)),N'') IS NULL
 OR LEN(@Details)>10000 OR @Disclose IS NULL OR @Files IS NULL OR @Files.value('count(/files/file)','int')>5
 THROW 51500,N'أدخل اسم الزبون ورقم التواصل والعنوان والتفاصيل بشكل صحيح.',1;
 BEGIN TRY
 BEGIN TRANSACTION;
 IF NOT EXISTS(SELECT 1 FROM dbo.Brands WITH(HOLDLOCK) WHERE ID=@Brand AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
 THROW 51500,N'اختر علامة تجارية فعالة.',1;
 IF @Branch IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.Branches WITH(HOLDLOCK) WHERE ID=@Branch AND BrandID=@Brand AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
 THROW 51500,N'اختر فرعًا فعالًا يتبع العلامة التجارية المحددة.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.Employee_Feedback_Types WITH(HOLDLOCK) WHERE ID=@Type AND IsActive=1 AND IsDeleted=0)
 OR NOT EXISTS(SELECT 1 FROM dbo.Employee_Feedback_Topics WITH(HOLDLOCK) WHERE ID=@Topic AND Type=@Type AND Brand_ID=@Brand AND IsActive=1 AND IsDeleted=0)
 THROW 51500,N'اختر نوعًا وموضوعًا فعالين يطابقان العلامة التجارية.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.Employee_Feedback_TypeBrands WITH(HOLDLOCK) WHERE TypeID=@Type AND BrandID=@Brand)
  THROW 51500,N'نوع الطلب غير متاح لهذه العلامة التجارية.',1;
 DECLARE @Targets TABLE(ID int PRIMARY KEY);
 INSERT @Targets SELECT u.ID FROM dbo.UsersMembers u WITH(HOLDLOCK) JOIN dbo.Users_Types t ON t.ID=u.Type
 WHERE u.Type=1 AND u.IsActive=1 AND ISNULL(u.IsDeleted,0)=0 AND t.IsActive=1 AND ISNULL(t.IsDeleted,0)=0;
 IF NOT EXISTS(SELECT 1 FROM @Targets) THROW 51500,N'لا يوجد مدير نظام متاح لاستلام الطلب.',1;
 DECLARE @Now datetime=GETUTCDATE(),@Group uniqueidentifier=NEWID(),@ID int;
 INSERT dbo.Employee_Feedback_Requests(EmployeeID,SourceType,Type,Topic_ID,Brand_ID,Branch_ID,Topic_Title_Ar,Topic_Title_En,
 Title,Details,DiscloseIdentity,RequestedRecipientType,AddedDate,Brand_Title_Ar,Brand_Title_En,Branch_Title_Ar,Branch_Title_En,
 ApplicantName,ApplicantMobile,ApplicantEmail,ApplicantDataCapturedAt,ApplicantDataIsBackfilled)
 SELECT NULL,2,@Type,@Topic,@Brand,@Branch,t.Title_Ar,t.Title_En,LTRIM(RTRIM(@Title)),@Details,@Disclose,1,@Now,
 b.Title_Ar,b.Title_En,br.Title_Ar,br.Title_En,LTRIM(RTRIM(@Name)),LTRIM(RTRIM(@Mobile)),NULLIF(LTRIM(RTRIM(@Email)),N''),@Now,0
 FROM dbo.Employee_Feedback_Topics t JOIN dbo.Brands b ON b.ID=@Brand LEFT JOIN dbo.Branches br ON br.ID=@Branch WHERE t.ID=@Topic;
 SET @ID=CONVERT(int,SCOPE_IDENTITY()); SET @CreatedID=@ID;
 INSERT dbo.Employee_Feedback_Workflow(Request_ID,SenderID,ReceiverID,Comment,ActionType,GroupID,AddedDate)
 SELECT @ID,NULL,ID,N'تم تقديم الطلب من قبل زبون.',1,@Group,@Now FROM @Targets;
 INSERT dbo.Employee_Feedback_Attachments(Request_ID,FileName,OriginalFileName,File_Type,FileSize,AddedDate)
 SELECT @ID,n.value('@name','nvarchar(260)'),n.value('@original','nvarchar(260)'),n.value('@type','nvarchar(10)'),n.value('@size','bigint'),@Now FROM @Files.nodes('/files/file') f(n);
 EXEC dbo.Feedback_PublishNotifications @RequestID=@ID,@GroupID=@Group;
 COMMIT; IF @ReturnResult=1 SELECT @ID ID;
 END TRY BEGIN CATCH IF @@TRANCOUNT>0 ROLLBACK; THROW; END CATCH;
END;
GO
ALTER PROCEDURE dbo.Customer_SubmitFeedback @AccountID int,@Stamp uniqueidentifier,@OperationID uniqueidentifier,@Type int,@Topic int,@Brand int,@Branch int,@Mobile nvarchar(30),@Title nvarchar(300),@Details nvarchar(max),@Files xml AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 SET @Branch=NULLIF(@Branch,0);
 IF @OperationID IS NULL THROW 51910,N'رقم الطلب مطلوب.',1;
 BEGIN TRY
 BEGIN TRAN;
 IF NOT EXISTS(SELECT 1 FROM dbo.Customer_Logins l WITH(HOLDLOCK) JOIN dbo.CRM_Accounts a WITH(HOLDLOCK) ON a.ID=l.AccountID WHERE a.ID=@AccountID AND l.SecurityStamp=@Stamp AND l.IsActive=1 AND a.Is_Active=1 AND a.Is_Deleted=0) THROW 51911,N'انتهت صلاحية الدخول.',1;
 DECLARE @ID int,@Name nvarchar(200),@Email nvarchar(254),@Lock int,@Group uniqueidentifier;
 DECLARE @Key nvarchar(255)=CONCAT('customer-feedback:',@AccountID,':',@OperationID);
 EXEC @Lock=sys.sp_getapplock @Resource=@Key,@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=15000;
 IF @Lock<0 THROW 51910,N'الطلب قيد المعالجة؛ أعد المحاولة.',1;
 SELECT @ID=RequestID FROM dbo.Customer_Portal_Feedback WHERE AccountID=@AccountID AND OperationID=@OperationID;
 IF @ID IS NOT NULL BEGIN COMMIT;SELECT @ID ID,CAST(1 AS bit) Replay;RETURN;END;
 IF NOT EXISTS(SELECT 1 FROM dbo.CRM_Account_Brands ab WITH(HOLDLOCK) JOIN dbo.Brands b WITH(HOLDLOCK) ON b.ID=ab.Brand_ID
  WHERE ab.Account_ID=@AccountID AND ab.Brand_ID=@Brand AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0)
  THROW 51910,N'اختر علامة تجارية فعالة مرتبطة بحسابك.',1;
 IF @Branch IS NOT NULL AND NOT EXISTS(
  SELECT 1 FROM dbo.CRM_Account_Branches x WITH(HOLDLOCK) JOIN dbo.Branches br WITH(HOLDLOCK) ON br.ID=x.Branch_ID AND br.BrandID=x.Brand_ID
  WHERE x.Account_ID=@AccountID AND x.Brand_ID=@Brand AND x.Branch_ID=@Branch AND br.IsActive=1 AND ISNULL(br.IsDeleted,0)=0)
  THROW 51910,N'اختر فرعًا فعالًا مرتبطًا بحسابك ضمن العلامة المحددة، أو اترك الفرع دون تحديد.',1;
 SELECT @Name=Name_AR,@Email=Email FROM dbo.CRM_Accounts WHERE ID=@AccountID;
 EXEC dbo.Insert_Customer_Feedback_Request @Type=@Type,@Topic=@Topic,@Brand=@Brand,@Branch=@Branch,@Name=@Name,@Mobile=@Mobile,@Email=@Email,@Title=@Title,@Details=@Details,@Disclose=1,@Files=@Files,@CreatedID=@ID OUTPUT,@ReturnResult=0;
 INSERT dbo.Customer_Portal_Feedback(RequestID,AccountID,OperationID) VALUES(@ID,@AccountID,@OperationID);
 INSERT dbo.Customer_Portal_Activity(AccountID,Action,Note,FeedbackTypeTitle) SELECT @AccountID,'feedback',CONCAT(N'تم تقديم ',Title_Ar,N' رقم ',@ID),Title_Ar FROM dbo.Employee_Feedback_Types WHERE ID=@Type;
 SELECT TOP(1) @Group=GroupID FROM dbo.Employee_Feedback_Workflow WHERE Request_ID=@ID ORDER BY ID DESC;
 IF OBJECT_ID('dbo.Feedback_PublishNotifications','P') IS NOT NULL EXEC dbo.Feedback_PublishNotifications @RequestID=@ID,@GroupID=@Group;
 COMMIT;SELECT @ID ID,CAST(0 AS bit) Replay;
 END TRY BEGIN CATCH IF @@TRANCOUNT>0 ROLLBACK;THROW;END CATCH;
END;
GO
