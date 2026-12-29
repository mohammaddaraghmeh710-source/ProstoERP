-- Add path-backed PDF storage while keeping existing PDF bytes and version references.
SET XACT_ABORT ON;
IF COL_LENGTH('dbo.Circulars','FilePath') IS NULL
BEGIN
 ALTER TABLE dbo.Circulars ALTER COLUMN FileBytes varbinary(max) NULL;
 ALTER TABLE dbo.Circulars ADD FilePath nvarchar(260) NULL, FileSizeBytes int NULL, FileContentHash binary(32) NULL;
END;
IF COL_LENGTH('dbo.Circular_VersionFiles','FilePath') IS NULL
BEGIN
 ALTER TABLE dbo.Circular_VersionFiles ALTER COLUMN FileBytes varbinary(max) NULL;
 ALTER TABLE dbo.Circular_VersionFiles ADD FilePath nvarchar(260) NULL, FileSizeBytes int NULL;
END;
GO
IF OBJECT_ID('dbo.CK_Circular_FileStorage','C') IS NULL
 ALTER TABLE dbo.Circulars ADD CONSTRAINT CK_Circular_FileStorage CHECK(
  (FileBytes IS NOT NULL AND FilePath IS NULL AND FileSizeBytes IS NULL AND FileContentHash IS NULL)
  OR (FileBytes IS NULL AND FilePath IS NOT NULL AND FileSizeBytes IS NOT NULL
      AND FileSizeBytes BETWEEN 8 AND 10485760 AND FileContentHash IS NOT NULL));
IF OBJECT_ID('dbo.CK_Circular_VersionFileStorage','C') IS NULL
 ALTER TABLE dbo.Circular_VersionFiles ADD CONSTRAINT CK_Circular_VersionFileStorage CHECK(
  (FileBytes IS NOT NULL AND FilePath IS NULL AND FileSizeBytes IS NULL)
  OR (FileBytes IS NULL AND FilePath IS NOT NULL AND FileSizeBytes IS NOT NULL
      AND FileSizeBytes BETWEEN 8 AND 10485760));
GO
ALTER TRIGGER dbo.Circular_CaptureVersion ON dbo.Circulars
AFTER INSERT, UPDATE
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT UPDATE(Version) RETURN;

 DECLARE @Capture TABLE(CircularID int PRIMARY KEY,Version int,FileHash binary(32));
 INSERT @Capture
 SELECT i.ID,i.Version,COALESCE(i.FileContentHash,HASHBYTES('SHA2_256',i.FileBytes))
 FROM inserted i
 WHERE NOT EXISTS(SELECT 1 FROM dbo.Circular_Versions v WHERE v.CircularID=i.ID AND v.Version=i.Version);

 INSERT dbo.Circular_VersionFiles(CircularID,FileHash,FileBytes,FilePath,FileSizeBytes)
 SELECT c.CircularID,c.FileHash,i.FileBytes,i.FilePath,i.FileSizeBytes FROM @Capture c JOIN inserted i ON i.ID=c.CircularID
 WHERE NOT EXISTS(SELECT 1 FROM dbo.Circular_VersionFiles f WHERE f.CircularID=c.CircularID AND f.FileHash=c.FileHash);

 INSERT dbo.Circular_Versions(CircularID,Version,BrandID,Title,Title_EN,Summary,Summary_EN,CircularDate,FileName,FileHash,ModifiedBy,ModifiedUtc)
 SELECT i.ID,i.Version,i.BrandID,i.Title,i.Title_EN,i.Summary,i.Summary_EN,i.CircularDate,i.FileName,c.FileHash,i.ModifiedBy,i.ModifiedUtc
 FROM inserted i JOIN @Capture c ON c.CircularID=i.ID;
END;
GO
ALTER PROCEDURE dbo.Circular_RestoreVersion @Actor int,@ID int,@ExpectedVersion int,@FromVersion int
AS
BEGIN
 SET NOCOUNT ON;
 SET XACT_ABORT ON;
 BEGIN TRY
  BEGIN TRANSACTION;
  IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WITH(HOLDLOCK) WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
   THROW 51801,'Administrator required.',1;
  DECLARE @Current int,@Brand int,@Next int,@Now datetime2(0)=SYSUTCDATETIME();
  SELECT @Current=Version,@Brand=BrandID FROM dbo.Circulars WITH(UPDLOCK,HOLDLOCK) WHERE ID=@ID;
  IF @Current IS NULL THROW 51804,'Circular unavailable.',1;
  IF @ExpectedVersion IS NULL OR @Current<>@ExpectedVersion THROW 51809,'Circular changed. Reload before restoring.',1;
  IF @FromVersion IS NULL OR @FromVersion<1 OR @FromVersion>=@Current OR NOT EXISTS(
   SELECT 1 FROM dbo.Circular_Versions WHERE CircularID=@ID AND Version=@FromVersion AND BrandID=@Brand)
   THROW 51810,'Historical file unavailable for this brand.',1;
  SET @Next=@Current+1;
  UPDATE c SET Title=v.Title,Title_EN=v.Title_EN,Summary=v.Summary,Summary_EN=v.Summary_EN,
   CircularDate=v.CircularDate,FileName=v.FileName,FileBytes=f.FileBytes,FilePath=f.FilePath,FileSizeBytes=f.FileSizeBytes,
   FileContentHash=CASE WHEN f.FilePath IS NOT NULL THEN f.FileHash END,Version=@Next,ModifiedBy=@Actor,ModifiedUtc=@Now
  FROM dbo.Circulars c JOIN dbo.Circular_Versions v ON v.CircularID=c.ID AND v.Version=@FromVersion
  JOIN dbo.Circular_VersionFiles f ON f.CircularID=v.CircularID AND f.FileHash=v.FileHash
  WHERE c.ID=@ID;
  UPDATE dbo.Circular_Versions SET RestoredFromVersion=@FromVersion WHERE CircularID=@ID AND Version=@Next;
  INSERT dbo.Circular_Logs(CircularID,Version,TitleSnapshot,UserID,EmployeeNumber,Action,Source,EventID)
   SELECT c.ID,c.Version,c.Title,@Actor,u.Employee_Number,'update','Portal',NEWID()
   FROM dbo.Circulars c JOIN dbo.UsersMembers u ON u.ID=@Actor WHERE c.ID=@ID;
  UPDATE dbo.Circular_Mail SET Status='cancelled',CompletedUtc=@Now,ErrorCode='SUPERSEDED' WHERE CircularID=@ID AND Status='pending';
  COMMIT;
  SELECT @ID ID,@Next Version;
 END TRY
 BEGIN CATCH
  IF @@TRANCOUNT>0 ROLLBACK;
  THROW;
 END CATCH;
END;
GO
ALTER PROCEDURE dbo.Circular_AdminSave @Actor int,@ID int=0,@ExpectedVersion int=0,@BrandID int,@Title nvarchar(250),@Title_EN nvarchar(250),@Summary nvarchar(2000),@Summary_EN nvarchar(2000),@CircularDate date,@HasPeriod bit,@StartUtc datetime2(0)=NULL,@EndUtc datetime2(0)=NULL,@IsEnabled bit,@AllowDownload bit,@Audience varchar(16),@Targets xml,@FileName nvarchar(250)=NULL,@FileBytes varbinary(max)=NULL,
 @FilePath nvarchar(260)=NULL,@FileSizeBytes int=NULL,@FileContentHash binary(32)=NULL AS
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
 IF (@ID=0 AND @FileBytes IS NULL AND @FilePath IS NULL)
  OR (@FileName IS NOT NULL AND @FileBytes IS NULL AND @FilePath IS NULL)
  OR (@FilePath IS NULL AND (@FileSizeBytes IS NOT NULL OR @FileContentHash IS NOT NULL))
  OR (@FileBytes IS NOT NULL AND (@FilePath IS NOT NULL OR @FileName IS NULL OR DATALENGTH(@FileBytes) NOT BETWEEN 8 AND 10485760 OR SUBSTRING(@FileBytes,1,5)<>0x255044462D OR LOWER(RIGHT(@FileName,4))<>'.pdf'))
  OR (@FilePath IS NOT NULL AND (@FileName IS NULL OR LOWER(RIGHT(@FileName,4))<>'.pdf' OR @FileSizeBytes IS NULL OR @FileSizeBytes NOT BETWEEN 8 AND 10485760 OR @FileContentHash IS NULL
       OR LEFT(@FilePath,22) COLLATE Latin1_General_100_BIN2<>'FileManager/Circulars/' OR LEN(@FilePath)<>58 OR RIGHT(@FilePath,4) COLLATE Latin1_General_100_BIN2<>'.pdf'
       OR SUBSTRING(@FilePath,23,32) COLLATE Latin1_General_100_BIN2 LIKE '%[^0-9a-f]%'))
   THROW 51800,'A PDF up to 10MB is required.',1;
 IF EXISTS(SELECT 1 FROM @Selected t WHERE (t.Kind='role' AND NOT EXISTS(SELECT 1 FROM dbo.Users_Types WITH(HOLDLOCK) WHERE ID=t.TargetID AND IsActive=1 AND ISNULL(IsDeleted,0)=0)) OR (t.Kind='department' AND NOT EXISTS(SELECT 1 FROM dbo.Departments WITH(HOLDLOCK) WHERE ID=t.TargetID AND IsActive=1 AND ISNULL(IsDeleted,0)=0)) OR (t.Kind='shift' AND NOT EXISTS(SELECT 1 FROM dbo.Shift WITH(HOLDLOCK) WHERE ID=t.TargetID AND IsActive=1 AND ISNULL(IsDeleted,0)=0))) THROW 51800,'Inactive audience target.',1;
 DECLARE @Version int,@Now datetime2(0)=SYSUTCDATETIME();
 IF @ID=0 BEGIN
  INSERT dbo.Circulars(Title,Summary,CircularDate,StartUtc,EndUtc,IsEnabled,AllowDownload,Audience,FileName,FileBytes,FilePath,FileSizeBytes,FileContentHash,CreatedBy,ModifiedBy,BrandID,Title_EN,Summary_EN,HasPeriod)
  VALUES(@Title,@Summary,@CircularDate,@StartUtc,@EndUtc,@IsEnabled,@AllowDownload,@Audience,@FileName,@FileBytes,@FilePath,@FileSizeBytes,@FileContentHash,@Actor,@Actor,@BrandID,@Title_EN,@Summary_EN,@HasPeriod);
  SELECT @ID=SCOPE_IDENTITY(),@Version=1;
 END ELSE BEGIN
  SELECT @Version=Version FROM dbo.Circulars WITH(UPDLOCK,HOLDLOCK) WHERE ID=@ID;
  IF @Version IS NULL THROW 51804,'Circular unavailable.',1;
  IF @Version<>@ExpectedVersion THROW 51809,'Circular changed. Reload before saving.',1;
  SET @Version=@Version+1;
  UPDATE dbo.Circulars SET BrandID=@BrandID,Title=@Title,Title_EN=@Title_EN,Summary=@Summary,Summary_EN=@Summary_EN,CircularDate=@CircularDate,HasPeriod=@HasPeriod,StartUtc=@StartUtc,EndUtc=@EndUtc,IsEnabled=@IsEnabled,AllowDownload=@AllowDownload,Audience=@Audience,
   FileName=COALESCE(@FileName,FileName),FileBytes=CASE WHEN @FileName IS NULL THEN FileBytes ELSE @FileBytes END,
   FilePath=CASE WHEN @FileName IS NULL THEN FilePath ELSE @FilePath END,
   FileSizeBytes=CASE WHEN @FileName IS NULL THEN FileSizeBytes ELSE @FileSizeBytes END,
   FileContentHash=CASE WHEN @FileName IS NULL THEN FileContentHash ELSE @FileContentHash END,Version=@Version,ModifiedBy=@Actor,ModifiedUtc=@Now WHERE ID=@ID;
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
ALTER PROCEDURE dbo.Circular_Save @Actor int,@ID int=0,@ExpectedVersion int=0,
 @Title nvarchar(250),@Summary nvarchar(2000),@CircularDate date,@StartUtc datetime2(0),@EndUtc datetime2(0),
 @IsEnabled bit,@AllowDownload bit,@Audience varchar(16),@Targets xml,@FileName nvarchar(250)=NULL,@FileBytes varbinary(max)=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Version int,@Now datetime2(0)=SYSUTCDATETIME(),@Event uniqueidentifier=NEWID();
 IF NULLIF(LTRIM(RTRIM(@Title)),N'') IS NULL OR NULLIF(LTRIM(RTRIM(@Summary)),N'') IS NULL OR @EndUtc<=@StartUtc OR @StartUtc IS NULL OR @EndUtc IS NULL OR @CircularDate IS NULL
 OR @Audience IS NULL OR @Audience NOT IN('all','roles','organization') OR @ExpectedVersion IS NULL THROW 51800,'Invalid circular fields.',1;
 IF (@ID=0 AND @FileBytes IS NULL) OR (@FileBytes IS NULL AND @FileName IS NOT NULL) OR (@FileBytes IS NOT NULL AND (@FileName IS NULL OR DATALENGTH(@FileBytes) NOT BETWEEN 8 AND 10485760 OR SUBSTRING(@FileBytes,1,5)<>0x255044462D OR LOWER(RIGHT(@FileName,4))<>'.pdf')) THROW 51800,'A PDF up to 10MB is required.',1;
 DECLARE @Selected TABLE(Kind varchar(16),TargetID int,PRIMARY KEY(Kind,TargetID));
 INSERT @Selected SELECT DISTINCT x.n.value('@kind','varchar(16)'),x.n.value('@id','int') FROM @Targets.nodes('/targets/item') x(n);
 IF (@Audience='all' AND EXISTS(SELECT 1 FROM @Selected)) OR (@Audience<>'all' AND NOT EXISTS(SELECT 1 FROM @Selected))
 OR EXISTS(SELECT 1 FROM @Selected WHERE (@Audience='roles' AND Kind<>'role') OR (@Audience='organization' AND Kind NOT IN('brand','branch','department','shift'))) THROW 51800,'Select a valid audience.',1;
 IF EXISTS(SELECT 1 FROM @Selected t WHERE NOT EXISTS(
 SELECT 1 FROM (SELECT 'role' Kind,ID FROM dbo.Users_Types WHERE IsActive=1 AND ISNULL(IsDeleted,0)=0
 UNION ALL SELECT 'brand',ID FROM dbo.Brands WHERE IsActive=1 AND ISNULL(IsDeleted,0)=0
 UNION ALL SELECT 'branch',ID FROM dbo.Branches WHERE IsActive=1 AND ISNULL(IsDeleted,0)=0
 UNION ALL SELECT 'department',ID FROM dbo.Departments WHERE IsActive=1 AND ISNULL(IsDeleted,0)=0
 UNION ALL SELECT 'shift',ID FROM dbo.Shift WHERE IsActive=1 AND ISNULL(IsDeleted,0)=0) a WHERE a.Kind=t.Kind AND a.ID=t.TargetID)) THROW 51800,'Audience item is inactive or missing.',1;
 IF EXISTS(SELECT 1 FROM @Selected t JOIN dbo.Branches b ON t.Kind='branch' AND b.ID=t.TargetID
 WHERE EXISTS(SELECT 1 FROM @Selected WHERE Kind='brand') AND NOT EXISTS(SELECT 1 FROM @Selected WHERE Kind='brand' AND TargetID=b.BrandID)) THROW 51800,'A selected branch does not belong to the selected brands.',1;
 BEGIN TRY
 BEGIN TRAN;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WITH(HOLDLOCK) WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0) THROW 51801,'Administrator required.',1;
 IF @ID=0 BEGIN
  INSERT dbo.Circulars(Title,Summary,CircularDate,StartUtc,EndUtc,IsEnabled,AllowDownload,Audience,FileName,FileBytes,CreatedBy,ModifiedBy)
  VALUES(@Title,@Summary,@CircularDate,@StartUtc,@EndUtc,@IsEnabled,@AllowDownload,@Audience,@FileName,@FileBytes,@Actor,@Actor);
  SET @ID=SCOPE_IDENTITY();SET @Version=1;
 END ELSE BEGIN
  SELECT @Version=Version FROM dbo.Circulars WITH(UPDLOCK,HOLDLOCK) WHERE ID=@ID;
  IF @Version IS NULL THROW 51804,'Circular unavailable.',1;
  IF @Version<>@ExpectedVersion THROW 51809,'Circular changed. Reload before saving.',1;
  SET @Version=@Version+1;
  UPDATE dbo.Circulars SET Title=@Title,Summary=@Summary,CircularDate=@CircularDate,StartUtc=@StartUtc,EndUtc=@EndUtc,
  IsEnabled=@IsEnabled,AllowDownload=@AllowDownload,Audience=@Audience,FileName=COALESCE(@FileName,FileName),FileBytes=COALESCE(@FileBytes,FileBytes),
  FilePath=CASE WHEN @FileBytes IS NULL THEN FilePath END,FileSizeBytes=CASE WHEN @FileBytes IS NULL THEN FileSizeBytes END,
  FileContentHash=CASE WHEN @FileBytes IS NULL THEN FileContentHash END,
  Version=@Version,ModifiedBy=@Actor,ModifiedUtc=@Now WHERE ID=@ID;
 END;
 DELETE dbo.Circular_Targets WHERE CircularID=@ID;
 INSERT dbo.Circular_Targets SELECT @ID,Kind,TargetID FROM @Selected;
 INSERT dbo.Circular_Logs(CircularID,Version,TitleSnapshot,UserID,EmployeeNumber,Action,Source,EventID)
 SELECT @ID,@Version,@Title,@Actor,Employee_Number,CASE WHEN @Version=1 THEN 'create' ELSE 'update' END,'Portal',@Event FROM dbo.UsersMembers WHERE ID=@Actor;
 SELECT @ID ID,@Version Version;
 COMMIT;
 END TRY BEGIN CATCH IF @@TRANCOUNT>0 ROLLBACK;THROW;END CATCH;
END;
GO
ALTER PROCEDURE dbo.Circular_File @Actor int,@ID int,@Action varchar(16),@Source varchar(10),@EventID uniqueidentifier,
 @OccurredAtUtc datetime2(0)=NULL,@TokenHash binary(32)=NULL,@Admin bit=0,@ExpectedVersion int=NULL
AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 DECLARE @Now datetime2(0)=SYSUTCDATETIME(),@Version int,@Title nvarchar(250),@Allow bit,@Employee int,@Device nvarchar(128),@App nvarchar(50);
 IF @Action IS NULL OR @Action NOT IN('view','download') OR @Source IS NULL OR @Source NOT IN('Portal','Mobile') OR @EventID IS NULL OR (@Source='Mobile' AND @Admin=1) THROW 51800,'Invalid file event.',1;
 IF @OccurredAtUtc>DATEADD(minute,5,@Now) OR @OccurredAtUtc<DATEADD(day,-30,@Now) THROW 51800,'Invalid event time.',1;
 BEGIN TRY
 BEGIN TRAN;
 SELECT @Employee=Employee_Number FROM dbo.UsersMembers WITH(UPDLOCK,HOLDLOCK) WHERE ID=@Actor AND IsActive=1 AND ISNULL(IsDeleted,0)=0 AND (@Admin=0 OR Type=1);
 IF @@ROWCOUNT=0 THROW 51801,'Access denied.',1;
 IF @Source='Mobile' BEGIN
  SELECT @Device=s.DeviceID,@App=s.AppVersion FROM dbo.MobileApi_Sessions s JOIN dbo.MobileApi_Devices d ON d.ID=s.DeviceRegistrationID AND d.IsApproved=1
  JOIN dbo.UsersMembers u ON u.ID=s.UserID WHERE s.UserID=@Actor AND s.TokenHash=@TokenHash AND s.RevokedUtc IS NULL AND s.ExpiresUtc>@Now AND s.AbsoluteExpiresUtc>@Now
  AND s.PasswordFingerprint=HASHBYTES('SHA2_256',CONVERT(varbinary(max),u.Password));
  IF @@ROWCOUNT=0 THROW 51801,'Invalid device session.',1;
 END;
 SELECT @Version=Version,@Title=Title,@Allow=AllowDownload FROM dbo.Circulars WITH(HOLDLOCK) WHERE ID=@ID;
 IF @Version IS NULL OR (@Admin=0 AND NOT EXISTS(SELECT 1 FROM dbo.Circular_Visible(@Actor,@Now) WHERE ID=@ID)) THROW 51804,'Circular unavailable.',1;
 IF @ExpectedVersion IS NOT NULL AND (@ExpectedVersion<1 OR @ExpectedVersion<>@Version) THROW 51809,'Circular changed. Reopen before reading.',1;
 IF @Action='download' AND @Allow=0 THROW 51803,'Download is not permitted.',1;
 IF @Admin=1 AND @Action='view' SET @Action='preview';
 IF EXISTS(SELECT 1 FROM dbo.Circular_Logs WHERE UserID=@Actor AND EventID=@EventID AND (CircularID<>@ID OR Version<>@Version OR Action<>@Action OR Source<>@Source)) THROW 51809,'EventID already used for another operation.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.Circular_Logs WHERE UserID=@Actor AND EventID=@EventID)
 BEGIN
  INSERT dbo.Circular_Logs(CircularID,Version,TitleSnapshot,UserID,EmployeeNumber,Action,Source,EventID,OccurredAtUtc,DeviceID,AppVersion)
  VALUES(@ID,@Version,@Title,@Actor,@Employee,@Action,@Source,@EventID,@OccurredAtUtc,@Device,@App);
  IF @Admin=0 BEGIN
   UPDATE dbo.Circular_Reads SET LastReadUtc=@Now WHERE CircularID=@ID AND Version=@Version AND UserID=@Actor;
   IF @@ROWCOUNT=0 INSERT dbo.Circular_Reads VALUES(@ID,@Version,@Actor,@Now,@Now);
  END;
 END;
 SELECT FileName,FileBytes,FilePath,@Version Version FROM dbo.Circulars WHERE ID=@ID;
 COMMIT;
 END TRY BEGIN CATCH IF @@TRANCOUNT>0 ROLLBACK;THROW;END CATCH;
END;
GO
-- Optional reader version prevents a modal from pairing old metadata with a newer PDF.
-- Existing mobile/legacy callers omit it; receipts and audit remain unchanged.
ALTER PROCEDURE dbo.Customer_CircularFile @AccountID int,@Stamp uniqueidentifier,@ID int,@Action varchar(16),@EventID uniqueidentifier,@ExpectedVersion int=NULL AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 IF @Action NOT IN('view','download') OR @Action IS NULL OR @EventID IS NULL THROW 51800,'Invalid event.',1;
 BEGIN TRY BEGIN TRANSACTION; EXEC dbo.Customer_WriteCheck @AccountID,@Stamp;
 DECLARE @Version int,@Title nvarchar(250),@Allow bit;
 SELECT @Version=Version,@Title=Title,@Allow=AllowDownload FROM dbo.Circulars WITH(HOLDLOCK) WHERE ID=@ID;
 IF @Version IS NULL OR NOT EXISTS(SELECT 1 FROM dbo.Circular_CustomerVisible(@AccountID,SYSUTCDATETIME()) WHERE ID=@ID) THROW 51804,'Circular unavailable.',1;
 IF @ExpectedVersion IS NOT NULL AND (@ExpectedVersion<1 OR @ExpectedVersion<>@Version) THROW 51809,'Circular changed. Reopen before reading.',1;
 IF @Action='download' AND @Allow=0 THROW 51803,'Download denied.',1;
 IF EXISTS(SELECT 1 FROM dbo.Circular_CustomerLogs WHERE AccountID=@AccountID AND EventID=@EventID AND (CircularID<>@ID OR Version<>@Version OR Action<>@Action)) THROW 51809,'Event conflict.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.Circular_CustomerLogs WHERE AccountID=@AccountID AND EventID=@EventID)
 BEGIN
  INSERT dbo.Circular_CustomerLogs(CircularID,Version,AccountID,ActorName,TitleSnapshot,Action,EventID) SELECT @ID,@Version,@AccountID,Name_AR,@Title,@Action,@EventID FROM dbo.CRM_Accounts WHERE ID=@AccountID;
  UPDATE dbo.Circular_CustomerReads SET LastReadUtc=SYSUTCDATETIME() WHERE CircularID=@ID AND Version=@Version AND AccountID=@AccountID;
  IF @@ROWCOUNT=0 INSERT dbo.Circular_CustomerReads VALUES(@ID,@Version,@AccountID,SYSUTCDATETIME(),SYSUTCDATETIME());
  INSERT dbo.Customer_Portal_Activity(AccountID,Action,Entity,RecordID,Note) VALUES(@AccountID,'circular-'+@Action,N'Circulars',@ID,CONCAT(N'الإصدار ',@Version));
 END;
 SELECT FileName,FileBytes,FilePath,@Version Version FROM dbo.Circulars WHERE ID=@ID;
 COMMIT; END TRY BEGIN CATCH IF @@TRANCOUNT>0 ROLLBACK; THROW; END CATCH;
END;
GO
ALTER PROCEDURE dbo.Circular_Detail @Actor int,@ID int,@Admin bit=0
AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @Now datetime2(0)=SYSUTCDATETIME();
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND IsActive=1 AND ISNULL(IsDeleted,0)=0 AND (@Admin=0 OR Type=1)) THROW 51801,'Access denied.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.Circulars WHERE ID=@ID) OR (@Admin=0 AND NOT EXISTS(SELECT 1 FROM dbo.Circular_Visible(@Actor,@Now) WHERE ID=@ID)) THROW 51804,'Circular unavailable.',1;
 SELECT c.ID,c.Title,c.Summary,c.Title_EN,c.Summary_EN,c.BrandID,c.HasPeriod,c.CircularDate,c.StartUtc,c.EndUtc,c.IsEnabled,c.AllowDownload,c.Audience,c.FileName,
 COALESCE(c.FileSizeBytes,DATALENGTH(c.FileBytes)) FileSizeBytes,c.Version,c.CreatedUtc,c.ModifiedUtc,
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
GO
ALTER PROCEDURE dbo.Circular_List @Actor int,@Admin bit=0,@Search nvarchar(250)=N'',@UnreadOnly bit=0,@Page int=1,@PageSize int=20,@ReadState bit=NULL
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND IsActive=1 AND ISNULL(IsDeleted,0)=0 AND (@Admin=0 OR Type=1)) THROW 51801,'Access denied.',1;
 IF @Page<1 OR @Page>100000 OR @PageSize<1 OR @PageSize>100 THROW 51800,'Invalid paging.',1;
 DECLARE @Now datetime2(0)=SYSUTCDATETIME();
 SELECT c.ID,c.Title,c.Summary,c.Title_EN,c.Summary_EN,c.BrandID,c.HasPeriod,c.CircularDate,c.StartUtc,c.EndUtc,c.IsEnabled,c.AllowDownload,c.Audience,c.FileName,
 COALESCE(c.FileSizeBytes,DATALENGTH(c.FileBytes)) FileSizeBytes,c.Version,c.ModifiedUtc,
 CAST(CASE WHEN r.UserID IS NULL THEN 0 ELSE 1 END AS bit) IsRead,r.FirstReadUtc,r.LastReadUtc,
 CASE WHEN c.IsEnabled=0 THEN 'disabled' WHEN c.StartUtc>@Now THEN 'scheduled' WHEN c.EndUtc<=@Now THEN 'expired' ELSE 'active' END Status
 INTO #Items FROM dbo.Circulars c LEFT JOIN dbo.Circular_Reads r ON r.CircularID=c.ID AND r.Version=c.Version AND r.UserID=@Actor
 WHERE (@Admin=1 OR EXISTS(SELECT 1 FROM dbo.Circular_Visible(@Actor,@Now) v WHERE v.ID=c.ID))
 AND (@Search=N'' OR CHARINDEX(@Search,c.Title)>0 OR CHARINDEX(@Search,c.Summary)>0 OR CHARINDEX(@Search,c.Title_EN)>0 OR CHARINDEX(@Search,c.Summary_EN)>0);
 SELECT COUNT(*) Total,COALESCE(SUM(CASE WHEN IsRead=0 THEN 1 ELSE 0 END),0) Unread,COALESCE(SUM(CASE WHEN Status='active' THEN 1 ELSE 0 END),0) Active FROM #Items;
 SELECT COUNT(*) TotalItems FROM #Items WHERE (@UnreadOnly=0 OR IsRead=0) AND (@ReadState IS NULL OR IsRead=@ReadState);
 SELECT * FROM #Items WHERE (@UnreadOnly=0 OR IsRead=0) AND (@ReadState IS NULL OR IsRead=@ReadState) ORDER BY IsRead,CircularDate DESC,ID DESC OFFSET (@Page-1)*@PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END;
GO
