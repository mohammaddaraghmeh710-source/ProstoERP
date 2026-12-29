-- Apply after the feedback workspace and customer workspace migrations.
-- Existing brand assignments are inferred from topics and requests only when the table is created.
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID('dbo.Employee_Feedback_TypeBrands','U') IS NULL
BEGIN
 CREATE TABLE dbo.Employee_Feedback_TypeBrands(
  TypeID int NOT NULL REFERENCES dbo.Employee_Feedback_Types(ID),
  BrandID int NOT NULL REFERENCES dbo.Brands(ID),
  CONSTRAINT PK_EF_TypeBrands PRIMARY KEY (TypeID,BrandID));
 INSERT dbo.Employee_Feedback_TypeBrands(TypeID,BrandID)
 SELECT linked.Type,linked.Brand_ID FROM (
  SELECT Type,Brand_ID FROM dbo.Employee_Feedback_Topics
  UNION SELECT Type,Brand_ID FROM dbo.Employee_Feedback_Requests
 ) linked
 JOIN dbo.Employee_Feedback_Types t ON t.ID=linked.Type
 JOIN dbo.Brands b ON b.ID=linked.Brand_ID;
 CREATE INDEX IX_EF_TypeBrands_Brand ON dbo.Employee_Feedback_TypeBrands(BrandID,TypeID);
END;
IF COL_LENGTH('dbo.Employee_Feedback_Workflow','PublicReply') IS NULL
 ALTER TABLE dbo.Employee_Feedback_Workflow ADD PublicReply nvarchar(max) NULL;
IF COL_LENGTH('dbo.Employee_Feedback_Attachments','OwnerVisible') IS NULL
 ALTER TABLE dbo.Employee_Feedback_Attachments ADD OwnerVisible bit NOT NULL CONSTRAINT DF_EF_Attachments_OwnerVisible DEFAULT(0);
GO

ALTER PROCEDURE dbo.Select_Employee_Feedback_Types @Actor int,@Mode int=0 AS
BEGIN
 SET NOCOUNT ON;
 IF @Mode NOT IN(0,1,2) OR NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND IsActive=1 AND ISNULL(IsDeleted,0)=0 AND (@Mode<>1 OR Type=1)) THROW 51500,N'غير مسموح بإدارة أنواع الطلبات.',1;
 DECLARE @Brand int=(SELECT Brand_ID FROM dbo.UsersMembers WHERE ID=@Actor);
 SELECT k.ID,k.Title_Ar,k.Title_En,k.Item_Order,k.IsActive,k.IsDeleted,k.RowVersion,
 CASE WHEN @Mode=1 THEN (SELECT STRING_AGG(CONVERT(nvarchar(max),b.Title_Ar),N'، ') FROM dbo.Employee_Feedback_TypeBrands x JOIN dbo.Brands b ON b.ID=x.BrandID WHERE x.TypeID=k.ID) END BrandNames,
 CASE WHEN @Mode=1 THEN (SELECT STRING_AGG(CONVERT(varchar(max),x.BrandID),',') FROM dbo.Employee_Feedback_TypeBrands x WHERE x.TypeID=k.ID) END BrandIDs
 FROM dbo.Employee_Feedback_Types k
 WHERE (@Mode=2 OR k.IsDeleted=0) AND (@Mode<>0 OR (k.IsActive=1 AND EXISTS(
  SELECT 1 FROM dbo.Employee_Feedback_TypeBrands x JOIN dbo.Brands b ON b.ID=x.BrandID AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0
  JOIN dbo.Employee_Feedback_Topics t ON t.Type=x.TypeID AND t.Brand_ID=x.BrandID AND t.IsActive=1 AND t.IsDeleted=0
  WHERE x.TypeID=k.ID AND (@Brand IS NULL OR @Brand=x.BrandID))))
 ORDER BY k.Item_Order,k.ID;
END;
GO

ALTER PROCEDURE dbo.Save_Employee_Feedback_Type @Actor int,@ID int,@TitleAr nvarchar(200),@TitleEn nvarchar(200),@Order int,@Active bit,@Version binary(8)=NULL,@Brands xml=NULL AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0) THROW 51500,N'غير مسموح بإدارة أنواع الطلبات.',1;
 IF NULLIF(LTRIM(RTRIM(@TitleAr)),N'') IS NULL OR NULLIF(LTRIM(RTRIM(@TitleEn)),N'') IS NULL OR @Order<0 OR @Order IS NULL OR @Active IS NULL THROW 51500,N'أدخل اسم النوع بالعربية والإنجليزية وترتيب عرض صحيحًا.',1;
 DECLARE @Selected table(BrandID int PRIMARY KEY);
 INSERT @Selected SELECT DISTINCT x.value('@id','int') FROM @Brands.nodes('/brands/brand') ids(x);
 IF NOT EXISTS(SELECT 1 FROM @Selected) THROW 51500,N'اختر علامة تجارية واحدة على الأقل.',1;
 BEGIN TRY
 BEGIN TRANSACTION;
 IF EXISTS(SELECT 1 FROM @Selected s WHERE NOT EXISTS(SELECT 1 FROM dbo.Brands b WITH(HOLDLOCK) WHERE b.ID=s.BrandID AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0)
        AND NOT EXISTS(SELECT 1 FROM dbo.Employee_Feedback_TypeBrands x WHERE x.TypeID=@ID AND x.BrandID=s.BrandID))
  THROW 51500,N'إحدى العلامات التجارية المختارة غير متاحة.',1;
 IF EXISTS(SELECT 1 FROM dbo.Employee_Feedback_Topics t WITH(HOLDLOCK) WHERE t.Type=@ID AND t.IsActive=1 AND t.IsDeleted=0
           AND NOT EXISTS(SELECT 1 FROM @Selected s WHERE s.BrandID=t.Brand_ID))
  THROW 51500,N'عطّل المواضيع الفعّالة للعلامة قبل إزالتها من النوع.',1;
 IF EXISTS(SELECT 1 FROM dbo.Employee_Feedback_Types WITH(UPDLOCK,HOLDLOCK) WHERE IsDeleted=0 AND ID<>@ID AND (Title_Ar=LTRIM(RTRIM(@TitleAr)) OR Title_En=LTRIM(RTRIM(@TitleEn)))) THROW 51500,N'اسم النوع مستخدم بالفعل.',1;
 IF @ID=0 BEGIN
 INSERT dbo.Employee_Feedback_Types(Title_Ar,Title_En,Item_Order,IsActive,AddedUser) VALUES(LTRIM(RTRIM(@TitleAr)),LTRIM(RTRIM(@TitleEn)),@Order,@Active,@Actor);
 SET @ID=CONVERT(int,SCOPE_IDENTITY());
 END ELSE BEGIN
 IF NOT EXISTS(SELECT 1 FROM dbo.Employee_Feedback_Types WITH(UPDLOCK,HOLDLOCK) WHERE ID=@ID AND IsDeleted=0 AND RowVersion=@Version) THROW 51500,N'النوع غير متاح أو تم تعديله؛ أعد تحميل الصفحة.',1;
 UPDATE dbo.Employee_Feedback_Types SET Title_Ar=LTRIM(RTRIM(@TitleAr)),Title_En=LTRIM(RTRIM(@TitleEn)),Item_Order=@Order,IsActive=@Active,ModifyUser=@Actor,ModifyDate=GETUTCDATE() WHERE ID=@ID;
 END;
 DELETE x FROM dbo.Employee_Feedback_TypeBrands x WHERE x.TypeID=@ID AND NOT EXISTS(SELECT 1 FROM @Selected s WHERE s.BrandID=x.BrandID);
 INSERT dbo.Employee_Feedback_TypeBrands(TypeID,BrandID)
 SELECT @ID,s.BrandID FROM @Selected s WHERE NOT EXISTS(SELECT 1 FROM dbo.Employee_Feedback_TypeBrands x WHERE x.TypeID=@ID AND x.BrandID=s.BrandID);
 COMMIT;
 SELECT @ID ID;
 END TRY BEGIN CATCH IF @@TRANCOUNT>0 ROLLBACK; THROW; END CATCH;
END;
GO

ALTER PROCEDURE dbo.Save_Employee_Feedback_Topic
 @Actor int,@ID int,@Type int,@Brand int,@TitleAr nvarchar(200),@TitleEn nvarchar(200),@Order int,@Active bit
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0) THROW 51500,N'لا تملك صلاحية إدارة المواضيع.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.Employee_Feedback_Types WHERE ID=@Type AND IsDeleted=0 AND (IsActive=1 OR (@ID>0 AND EXISTS(SELECT 1 FROM dbo.Employee_Feedback_Topics WHERE ID=@ID AND Type=@Type)))) OR NULLIF(LTRIM(RTRIM(@TitleAr)),N'') IS NULL OR NULLIF(LTRIM(RTRIM(@TitleEn)),N'') IS NULL THROW 51500,N'أدخل نوع الموضوع واسمه بالعربية والإنجليزية.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.Brands WHERE ID=@Brand AND IsActive=1 AND ISNULL(IsDeleted,0)=0) THROW 51500,N'اختر علامة تجارية فعالة.',1;
 BEGIN TRY
 BEGIN TRANSACTION;
 IF NOT EXISTS(SELECT 1 FROM dbo.Employee_Feedback_TypeBrands WITH(HOLDLOCK) WHERE TypeID=@Type AND BrandID=@Brand)
  THROW 51500,N'النوع غير مرتبط بالعلامة التجارية المختارة.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.Employee_Feedback_Types WITH(HOLDLOCK) WHERE ID=@Type AND IsDeleted=0 AND (IsActive=1 OR (@ID>0 AND EXISTS(SELECT 1 FROM dbo.Employee_Feedback_Topics WHERE ID=@ID AND Type=@Type)))) THROW 51500,N'نوع الموضوع غير متاح.',1;
 IF @ID=0 BEGIN
 INSERT dbo.Employee_Feedback_Topics(Type,Brand_ID,Title_Ar,Title_En,Item_Order,AddedUser,IsActive)
 VALUES(@Type,@Brand,@TitleAr,@TitleEn,@Order,@Actor,@Active); SET @ID=CONVERT(int,SCOPE_IDENTITY()); END
 ELSE BEGIN
 IF NOT EXISTS(SELECT 1 FROM dbo.Employee_Feedback_Topics WITH(UPDLOCK,HOLDLOCK) WHERE ID=@ID AND IsDeleted=0) THROW 51500,N'الموضوع غير موجود.',1;
 IF EXISTS(SELECT 1 FROM dbo.Employee_Feedback_Requests WHERE Topic_ID=@ID AND (Type<>@Type OR Brand_ID<>@Brand)) THROW 51500,N'لا يمكن تغيير نوع أو علامة موضوع مرتبط بطلبات. يمكنك تعطيله وإنشاء موضوع جديد.',1;
 UPDATE dbo.Employee_Feedback_Topics SET Type=@Type,Brand_ID=@Brand,Title_Ar=@TitleAr,Title_En=@TitleEn,Item_Order=@Order,IsActive=@Active,ModifyUser=@Actor,ModifyDate=GETUTCDATE() WHERE ID=@ID;
 END;
 COMMIT; SELECT @ID ID;
 END TRY BEGIN CATCH IF @@TRANCOUNT>0 ROLLBACK; THROW; END CATCH;
END;
GO

ALTER PROCEDURE dbo.Select_Employee_Feedback_Topics
 @Actor int,@ID int=0,@Type int=0,@Brand int=0,@Manage bit=0
AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @Role int,@EmployeeBrand int;
 SELECT @Role=Type,@EmployeeBrand=Brand_ID FROM dbo.UsersMembers WHERE ID=@Actor AND IsActive=1 AND ISNULL(IsDeleted,0)=0;
 IF @Role IS NULL OR (@Manage=1 AND @Role<>1) THROW 51500,N'لا تملك صلاحية إدارة المواضيع.',1;
 SELECT t.ID,t.Type,t.Brand_ID,t.Title_Ar,t.Title_En,t.Item_Order,t.IsActive,t.AddedDate,b.Title_Ar BrandName
 FROM dbo.Employee_Feedback_Topics t JOIN dbo.Brands b ON b.ID=t.Brand_ID
 WHERE (@Manage=1 OR EXISTS(SELECT 1 FROM dbo.Employee_Feedback_Types k WHERE k.ID=t.Type AND k.IsActive=1 AND k.IsDeleted=0)) AND t.IsDeleted=0 AND (@ID=0 OR t.ID=@ID) AND (@Type=0 OR t.Type=@Type)
 AND ((@Manage=1 AND (@Brand=0 OR t.Brand_ID=@Brand)) OR (@Manage=0 AND (t.Brand_ID=@EmployeeBrand OR (@EmployeeBrand IS NULL AND EXISTS(SELECT 1 FROM dbo.Employee_Feedback_Permissions WHERE UserTypeID=@Role AND CanSubmit=1))) AND t.IsActive=1 AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0 AND EXISTS(SELECT 1 FROM dbo.Employee_Feedback_TypeBrands x WHERE x.TypeID=t.Type AND x.BrandID=t.Brand_ID)))
 ORDER BY t.Item_Order,t.ID;
END;
GO

ALTER FUNCTION dbo.Employee_Feedback_Access(@Actor int,@Report bit)
RETURNS TABLE AS RETURN
 SELECT r.ID FROM dbo.Employee_Feedback_Requests r
 JOIN dbo.UsersMembers a ON a.ID=@Actor AND a.IsActive=1 AND ISNULL(a.IsDeleted,0)=0
 WHERE r.EmployeeID=@Actor OR a.Type=1
 OR EXISTS(SELECT 1 FROM dbo.Employee_Feedback_Workflow w WHERE w.Request_ID=r.ID AND w.ReceiverID=@Actor);
GO

ALTER PROCEDURE dbo.Select_Employee_Feedback_Requests
 @Actor int,@Mode int,@Search nvarchar(300),@Type int=0,@Status int=0,@Brand int=0,@Branch int=0,@Shift int=0,@From date=NULL,@To date=NULL,@Identity int=0,@Source int=0
AS
BEGIN
 SET NOCOUNT ON;
 IF @Mode NOT IN(0,1,2,3) OR NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND IsActive=1 AND ISNULL(IsDeleted,0)=0 AND (@Mode<>2 OR Type=1)) THROW 51500,N'لا تملك صلاحية الاطلاع على التقرير.',1;
 SELECT r.ID,r.Type,r.Title,r.Status,r.AddedDate,r.CloseDate,r.SourceType,
 CONVERT(nvarchar(max),CASE WHEN r.DiscloseIdentity=1 OR r.EmployeeID=@Actor THEN r.ApplicantName ELSE N'هوية غير معلنة' END) EmployeeName,
 CONVERT(nvarchar(max),r.Branch_Title_Ar) BranchName,
 CONVERT(nvarchar(max),r.Brand_Title_Ar) BrandName,
 CONVERT(nvarchar(50),ISNULL((SELECT Title_Ar FROM dbo.Users_Types WHERE ID=m.Type),N'—')) CurrentRecipient,
 CONVERT(int,(SELECT COUNT(*) FROM dbo.Employee_Feedback_Notifications n WHERE n.Request_ID=r.ID AND n.UserID=@Actor AND n.IsRead=0)) UnreadCount
 FROM dbo.Employee_Feedback_Requests r LEFT JOIN dbo.UsersMembers e ON e.ID=r.EmployeeID
 LEFT JOIN dbo.Branches b ON b.ID=e.Branch_ID LEFT JOIN dbo.Brands br ON br.ID=r.Brand_ID
 OUTER APPLY(SELECT TOP(1) w.ReceiverID FROM dbo.Employee_Feedback_Workflow w WHERE w.Request_ID=r.ID AND w.ActionType IN(1,2) ORDER BY w.ID DESC) lastw
 LEFT JOIN dbo.UsersMembers m ON m.ID=lastw.ReceiverID
 WHERE (@Mode=2 OR (@Mode=3 AND r.Status<>3 AND (r.EmployeeID IS NULL OR r.EmployeeID<>@Actor) AND (EXISTS(SELECT 1 FROM dbo.UsersMembers a JOIN dbo.Employee_Feedback_Permissions p ON p.UserTypeID=a.Type WHERE a.ID=@Actor AND a.Type=1 AND (p.CanTransfer=1 OR p.CanClose=1)) OR EXISTS(SELECT 1 FROM dbo.Employee_Feedback_Workflow w JOIN dbo.UsersMembers a ON a.ID=@Actor JOIN dbo.Employee_Feedback_Permissions p ON p.UserTypeID=a.Type WHERE w.Request_ID=r.ID AND w.ReceiverID=@Actor AND w.GroupID=(SELECT TOP(1) GroupID FROM dbo.Employee_Feedback_Workflow WHERE Request_ID=r.ID ORDER BY ID DESC) AND w.ActionType IN(1,2) AND (p.CanTransfer=1 OR p.CanClose=1)))) OR (@Mode=1 AND r.EmployeeID=@Actor) OR (@Mode=0 AND EXISTS(SELECT 1 FROM dbo.Employee_Feedback_Workflow w WHERE w.Request_ID=r.ID AND w.ReceiverID=@Actor AND w.ActionType IN(1,2))))
 AND (@Search=N'' OR CHARINDEX(@Search,r.Title)>0 OR CONVERT(nvarchar(20),r.ID)=@Search)
 AND (@Type=0 OR r.Type=@Type) AND (@Status=0 OR r.Status=@Status OR (@Status=4 AND r.Status<>3))
 AND (@Identity=0 OR r.DiscloseIdentity=CASE WHEN @Identity=1 THEN 1 ELSE 0 END)
 AND (@From IS NULL OR r.AddedDate>=@From) AND (@To IS NULL OR CONVERT(date,r.AddedDate)<=@To)
 AND (@Brand=0 OR r.Brand_ID=@Brand) AND (@Branch=0 OR r.Branch_ID=@Branch)
 AND (@Shift=0 OR ((r.DiscloseIdentity=1 OR r.EmployeeID=@Actor) AND r.Shift_ID=@Shift)) AND (@Source=0 OR r.SourceType=@Source);
END;
GO

ALTER PROCEDURE dbo.Select_Employee_Feedback_Request @Actor int,@ID int,@Report bit=0
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.Employee_Feedback_Access(@Actor,@Report) WHERE ID=@ID) THROW 51500,N'الطلب غير متاح لك.',1;
 SELECT r.ID,r.Type,r.Title,r.Details,r.Status,r.AddedDate,r.CloseDate,r.RowVersion,r.DiscloseIdentity,
 CONVERT(nvarchar(max),CASE WHEN r.DiscloseIdentity=1 OR r.EmployeeID=@Actor THEN r.ApplicantName ELSE N'هوية غير معلنة' END) EmployeeName,
 CONVERT(nvarchar(max),CASE WHEN r.DiscloseIdentity=1 OR r.EmployeeID=@Actor THEN r.Topic_Title_Ar ELSE N'موضوع غير معلن' END) TopicName,
 CONVERT(nvarchar(max),r.Branch_Title_Ar) BranchName,
 CONVERT(nvarchar(max),r.Brand_Title_Ar) BrandName,
 CONVERT(nvarchar(max),CASE WHEN r.DiscloseIdentity=1 OR r.EmployeeID=@Actor THEN r.Department_Title_Ar ELSE N'' END) DepartmentName,
 CONVERT(nvarchar(max),CASE WHEN r.DiscloseIdentity=1 OR r.EmployeeID=@Actor THEN r.JobTitle_Title_Ar ELSE N'' END) JobTitleName,
 CONVERT(nvarchar(max),CASE WHEN r.DiscloseIdentity=1 OR r.EmployeeID=@Actor THEN r.Shift_Title_Ar ELSE N'' END) ShiftName,
 CONVERT(bit,CASE WHEN @Report=0 AND r.Status<>3 AND (r.EmployeeID IS NULL OR r.EmployeeID<>@Actor) AND EXISTS(SELECT 1 FROM dbo.Employee_Feedback_Permissions p WHERE p.UserTypeID=a.Type AND (p.CanTransfer=1 OR p.CanClose=1))
 AND (a.Type=1 OR EXISTS(SELECT 1 FROM dbo.Employee_Feedback_Workflow w WHERE w.Request_ID=r.ID AND w.GroupID=lastw.GroupID AND w.ReceiverID=@Actor AND w.ActionType IN(1,2)))
  THEN 1 ELSE 0 END) CanAct,
 CONVERT(int,a.Type) ActorType
 FROM dbo.Employee_Feedback_Requests r LEFT JOIN dbo.UsersMembers e ON e.ID=r.EmployeeID JOIN dbo.UsersMembers a ON a.ID=@Actor
 LEFT JOIN dbo.Branches b ON b.ID=e.Branch_ID LEFT JOIN dbo.Brands br ON br.ID=r.Brand_ID LEFT JOIN dbo.Departments d ON d.ID=e.Department_ID LEFT JOIN dbo.JobTitles j ON j.ID=e.JobTitle_ID LEFT JOIN dbo.Shift s ON s.ID=e.Shif_ID
 OUTER APPLY(SELECT TOP(1) GroupID FROM dbo.Employee_Feedback_Workflow WHERE Request_ID=r.ID ORDER BY ID DESC) lastw
 WHERE r.ID=@ID;
END;
GO

ALTER PROCEDURE dbo.Feedback_PublishNotifications @RequestID int,@GroupID uniqueidentifier=NULL AS
BEGIN
 SET NOCOUNT ON;
 IF @@TRANCOUNT=0 THROW 51500,N'تسجيل الإشعارات يتطلب معاملة الطلب.',1;
 DECLARE @Employee int,@Action int,@Flow int,@FirstFlow int,@Previous uniqueidentifier,@Now datetime;
 SELECT @Employee=EmployeeID FROM dbo.Employee_Feedback_Requests WITH(UPDLOCK,HOLDLOCK) WHERE ID=@RequestID;
 IF @GroupID IS NULL SELECT TOP(1) @GroupID=GroupID FROM dbo.Employee_Feedback_Workflow WHERE Request_ID=@RequestID ORDER BY ID DESC;
 SELECT @Action=MAX(ActionType),@Flow=MIN(ID),@FirstFlow=MIN(ID),@Now=MIN(AddedDate) FROM dbo.Employee_Feedback_Workflow WHERE Request_ID=@RequestID AND GroupID=@GroupID;
 IF @Flow IS NULL THROW 51500,N'حدث الطلب غير موجود.',1;
 SELECT TOP(1) @Previous=GroupID FROM dbo.Employee_Feedback_Workflow WHERE Request_ID=@RequestID AND ID<@FirstFlow ORDER BY ID DESC;
 DECLARE @Recipients table(ID int PRIMARY KEY);
 INSERT @Recipients SELECT @Employee WHERE @Action IN(2,3) AND @Employee IS NOT NULL
 UNION SELECT ReceiverID FROM dbo.Employee_Feedback_Workflow WHERE Request_ID=@RequestID AND GroupID=@GroupID AND ReceiverID IS NOT NULL
 UNION SELECT ReceiverID FROM dbo.Employee_Feedback_Workflow WHERE @Action=3 AND Request_ID=@RequestID AND GroupID=@Previous AND ReceiverID IS NOT NULL;
 INSERT dbo.Employee_Feedback_Notifications(UserID,Request_ID,Action_ID,NotificationType,SendDate,WorkflowGroup)
 SELECT u.ID,@RequestID,CASE WHEN @Action=1 THEN NULL ELSE @Flow END,@Action,@Now,@GroupID FROM @Recipients x JOIN dbo.UsersMembers u ON u.ID=x.ID AND u.Type<>7 AND u.IsActive=1 AND ISNULL(u.IsDeleted,0)=0
 WHERE NOT EXISTS(SELECT 1 FROM dbo.Employee_Feedback_Notifications n WITH(UPDLOCK,HOLDLOCK) WHERE n.Request_ID=@RequestID AND n.WorkflowGroup=@GroupID AND n.UserID=u.ID);
 INSERT dbo.Customer_Feedback_Notifications(AccountID,RequestID,WorkflowGroup,NotificationType,SendDate)
 SELECT c.AccountID,@RequestID,@GroupID,@Action,@Now FROM dbo.Customer_Portal_Feedback c
 WHERE @Action IN(2,3) AND c.RequestID=@RequestID AND NOT EXISTS(SELECT 1 FROM dbo.Customer_Feedback_Notifications n WITH(UPDLOCK,HOLDLOCK) WHERE n.AccountID=c.AccountID AND n.RequestID=@RequestID AND n.WorkflowGroup=@GroupID);
END;
GO

ALTER PROCEDURE dbo.Insert_Employee_Feedback_Request
 @Actor int,@Type int,@Topic int,@Title nvarchar(300),@Details nvarchar(max),@Disclose bit,@Target int,@Files xml
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @Brand int,@ID int,@Now datetime=GETUTCDATE(),@Group uniqueidentifier=NEWID();
 SELECT @Brand=a.Brand_ID FROM dbo.UsersMembers a JOIN dbo.Employee_Feedback_Permissions p ON p.UserTypeID=a.Type WHERE a.ID=@Actor AND p.CanSubmit=1 AND a.IsActive=1 AND ISNULL(a.IsDeleted,0)=0;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers a JOIN dbo.Employee_Feedback_Permissions p ON p.UserTypeID=a.Type JOIN dbo.Employee_Feedback_AllowedRecipients rt ON rt.SenderUserTypeID=a.Type AND rt.RecipientUserTypeID=@Target JOIN dbo.Users_Types t ON t.ID=rt.RecipientUserTypeID AND t.IsActive=1 AND ISNULL(t.IsDeleted,0)=0 WHERE a.ID=@Actor AND p.CanSubmit=1 AND a.IsActive=1 AND ISNULL(a.IsDeleted,0)=0) THROW 51500,N'غير مسموح بتقديم الطلب إلى هذه الجهة.',1;
 IF @Brand IS NULL SELECT @Brand=Brand_ID FROM dbo.Employee_Feedback_Topics WHERE ID=@Topic;
 IF @Brand IS NULL OR @Disclose IS NULL THROW 51500,N'بيانات الموظف أو جهة الطلب غير صحيحة.',1;
 IF NULLIF(LTRIM(RTRIM(@Title)),N'') IS NULL OR NULLIF(LTRIM(RTRIM(REPLACE(REPLACE(REPLACE(@Details,CHAR(9),' '),CHAR(10),' '),CHAR(13),' '))),N'') IS NULL OR LEN(@Details)>10000 THROW 51500,N'أدخل العنوان والتفاصيل؛ الحد الأقصى للتفاصيل 10000 حرف.',1;
 IF @Files.value('count(/files/file)','int')>5 THROW 51500,N'الحد الأقصى خمسة مرفقات.',1;
 BEGIN TRY
 BEGIN TRANSACTION;
 IF NOT EXISTS(SELECT 1 FROM dbo.Employee_Feedback_Types WITH(HOLDLOCK) WHERE ID=@Type AND IsActive=1 AND IsDeleted=0) THROW 51500,N'نوع الطلب غير فعال.',1;
 SELECT @Brand=Brand_ID FROM dbo.UsersMembers WITH(HOLDLOCK) WHERE ID=@Actor;
 IF @Brand IS NULL SELECT @Brand=Brand_ID FROM dbo.Employee_Feedback_Topics WHERE ID=@Topic;
 IF NOT EXISTS(SELECT 1 FROM dbo.Employee_Feedback_Topics WITH(HOLDLOCK) WHERE ID=@Topic AND Type=@Type AND Brand_ID=@Brand AND IsActive=1 AND IsDeleted=0) THROW 51500,N'اختر موضوعًا فعالًا يطابق نوع الطلب وعلامتك التجارية.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.Employee_Feedback_TypeBrands WITH(HOLDLOCK) WHERE TypeID=@Type AND BrandID=@Brand)
  THROW 51500,N'نوع الطلب غير متاح لهذه العلامة التجارية.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.Brands WITH(HOLDLOCK) WHERE ID=@Brand AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51500,N'العلامة التجارية غير متاحة.',1;
 DECLARE @Targets TABLE(ID int PRIMARY KEY,Type int);
 INSERT @Targets SELECT ID,Type FROM dbo.Employee_Feedback_Targets(@Actor,@Target);
 IF NOT EXISTS(SELECT 1 FROM @Targets) THROW 51500,N'لا يوجد مدير متاح لاستلام الطلب.',1;
 INSERT dbo.Employee_Feedback_Requests(EmployeeID,Type,Topic_ID,Brand_ID,Topic_Title_Ar,Topic_Title_En,Title,Details,DiscloseIdentity,RequestedRecipientType,AddedDate)
 SELECT @Actor,@Type,ID,@Brand,Title_Ar,Title_En,@Title,@Details,@Disclose,@Target,@Now FROM dbo.Employee_Feedback_Topics WHERE ID=@Topic;
 SET @ID=CONVERT(int,SCOPE_IDENTITY());
 UPDATE r SET SourceType=1,Branch_ID=e.Branch_ID,Department_ID=e.Department_ID,JobTitle_ID=e.JobTitle_ID,Shift_ID=e.Shif_ID,
 Brand_Title_Ar=b.Title_Ar,Brand_Title_En=b.Title_En,Branch_Title_Ar=br.Title_Ar,Branch_Title_En=br.Title_En,
 Department_Title_Ar=d.Title_Ar,JobTitle_Title_Ar=j.Title_Ar,Shift_Title_Ar=s.Title_Ar,
 ApplicantName=e.FullName_Ar,ApplicantNameEn=e.Fullname_En,ApplicantEmployeeNumber=e.Employee_Number,
 ApplicantPhone=e.PhoneNumber,ApplicantMobile=e.MobileNumber,ApplicantEmail=e.Email,ApplicantDataCapturedAt=@Now,ApplicantDataIsBackfilled=0
 FROM dbo.Employee_Feedback_Requests r JOIN dbo.UsersMembers e ON e.ID=@Actor LEFT JOIN dbo.Brands b ON b.ID=r.Brand_ID
 LEFT JOIN dbo.Branches br ON br.ID=e.Branch_ID LEFT JOIN dbo.Departments d ON d.ID=e.Department_ID LEFT JOIN dbo.JobTitles j ON j.ID=e.JobTitle_ID LEFT JOIN dbo.Shift s ON s.ID=e.Shif_ID WHERE r.ID=@ID;
 INSERT dbo.Employee_Feedback_Workflow(Request_ID,SenderID,ReceiverID,Comment,ActionType,GroupID,AddedDate)
 SELECT @ID,@Actor,ID,CASE WHEN Type<>@Target THEN N'تقديم الطلب إلى مدير النظام لعدم وجود المدير المطلوب.' ELSE N'تم تقديم الطلب.' END,1,@Group,@Now FROM @Targets;
 INSERT dbo.Employee_Feedback_Attachments(Request_ID,FileName,OriginalFileName,File_Type,FileSize,AddedDate)
 SELECT @ID,n.value('@name','nvarchar(260)'),n.value('@original','nvarchar(260)'),n.value('@type','nvarchar(10)'),n.value('@size','bigint'),@Now FROM @Files.nodes('/files/file') f(n);
 EXEC dbo.Feedback_PublishNotifications @RequestID=@ID,@GroupID=@Group;
 COMMIT; SELECT @ID ID;
 END TRY BEGIN CATCH IF @@TRANCOUNT>0 ROLLBACK; THROW; END CATCH;
END;
GO

ALTER PROCEDURE dbo.Insert_Customer_Feedback_Request
 @Type int,@Topic int,@Brand int,@Branch int,@Name nvarchar(200),@Mobile nvarchar(30),@Email nvarchar(254)=NULL,
 @Title nvarchar(300),@Details nvarchar(max),@Disclose bit,@Files xml,@CreatedID int=NULL OUTPUT,@ReturnResult bit=1
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF NULLIF(LTRIM(RTRIM(@Name)),N'') IS NULL OR NULLIF(LTRIM(RTRIM(@Mobile)),N'') IS NULL
 OR NULLIF(LTRIM(RTRIM(@Title)),N'') IS NULL OR NULLIF(LTRIM(RTRIM(@Details)),N'') IS NULL
 OR LEN(@Details)>10000 OR @Disclose IS NULL OR @Files IS NULL OR @Files.value('count(/files/file)','int')>5
 THROW 51500,N'أدخل اسم الزبون ورقم التواصل والعنوان والتفاصيل بشكل صحيح.',1;
 BEGIN TRY
 BEGIN TRANSACTION;
 IF NOT EXISTS(SELECT 1 FROM dbo.Brands WITH(HOLDLOCK) WHERE ID=@Brand AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
 OR NOT EXISTS(SELECT 1 FROM dbo.Branches WITH(HOLDLOCK) WHERE ID=@Branch AND BrandID=@Brand AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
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
 FROM dbo.Employee_Feedback_Topics t JOIN dbo.Brands b ON b.ID=@Brand JOIN dbo.Branches br ON br.ID=@Branch WHERE t.ID=@Topic;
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

ALTER PROCEDURE dbo.Update_Employee_Feedback_Action
 @Actor int,@ID int,@Version binary(8),@Action int,@Comment nvarchar(max),@Files xml,@TargetType int=NULL,@PublicReply nvarchar(max)=NULL,@ShareFiles bit=0
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 SET @Comment=LTRIM(RTRIM(ISNULL(@Comment,N'')));
 SET @PublicReply=NULLIF(LTRIM(RTRIM(@PublicReply)),N'');
 IF @Action NOT IN(2,3) OR @Version IS NULL OR @ShareFiles IS NULL OR
 (NULLIF(LTRIM(RTRIM(REPLACE(REPLACE(REPLACE(@Comment,CHAR(9),' '),CHAR(10),' '),CHAR(13),' '))),N'') IS NULL AND
  NULLIF(LTRIM(RTRIM(REPLACE(REPLACE(REPLACE(@PublicReply,CHAR(9),' '),CHAR(10),' '),CHAR(13),' '))),N'') IS NULL)
 OR LEN(@Comment)>10000 OR LEN(@PublicReply)>10000
 THROW 51500,N'أدخل ملاحظة داخلية أو ردًا لصاحب الطلب، بحد أقصى 10000 حرف لكل حقل.',1;
 IF @Files.value('count(/files/file)','int')>5 THROW 51500,N'الحد الأقصى خمسة مرفقات.',1;
 BEGIN TRY
 BEGIN TRANSACTION;
 DECLARE @Employee int,@Status int,@Current binary(8),@Group uniqueidentifier,@Role int,@Brand int,@Branch int,@Shift int,@Target int,@Flow int,@Now datetime=GETUTCDATE();
 SELECT @Employee=EmployeeID,@Status=Status,@Current=RowVersion FROM dbo.Employee_Feedback_Requests WITH(UPDLOCK,HOLDLOCK) WHERE ID=@ID;
 IF @Current IS NULL OR @Status=3 OR @Current<>@Version THROW 51500,N'تم اتخاذ إجراء أو تحديث الطلب. أعد فتحه للاطلاع على آخر حالة.',1;
 SELECT @Role=Type,@Brand=Brand_ID,@Branch=Branch_ID,@Shift=Shif_ID FROM dbo.UsersMembers WHERE ID=@Actor AND IsActive=1 AND ISNULL(IsDeleted,0)=0;
 SELECT TOP(1) @Group=GroupID FROM dbo.Employee_Feedback_Workflow WHERE Request_ID=@ID ORDER BY ID DESC;
 IF @Role IS NULL OR NOT EXISTS(SELECT 1 FROM dbo.Employee_Feedback_Permissions WHERE UserTypeID=@Role AND ((@Action=2 AND CanTransfer=1) OR (@Action=3 AND CanClose=1))) OR @Actor=@Employee OR (@Role<>1 AND NOT EXISTS(SELECT 1 FROM dbo.Employee_Feedback_Workflow WHERE Request_ID=@ID AND GroupID=@Group AND ReceiverID=@Actor AND ActionType IN(1,2))) THROW 51500,N'لا تملك صلاحية اتخاذ إجراء على الطلب.',1;


 DECLARE @Targets TABLE(ID int NULL,Type int);
 IF @Action=2 BEGIN
 SET @Target=@TargetType;
 IF EXISTS(SELECT 1 FROM dbo.Employee_Feedback_Requests WHERE ID=@ID AND SourceType=2) AND ISNULL(@Target,0)<>1 THROW 51500,N'طلبات العملاء تُحوّل إلى مدير النظام فقط.',1;
 IF @Target IS NULL OR NOT EXISTS(SELECT 1 FROM dbo.Employee_Feedback_AllowedRecipients rt JOIN dbo.Users_Types t ON t.ID=rt.RecipientUserTypeID AND t.IsActive=1 AND ISNULL(t.IsDeleted,0)=0 WHERE SenderUserTypeID=@Role AND RecipientUserTypeID=@Target) THROW 51500,N'اختر نوع مستلم مسموحًا به للتحويل.',1;
 INSERT @Targets SELECT ID,Type FROM dbo.Employee_Feedback_RequestTargets(@ID,@Target,@Actor);
 IF NOT EXISTS(SELECT 1 FROM @Targets) THROW 51500,N'لا يوجد مدير متاح لاستلام التحويل.',1;
 IF EXISTS(SELECT 1 FROM @Targets WHERE Type<>@Target) SET @Comment=@Comment+NCHAR(10)+N'تم التوجيه إلى مدير النظام لعدم وجود المدير المطلوب.';
 END ELSE INSERT @Targets VALUES(@Employee,4);
 SET @Group=NEWID();
 INSERT dbo.Employee_Feedback_Workflow(Request_ID,SenderID,ReceiverID,Comment,ActionType,GroupID,AddedDate,PublicReply) SELECT @ID,@Actor,ID,@Comment,@Action,@Group,@Now,@PublicReply FROM @Targets;
 SELECT @Flow=MIN(ID) FROM dbo.Employee_Feedback_Workflow WHERE Request_ID=@ID AND GroupID=@Group;
 INSERT dbo.Employee_Feedback_Attachments(Request_ID,Workflow_ID,FileName,OriginalFileName,File_Type,FileSize,AddedDate,OwnerVisible)
 SELECT @ID,@Flow,n.value('@name','nvarchar(260)'),n.value('@original','nvarchar(260)'),n.value('@type','nvarchar(10)'),n.value('@size','bigint'),@Now,@ShareFiles FROM @Files.nodes('/files/file') f(n);
 UPDATE dbo.Employee_Feedback_Requests SET Status=CASE WHEN @Action=3 THEN 3 ELSE 2 END,CloseDate=CASE WHEN @Action=3 THEN @Now ELSE NULL END WHERE ID=@ID;
 EXEC dbo.Feedback_PublishNotifications @RequestID=@ID,@GroupID=@Group;
 COMMIT;
 END TRY BEGIN CATCH IF @@TRANCOUNT>0 ROLLBACK; THROW; END CATCH;
END;
GO

ALTER PROCEDURE dbo.Select_Employee_Feedback_Workflow @Actor int,@ID int,@Report bit=0
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.Employee_Feedback_Access(@Actor,@Report) WHERE ID=@ID) THROW 51500,N'الطلب غير متاح لك.',1;
 SELECT w.GroupID,w.ActionType,MIN(w.AddedDate) AddedDate,MAX(CASE WHEN r.EmployeeID=@Actor AND w.ActionType<>1 THEN w.PublicReply ELSE w.Comment END) Comment,
 MAX(CASE WHEN r.EmployeeID=@Actor THEN NULL ELSE w.PublicReply END) PublicReply,
 MAX(CONVERT(nvarchar(max),CASE WHEN (w.SenderID IS NULL OR w.SenderID=r.EmployeeID) AND r.DiscloseIdentity=0 AND (r.EmployeeID IS NULL OR @Actor<>r.EmployeeID) THEN N'هوية غير معلنة' WHEN r.EmployeeID=@Actor AND w.ActionType<>1 THEN N'الجهة المختصة' WHEN w.SenderID IS NULL THEN r.ApplicantName ELSE a.FullName_Ar END)) SenderName,
 STRING_AGG(CONVERT(nvarchar(max),CASE WHEN (w.ReceiverID IS NULL OR w.ReceiverID=r.EmployeeID) AND r.DiscloseIdentity=0 AND (r.EmployeeID IS NULL OR @Actor<>r.EmployeeID) THEN N'هوية غير معلنة' WHEN r.EmployeeID=@Actor AND w.ActionType<>1 THEN NULL WHEN w.ReceiverID IS NULL THEN r.ApplicantName ELSE b.FullName_Ar END),N'، ') ReceiverNames
 FROM dbo.Employee_Feedback_Workflow w JOIN dbo.Employee_Feedback_Requests r ON r.ID=w.Request_ID LEFT JOIN dbo.UsersMembers a ON a.ID=w.SenderID LEFT JOIN dbo.UsersMembers b ON b.ID=w.ReceiverID
 WHERE r.ID=@ID GROUP BY w.GroupID,w.ActionType ORDER BY MIN(w.ID);
END;
GO

ALTER PROCEDURE dbo.Select_Employee_Feedback_Attachments @Actor int,@ID int,@Report bit=0
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.Employee_Feedback_Access(@Actor,@Report) WHERE ID=@ID) THROW 51500,N'الطلب غير متاح لك.',1;
 SELECT a.ID,a.File_Type,a.FileSize,w.GroupID,a.OwnerVisible FROM dbo.Employee_Feedback_Attachments a LEFT JOIN dbo.Employee_Feedback_Workflow w ON w.ID=a.Workflow_ID JOIN dbo.Employee_Feedback_Requests r ON r.ID=a.Request_ID WHERE a.Request_ID=@ID AND (r.EmployeeID IS NULL OR r.EmployeeID<>@Actor OR a.Workflow_ID IS NULL OR a.OwnerVisible=1) ORDER BY a.ID;
END;
GO

ALTER PROCEDURE dbo.Select_Employee_Feedback_Download @Actor int,@File int,@Report bit=0
AS
BEGIN
 SET NOCOUNT ON;
 SELECT a.ID,a.FileName,a.File_Type FROM dbo.Employee_Feedback_Attachments a JOIN dbo.Employee_Feedback_Access(@Actor,@Report) x ON x.ID=a.Request_ID JOIN dbo.Employee_Feedback_Requests r ON r.ID=a.Request_ID WHERE a.ID=@File AND (r.EmployeeID IS NULL OR r.EmployeeID<>@Actor OR a.Workflow_ID IS NULL OR a.OwnerVisible=1);
END;
GO

ALTER PROCEDURE dbo.Customer_FeedbackOptions @AccountID int,@Stamp uniqueidentifier,@Section varchar(16),@Brand int=0,@Type int=0 AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.Customer_Logins l JOIN dbo.CRM_Accounts a ON a.ID=l.AccountID WHERE a.ID=@AccountID AND l.SecurityStamp=@Stamp AND l.IsActive=1 AND a.Is_Active=1 AND a.Is_Deleted=0) THROW 51911,N'انتهت صلاحية الدخول.',1;
 IF @Section='types' SELECT k.ID,k.Title_Ar Title FROM dbo.Employee_Feedback_Types k
 WHERE k.IsActive=1 AND k.IsDeleted=0 AND EXISTS(
  SELECT 1 FROM dbo.Employee_Feedback_TypeBrands x JOIN dbo.CRM_Account_Brands ab ON ab.Brand_ID=x.BrandID AND ab.Account_ID=@AccountID
  JOIN dbo.Brands b ON b.ID=x.BrandID AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0
  JOIN dbo.Employee_Feedback_Topics t ON t.Type=x.TypeID AND t.Brand_ID=x.BrandID AND t.IsActive=1 AND t.IsDeleted=0
  WHERE x.TypeID=k.ID AND (@Brand=0 OR x.BrandID=@Brand)) ORDER BY k.Item_Order,k.ID;
 IF @Section='brands' SELECT b.ID,b.Title_Ar Title FROM dbo.CRM_Account_Brands ab JOIN dbo.Brands b ON b.ID=ab.Brand_ID WHERE ab.Account_ID=@AccountID AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0 ORDER BY b.Title_Ar,b.ID;
 IF @Section IN('branches','allbranches') SELECT br.ID,br.Title_Ar Title,br.BrandID FROM dbo.CRM_Account_Branches x JOIN dbo.CRM_Account_Brands ab ON ab.Account_ID=x.Account_ID AND ab.Brand_ID=x.Brand_ID JOIN dbo.Branches br ON br.ID=x.Branch_ID AND br.BrandID=x.Brand_ID JOIN dbo.Brands b ON b.ID=br.BrandID WHERE x.Account_ID=@AccountID AND br.IsActive=1 AND ISNULL(br.IsDeleted,0)=0 AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0 AND (@Section='allbranches' OR br.BrandID=@Brand) ORDER BY br.Title_Ar,br.ID;
 IF @Section IN('topics','alltopics') SELECT t.ID,t.Title_Ar Title,t.Brand_ID BrandID,t.Type TypeID FROM dbo.Employee_Feedback_Topics t JOIN dbo.Employee_Feedback_Types k ON k.ID=t.Type AND k.IsActive=1 AND k.IsDeleted=0 JOIN dbo.Employee_Feedback_TypeBrands x ON x.TypeID=t.Type AND x.BrandID=t.Brand_ID JOIN dbo.CRM_Account_Brands ab ON ab.Brand_ID=t.Brand_ID AND ab.Account_ID=@AccountID JOIN dbo.Brands b ON b.ID=ab.Brand_ID AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0 WHERE t.IsActive=1 AND t.IsDeleted=0 AND (@Section='alltopics' OR (t.Brand_ID=@Brand AND t.Type=@Type)) ORDER BY t.Item_Order,t.ID;
 IF @Section='recipients' SELECT u.ID,u.FullName_Ar Title FROM dbo.UsersMembers u JOIN dbo.Users_Types t ON t.ID=u.Type WHERE u.Type=1 AND u.IsActive=1 AND ISNULL(u.IsDeleted,0)=0 AND t.IsActive=1 AND ISNULL(t.IsDeleted,0)=0 ORDER BY u.FullName_Ar,u.ID;
 IF @Section='history' SELECT r.ID,r.Title,r.Status,r.Type,r.Brand_ID,r.Branch_ID,r.AddedDate,r.CloseDate,r.Brand_Title_Ar,r.Branch_Title_Ar,t.Title_Ar TypeName FROM dbo.Customer_Portal_Feedback c JOIN dbo.Employee_Feedback_Requests r ON r.ID=c.RequestID JOIN dbo.Employee_Feedback_Types t ON t.ID=r.Type WHERE c.AccountID=@AccountID ORDER BY r.ID DESC;
END;
GO

ALTER PROCEDURE dbo.Customer_FeedbackDetail @AccountID int,@Stamp uniqueidentifier,@ID int=0,@AttachmentID int=0,@Section varchar(16)='detail' AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.Customer_Logins l JOIN dbo.CRM_Accounts a ON a.ID=l.AccountID WHERE a.ID=@AccountID AND l.SecurityStamp=@Stamp AND l.IsActive=1 AND a.Is_Active=1 AND a.Is_Deleted=0) THROW 51911,N'انتهت صلاحية الدخول.',1;
 IF @AttachmentID>0 BEGIN SELECT f.ID,f.FileName,f.File_Type,f.FileSize FROM dbo.Employee_Feedback_Attachments f JOIN dbo.Customer_Portal_Feedback c ON c.RequestID=f.Request_ID WHERE c.AccountID=@AccountID AND f.ID=@AttachmentID AND (f.Workflow_ID IS NULL OR f.OwnerVisible=1);RETURN;END;
 IF NOT EXISTS(SELECT 1 FROM dbo.Customer_Portal_Feedback WHERE AccountID=@AccountID AND RequestID=@ID) THROW 51912,N'الطلب غير متاح.',1;
 IF @Section='attachments' BEGIN SELECT ID,File_Type,FileSize FROM dbo.Employee_Feedback_Attachments WHERE Request_ID=@ID AND Workflow_ID IS NULL ORDER BY ID;RETURN;END;
 IF @Section='actionfiles' BEGIN SELECT f.ID,f.File_Type,f.FileSize,w.GroupID FROM dbo.Employee_Feedback_Attachments f JOIN dbo.Employee_Feedback_Workflow w ON w.ID=f.Workflow_ID AND w.Request_ID=f.Request_ID WHERE f.Request_ID=@ID AND f.OwnerVisible=1 ORDER BY f.ID;RETURN;END;
 IF @Section='workflow' BEGIN
  SELECT w.GroupID,w.ActionType,MIN(w.AddedDate) AddedDate,MAX(CASE WHEN w.ActionType=1 THEN N'تم تقديم الطلب.' ELSE w.PublicReply END) Comment,
  CASE WHEN w.ActionType=1 THEN MAX(r.ApplicantName) ELSE N'الجهة المختصة' END SenderName,
  CASE WHEN w.ActionType=1 THEN N'إدارة النظام' ELSE NULL END ReceiverNames
  FROM dbo.Employee_Feedback_Workflow w JOIN dbo.Employee_Feedback_Requests r ON r.ID=w.Request_ID WHERE w.Request_ID=@ID GROUP BY w.GroupID,w.ActionType ORDER BY MIN(w.ID);RETURN;
 END;
 IF OBJECT_ID('dbo.Customer_Feedback_NoticeRead','P') IS NOT NULL EXEC dbo.Customer_Feedback_NoticeRead @AccountID=@AccountID,@Stamp=@Stamp,@RequestID=@ID;
 SELECT r.ID,r.Title,r.Details,r.Status,r.AddedDate,r.CloseDate,r.Brand_Title_Ar,r.Branch_Title_Ar,r.Topic_Title_Ar,t.Title_Ar TypeName,r.ApplicantName,r.ApplicantMobile,r.ApplicantEmail FROM dbo.Employee_Feedback_Requests r JOIN dbo.Employee_Feedback_Types t ON t.ID=r.Type WHERE r.ID=@ID;
END;
GO

ALTER PROCEDURE dbo.Select_Customer_Feedback_Options @Brand int=0,@Type int=0 AS
BEGIN
 SET NOCOUNT ON;
 IF @Brand<0 OR @Type<0 THROW 51500,N'اختيار غير صحيح.',1;
 IF @Brand>0 AND NOT EXISTS(SELECT 1 FROM dbo.Brands WHERE ID=@Brand AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
 THROW 51500,N'العلامة التجارية غير متاحة.',1;
 SELECT k.ID,k.Title_Ar,k.Title_En FROM dbo.Employee_Feedback_Types k WHERE k.IsActive=1 AND k.IsDeleted=0
 AND EXISTS(SELECT 1 FROM dbo.Employee_Feedback_TypeBrands x JOIN dbo.Brands b ON b.ID=x.BrandID AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0
  JOIN dbo.Employee_Feedback_Topics t ON t.Type=x.TypeID AND t.Brand_ID=x.BrandID AND t.IsActive=1 AND t.IsDeleted=0
  WHERE x.TypeID=k.ID AND (@Brand=0 OR x.BrandID=@Brand)) ORDER BY k.Item_Order,k.ID;
 SELECT b.ID,b.Title_Ar,b.Title_En FROM dbo.Brands b WHERE b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0
 AND EXISTS(SELECT 1 FROM dbo.Branches br WHERE br.BrandID=b.ID AND br.IsActive=1 AND ISNULL(br.IsDeleted,0)=0) ORDER BY b.ID;
 SELECT ID,BrandID,Title_Ar,Title_En FROM dbo.Branches WHERE BrandID=@Brand AND IsActive=1 AND ISNULL(IsDeleted,0)=0 ORDER BY ID;
 SELECT t.ID,t.Type,t.Brand_ID BrandID,t.Title_Ar,t.Title_En FROM dbo.Employee_Feedback_Topics t
 JOIN dbo.Employee_Feedback_Types k ON k.ID=t.Type AND k.IsActive=1 AND k.IsDeleted=0
 JOIN dbo.Employee_Feedback_TypeBrands x ON x.TypeID=t.Type AND x.BrandID=t.Brand_ID
 WHERE t.Brand_ID=@Brand AND t.IsActive=1 AND t.IsDeleted=0 AND (@Type=0 OR t.Type=@Type) ORDER BY t.Item_Order,t.ID;
END;
GO

COMMIT TRANSACTION;
GO
