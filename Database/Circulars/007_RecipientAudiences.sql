-- Apply after the circular and CRM multi-brand migrations.
SET XACT_ABORT ON;
IF OBJECT_ID(N'dbo.CRM_Account_Brands',N'U') IS NULL THROW 51800,'CRM brand membership migration required.',1;
IF OBJECT_ID(N'dbo.CK_Circular_TargetKind',N'C') IS NULL
BEGIN
 DECLARE @old sysname;
 SELECT @old=cc.name FROM sys.check_constraints cc
 WHERE cc.parent_object_id=OBJECT_ID(N'dbo.Circular_Targets')
 AND cc.parent_column_id=COLUMNPROPERTY(OBJECT_ID(N'dbo.Circular_Targets'),N'Kind','ColumnId')
 AND cc.definition LIKE '%role%' AND cc.definition LIKE '%branch%' AND cc.definition LIKE '%shift%';
 IF @old IS NULL THROW 51800,'Existing circular target constraint not found.',1;
 DECLARE @drop nvarchar(300)=N'ALTER TABLE dbo.Circular_Targets DROP CONSTRAINT '+QUOTENAME(@old);
 EXEC sys.sp_executesql @drop;
 ALTER TABLE dbo.Circular_Targets ADD CONSTRAINT CK_Circular_TargetKind CHECK(Kind IN('role','brand','branch','department','shift','employee'));
END;
IF NOT EXISTS(SELECT 1 FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(N'dbo.Circulars') AND name=N'CK_Circular_Audience' AND definition LIKE '%allCustomers%')
BEGIN
 ALTER TABLE dbo.Circulars DROP CONSTRAINT CK_Circular_Audience;
 ALTER TABLE dbo.Circulars ADD CONSTRAINT CK_Circular_Audience CHECK(Audience IN('all','roles','organization','customers','customerTypes','employees','allCustomers'));
END;
GO
CREATE OR ALTER FUNCTION dbo.Circular_Visible(@Actor int,@Now datetime2(0))
RETURNS TABLE AS RETURN(
 SELECT c.ID FROM dbo.Circulars c JOIN dbo.UsersMembers u ON u.ID=@Actor
 WHERE u.IsActive=1 AND ISNULL(u.IsDeleted,0)=0 AND c.IsEnabled=1 AND c.StartUtc<=@Now AND @Now<c.EndUtc
 AND (c.BrandID IS NULL OR (u.Brand_ID=c.BrandID AND EXISTS(SELECT 1 FROM dbo.Brands b WHERE b.ID=c.BrandID AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0)))
 AND (c.Audience='all' OR (c.Audience='employees' AND u.Type<>7 AND EXISTS(SELECT 1 FROM dbo.Circular_Targets t WHERE t.CircularID=c.ID AND t.Kind='employee' AND t.TargetID=u.ID)) OR (c.Audience='roles' AND EXISTS(SELECT 1 FROM dbo.Circular_Targets t WHERE t.CircularID=c.ID AND t.Kind='role' AND t.TargetID=u.Type))
 OR (c.Audience='organization' AND NOT EXISTS(
 SELECT 1 FROM (VALUES('brand',u.Brand_ID),('branch',u.Branch_ID),('department',u.Department_ID),('shift',u.Shif_ID)) v(Kind,Value)
 WHERE EXISTS(SELECT 1 FROM dbo.Circular_Targets t WHERE t.CircularID=c.ID AND t.Kind=v.Kind)
 AND NOT EXISTS(SELECT 1 FROM dbo.Circular_Targets t WHERE t.CircularID=c.ID AND t.Kind=v.Kind AND t.TargetID=v.Value))))
);
GO
CREATE OR ALTER FUNCTION dbo.Circular_CustomerVisible(@AccountID int,@Now datetime2(0)) RETURNS TABLE AS RETURN(
 SELECT c.ID FROM dbo.Circulars c JOIN dbo.CRM_Accounts a ON a.ID=@AccountID AND a.Is_Active=1 AND a.Is_Deleted=0
 JOIN dbo.Customer_Logins l ON l.AccountID=a.ID AND l.IsActive=1
 WHERE EXISTS(SELECT 1 FROM dbo.CRM_Account_Brands ab JOIN dbo.Brands b ON b.ID=ab.Brand_ID AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0 WHERE ab.Account_ID=a.ID AND ab.Brand_ID=c.BrandID) AND c.IsEnabled=1 AND c.StartUtc<=@Now AND @Now<c.EndUtc
 AND (c.Audience='allCustomers' OR (c.Audience='customers' AND EXISTS(SELECT 1 FROM dbo.Circular_CustomerTargets t WHERE t.CircularID=c.ID AND t.Kind='customer' AND t.TargetID=a.ID))
 OR (c.Audience='customerTypes' AND EXISTS(SELECT 1 FROM dbo.Circular_CustomerTargets t JOIN dbo.CRM_Account_Types ct ON ct.ID=t.TargetID AND ct.Is_Active=1 AND ct.Is_Deleted=0 WHERE t.CircularID=c.ID AND t.Kind='customerType' AND t.TargetID=a.Account_Type_ID))))
;
GO
CREATE OR ALTER PROCEDURE dbo.Circular_AdminSave @Actor int,@ID int=0,@ExpectedVersion int=0,@BrandID int,@Title nvarchar(250),@Title_EN nvarchar(250),@Summary nvarchar(2000),@Summary_EN nvarchar(2000),@CircularDate date,@HasPeriod bit,@StartUtc datetime2(0)=NULL,@EndUtc datetime2(0)=NULL,@IsEnabled bit,@AllowDownload bit,@Audience varchar(16),@Targets xml,@FileName nvarchar(250)=NULL,@FileBytes varbinary(max)=NULL AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF @BrandID IS NULL OR @HasPeriod IS NULL OR @IsEnabled IS NULL OR @AllowDownload IS NULL OR NULLIF(LTRIM(RTRIM(@Title_EN)),N'') IS NULL OR NULLIF(LTRIM(RTRIM(@Summary_EN)),N'') IS NULL OR @Audience NOT IN('all','roles','organization','customers','customerTypes','employees','allCustomers') OR @Audience IS NULL THROW 51800,'Invalid circular fields.',1;
 IF @HasPeriod=1 AND (@StartUtc IS NULL OR @EndUtc IS NULL OR @EndUtc<=@StartUtc) THROW 51800,'A start and end are required.',1;
 IF @HasPeriod=0 SELECT @StartUtc=CONVERT(datetime2(0),'19000101'),@EndUtc=CONVERT(datetime2(0),'99991231');
 DECLARE @Selected TABLE(Kind varchar(16),TargetID int,PRIMARY KEY(Kind,TargetID));
 INSERT @Selected SELECT DISTINCT n.value('@kind','varchar(16)'),n.value('@id','int') FROM @Targets.nodes('/targets/item') x(n);
 IF EXISTS(SELECT 1 FROM @Selected WHERE (@Audience IN('all','allCustomers')) OR (@Audience='employees' AND Kind<>'employee') OR (@Audience='roles' AND Kind<>'role') OR (@Audience='organization' AND Kind NOT IN('branch','department','shift')) OR (@Audience='customers' AND Kind<>'customer') OR (@Audience='customerTypes' AND Kind<>'customerType')) OR (@Audience NOT IN('all','allCustomers') AND NOT EXISTS(SELECT 1 FROM @Selected)) THROW 51800,'Choose the required audience.',1;
 BEGIN TRY BEGIN TRANSACTION;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WITH(HOLDLOCK) WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0) THROW 51801,'Administrator required.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.Brands WITH(HOLDLOCK) WHERE ID=@BrandID AND IsActive=1 AND ISNULL(IsDeleted,0)=0) THROW 51800,'Select an active brand.',1;
 IF EXISTS(SELECT 1 FROM @Selected t WHERE t.Kind='employee' AND NOT EXISTS(SELECT 1 FROM dbo.UsersMembers u WITH(HOLDLOCK) WHERE u.ID=t.TargetID AND u.Brand_ID=@BrandID AND u.Type<>7 AND u.IsActive=1 AND ISNULL(u.IsDeleted,0)=0))
  THROW 51800,'Select active employees from the circular brand.',1;
 IF EXISTS(SELECT 1 FROM @Selected t WHERE t.Kind='branch' AND NOT EXISTS(SELECT 1 FROM dbo.Branches WITH(HOLDLOCK) WHERE ID=t.TargetID AND BrandID=@BrandID AND IsActive=1 AND ISNULL(IsDeleted,0)=0)) THROW 51800,'Cross-brand branch.',1;
 IF EXISTS(SELECT 1 FROM @Selected t WHERE t.Kind='customer' AND NOT EXISTS(SELECT 1 FROM dbo.CRM_Accounts a WITH(HOLDLOCK) WHERE a.ID=t.TargetID AND a.Is_Active=1 AND a.Is_Deleted=0 AND EXISTS(SELECT 1 FROM dbo.CRM_Account_Brands ab WITH(HOLDLOCK) WHERE ab.Account_ID=a.ID AND ab.Brand_ID=@BrandID))) THROW 51800,'Cross-brand customer.',1;
 IF EXISTS(SELECT 1 FROM @Selected t WHERE t.Kind='customerType' AND NOT EXISTS(SELECT 1 FROM dbo.CRM_Account_Types WITH(HOLDLOCK) WHERE ID=t.TargetID AND Is_Active=1 AND Is_Deleted=0)) THROW 51800,'Invalid customer type.',1;
 IF NULLIF(LTRIM(RTRIM(@Title)),N'') IS NULL OR NULLIF(LTRIM(RTRIM(@Summary)),N'') IS NULL OR @CircularDate IS NULL OR @ExpectedVersion IS NULL OR @ID IS NULL OR @ID<0 THROW 51800,'Invalid circular fields.',1;
 IF (@ID=0 AND @FileBytes IS NULL) OR (@FileBytes IS NULL AND @FileName IS NOT NULL) OR (@FileBytes IS NOT NULL AND (@FileName IS NULL OR DATALENGTH(@FileBytes) NOT BETWEEN 8 AND 10485760 OR SUBSTRING(@FileBytes,1,5)<>0x255044462D OR LOWER(RIGHT(@FileName,4))<>'.pdf')) THROW 51800,'A PDF up to 10MB is required.',1;
 IF EXISTS(SELECT 1 FROM @Selected t WHERE (t.Kind='role' AND NOT EXISTS(SELECT 1 FROM dbo.Users_Types WITH(HOLDLOCK) WHERE ID=t.TargetID AND IsActive=1 AND ISNULL(IsDeleted,0)=0)) OR (t.Kind='department' AND NOT EXISTS(SELECT 1 FROM dbo.Departments WITH(HOLDLOCK) WHERE ID=t.TargetID AND IsActive=1 AND ISNULL(IsDeleted,0)=0)) OR (t.Kind='shift' AND NOT EXISTS(SELECT 1 FROM dbo.Shift WITH(HOLDLOCK) WHERE ID=t.TargetID AND IsActive=1 AND ISNULL(IsDeleted,0)=0))) THROW 51800,'Inactive audience target.',1;
 DECLARE @Version int,@Now datetime2(0)=SYSUTCDATETIME();
 IF @ID=0 BEGIN
  INSERT dbo.Circulars(Title,Summary,CircularDate,StartUtc,EndUtc,IsEnabled,AllowDownload,Audience,FileName,FileBytes,CreatedBy,ModifiedBy,BrandID,Title_EN,Summary_EN,HasPeriod)
  VALUES(@Title,@Summary,@CircularDate,@StartUtc,@EndUtc,@IsEnabled,@AllowDownload,@Audience,@FileName,@FileBytes,@Actor,@Actor,@BrandID,@Title_EN,@Summary_EN,@HasPeriod);
  SELECT @ID=SCOPE_IDENTITY(),@Version=1;
 END ELSE BEGIN
  SELECT @Version=Version FROM dbo.Circulars WITH(UPDLOCK,HOLDLOCK) WHERE ID=@ID;
  IF @Version IS NULL THROW 51804,'Circular unavailable.',1;
  IF @Version<>@ExpectedVersion THROW 51809,'Circular changed. Reload before saving.',1;
  SET @Version=@Version+1;
  UPDATE dbo.Circulars SET BrandID=@BrandID,Title=@Title,Title_EN=@Title_EN,Summary=@Summary,Summary_EN=@Summary_EN,CircularDate=@CircularDate,HasPeriod=@HasPeriod,StartUtc=@StartUtc,EndUtc=@EndUtc,IsEnabled=@IsEnabled,AllowDownload=@AllowDownload,Audience=@Audience,
   FileName=COALESCE(@FileName,FileName),FileBytes=COALESCE(@FileBytes,FileBytes),Version=@Version,ModifiedBy=@Actor,ModifiedUtc=@Now WHERE ID=@ID;
 END;
 DELETE dbo.Circular_Targets WHERE CircularID=@ID;
 INSERT dbo.Circular_Targets SELECT @ID,Kind,TargetID FROM @Selected WHERE Kind IN('role','branch','department','shift','employee');
 IF @Audience='organization' INSERT dbo.Circular_Targets VALUES(@ID,'brand',@BrandID);
 DELETE dbo.Circular_CustomerTargets WHERE CircularID=@ID;
 INSERT dbo.Circular_CustomerTargets SELECT @ID,Kind,TargetID FROM @Selected WHERE Kind IN('customer','customerType');
 INSERT dbo.Circular_Logs(CircularID,Version,TitleSnapshot,UserID,EmployeeNumber,Action,Source,EventID)
 SELECT @ID,@Version,@Title,@Actor,Employee_Number,CASE WHEN @Version=1 THEN 'create' ELSE 'update' END,'Portal',NEWID() FROM dbo.UsersMembers WHERE ID=@Actor;
 UPDATE dbo.Circular_Mail SET Status='cancelled',CompletedUtc=@Now,ErrorCode='SUPERSEDED' WHERE CircularID=@ID AND Status='pending';
 SELECT @ID ID,@Version Version;
 COMMIT;
 END TRY BEGIN CATCH IF @@TRANCOUNT>0 ROLLBACK; THROW; END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.Circular_AdminData @Actor int,@Mode varchar(10)='list',@ID int=0,@Page int=1 AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0) THROW 51801,'Administrator required.',1;
 IF @Mode='list' BEGIN
  SELECT c.ID,c.BrandID,b.Title_Ar BrandName,c.Title,c.Title_EN,c.Summary,c.Summary_EN,c.CircularDate,c.HasPeriod,c.StartUtc,c.EndUtc,c.IsEnabled,c.AllowDownload,c.Audience,c.FileName,c.Version,
   CASE WHEN c.IsEnabled=0 THEN 'disabled' WHEN c.StartUtc>SYSUTCDATETIME() THEN 'scheduled' WHEN c.EndUtc<=SYSUTCDATETIME() THEN 'expired' ELSE 'active' END Status,
   (SELECT COUNT(*) FROM dbo.Circular_Reads r WHERE r.CircularID=c.ID AND r.Version=c.Version)+(SELECT COUNT(*) FROM dbo.Circular_CustomerReads r WHERE r.CircularID=c.ID AND r.Version=c.Version) ReadCount,
   (SELECT COUNT(*) FROM dbo.Circular_Mail m WHERE m.CircularID=c.ID AND m.Version=c.Version AND m.Status='submitted') MailSubmitted,
   (SELECT COUNT(*) FROM dbo.Circular_Mail m WHERE m.CircularID=c.ID AND m.Version=c.Version AND m.Status IN('failed','unknown')) MailFailed
  FROM dbo.Circulars c LEFT JOIN dbo.Brands b ON b.ID=c.BrandID ORDER BY c.CircularDate DESC,c.ID DESC;
  RETURN;
 END;
 IF @Mode='editor' BEGIN
  SELECT ID,BrandID,Title,Title_EN,Summary,Summary_EN,CircularDate,HasPeriod,StartUtc,EndUtc,IsEnabled,AllowDownload,Audience,FileName,Version FROM dbo.Circulars WHERE ID=@ID;
  SELECT Kind,TargetID FROM dbo.Circular_Targets WHERE CircularID=@ID AND Kind<>'brand' UNION ALL SELECT Kind,TargetID FROM dbo.Circular_CustomerTargets WHERE CircularID=@ID;
  SELECT 'brand' Kind,ID,Title_Ar Title,CAST(NULL AS int) BrandID,CAST(NULL AS varchar(max)) BrandIDs FROM dbo.Brands WHERE IsActive=1 AND ISNULL(IsDeleted,0)=0
  UNION ALL SELECT 'employee',u.ID,CONCAT(COALESCE(NULLIF(LTRIM(RTRIM(u.FullName_Ar)),N''),NULLIF(LTRIM(RTRIM(u.FullName_En)),N''),u.UserName,CONVERT(nvarchar(20),u.ID)),CASE WHEN u.Employee_Number IS NULL THEN N'' ELSE CONCAT(N' — ',u.Employee_Number) END),u.Brand_ID,NULL
  FROM dbo.UsersMembers u WHERE u.IsActive=1 AND ISNULL(u.IsDeleted,0)=0 AND u.Type<>7 AND u.Brand_ID IS NOT NULL
  UNION ALL SELECT 'role',ID,Title_Ar,NULL,NULL FROM dbo.Users_Types WHERE IsActive=1 AND ISNULL(IsDeleted,0)=0
  UNION ALL SELECT 'branch',ID,Title_Ar,BrandID,NULL FROM dbo.Branches WHERE IsActive=1 AND ISNULL(IsDeleted,0)=0
  UNION ALL SELECT 'department',ID,Title_Ar,NULL,NULL FROM dbo.Departments WHERE IsActive=1 AND ISNULL(IsDeleted,0)=0
  UNION ALL SELECT 'shift',ID,Title_Ar,NULL,NULL FROM dbo.Shift WHERE IsActive=1 AND ISNULL(IsDeleted,0)=0
  UNION ALL SELECT 'customer',a.ID,a.Name_AR,a.Brand_ID,(SELECT STRING_AGG(CONVERT(varchar(max),ab.Brand_ID),',') FROM dbo.CRM_Account_Brands ab JOIN dbo.Brands b ON b.ID=ab.Brand_ID AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0 WHERE ab.Account_ID=a.ID) FROM dbo.CRM_Accounts a WHERE a.Is_Active=1 AND a.Is_Deleted=0
  UNION ALL SELECT 'customerType',ID,Name_AR,NULL,NULL FROM dbo.CRM_Account_Types WHERE Is_Active=1 AND Is_Deleted=0;
  RETURN;
 END;
 IF @Mode='logs' BEGIN
  IF @Page<1 OR @Page>100000 THROW 51800,'Invalid page.',1;
  SELECT l.ID,l.Version,l.TitleSnapshot,l.Action,CAST(l.Source AS varchar(20)) Source,l.RecordedUtc,CAST(u.FullName_Ar AS nvarchar(500)) ActorName,'employee' ActorKind,l.UserID ActorID,l.EmployeeNumber,l.DeviceID,l.AppVersion,l.OccurredAtUtc,
   CAST(NULL AS varchar(16)) MailStatus,CAST(NULL AS varchar(40)) ErrorCode INTO #Logs FROM dbo.Circular_Logs l JOIN dbo.UsersMembers u ON u.ID=l.UserID WHERE l.CircularID=@ID;
  INSERT #Logs SELECT ID,Version,TitleSnapshot,Action,'CustomerPortal',RecordedUtc,ActorName,'customer',AccountID,NULL,NULL,NULL,NULL,NULL,NULL FROM dbo.Circular_CustomerLogs WHERE CircularID=@ID;
  INSERT #Logs SELECT m.ID,m.Version,c.Title,'email','Service',COALESCE(m.CompletedUtc,m.ClaimedUtc,n.CreatedUtc),COALESCE(u.FullName_Ar,a.Name_AR),m.RecipientKind,m.RecipientID,u.Employee_Number,NULL,NULL,NULL,m.Status,m.ErrorCode
   FROM dbo.Circular_Mail m JOIN dbo.Circular_Notices n ON n.CircularID=m.CircularID AND n.Version=m.Version AND n.RecipientKind=m.RecipientKind AND n.RecipientID=m.RecipientID JOIN dbo.Circulars c ON c.ID=m.CircularID
   LEFT JOIN dbo.UsersMembers u ON m.RecipientKind='employee' AND u.ID=m.RecipientID LEFT JOIN dbo.CRM_Accounts a ON m.RecipientKind='customer' AND a.ID=m.RecipientID WHERE m.CircularID=@ID;
  SELECT COUNT(*) Total FROM #Logs;
  SELECT * FROM #Logs ORDER BY RecordedUtc DESC,ID DESC OFFSET (@Page-1)*50 ROWS FETCH NEXT 50 ROWS ONLY;
  RETURN;
 END;
 THROW 51800,'Invalid operation.',1;
END;
GO
CREATE OR ALTER PROCEDURE dbo.Circular_Detail @Actor int,@ID int,@Admin bit=0
AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @Now datetime2(0)=SYSUTCDATETIME();
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND IsActive=1 AND ISNULL(IsDeleted,0)=0 AND (@Admin=0 OR Type=1)) THROW 51801,'Access denied.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.Circulars WHERE ID=@ID) OR (@Admin=0 AND NOT EXISTS(SELECT 1 FROM dbo.Circular_Visible(@Actor,@Now) WHERE ID=@ID)) THROW 51804,'Circular unavailable.',1;
 SELECT c.ID,c.Title,c.Summary,c.Title_EN,c.Summary_EN,c.BrandID,c.HasPeriod,c.CircularDate,c.StartUtc,c.EndUtc,c.IsEnabled,c.AllowDownload,c.Audience,c.FileName,
 DATALENGTH(c.FileBytes) FileSizeBytes,c.Version,c.CreatedUtc,c.ModifiedUtc,
 CAST(CASE WHEN r.UserID IS NULL THEN 0 ELSE 1 END AS bit) IsRead,r.FirstReadUtc,r.LastReadUtc,
 CASE WHEN c.IsEnabled=0 THEN 'disabled' WHEN c.StartUtc>@Now THEN 'scheduled' WHEN c.EndUtc<=@Now THEN 'expired' ELSE 'active' END Status
 FROM dbo.Circulars c LEFT JOIN dbo.Circular_Reads r ON r.CircularID=c.ID AND r.Version=c.Version AND r.UserID=@Actor WHERE c.ID=@ID;
 IF @Admin=1 BEGIN
  SELECT t.Kind,t.TargetID,CASE t.Kind WHEN 'role' THEN r.Title_Ar WHEN 'brand' THEN b.Title_Ar WHEN 'branch' THEN br.Title_Ar WHEN 'department' THEN d.Title_Ar WHEN 'shift' THEN s.Title_Ar WHEN 'employee' THEN COALESCE(NULLIF(u.FullName_Ar,N''),u.FullName_En,u.UserName) END Title
  FROM dbo.Circular_Targets t LEFT JOIN dbo.Users_Types r ON t.Kind='role' AND r.ID=t.TargetID
  LEFT JOIN dbo.Brands b ON t.Kind='brand' AND b.ID=t.TargetID LEFT JOIN dbo.Branches br ON t.Kind='branch' AND br.ID=t.TargetID
  LEFT JOIN dbo.Departments d ON t.Kind='department' AND d.ID=t.TargetID LEFT JOIN dbo.Shift s ON t.Kind='shift' AND s.ID=t.TargetID LEFT JOIN dbo.UsersMembers u ON t.Kind='employee' AND u.ID=t.TargetID WHERE t.CircularID=@ID;
 END;
END;
