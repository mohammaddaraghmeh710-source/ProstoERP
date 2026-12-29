-- Run after 008_FileManagerStorage.sql. Archiving never removes files or history.
IF COL_LENGTH('dbo.Circulars','IsArchived') IS NULL
 ALTER TABLE dbo.Circulars ADD IsArchived bit NOT NULL CONSTRAINT DF_Circulars_Archived DEFAULT(0);
GO
IF OBJECT_ID('dbo.CK_Circulars_Archived','C') IS NULL
 ALTER TABLE dbo.Circulars ADD CONSTRAINT CK_Circulars_Archived CHECK (IsArchived=0 OR IsEnabled=0);
GO
IF COL_LENGTH('dbo.Circular_Logs','ArchiveChange') IS NULL ALTER TABLE dbo.Circular_Logs ADD ArchiveChange bit NULL;
GO
IF OBJECT_ID('dbo.Circular_SetArchive','P') IS NULL EXEC('CREATE PROCEDURE dbo.Circular_SetArchive AS RETURN');
GO
ALTER PROCEDURE dbo.Circular_SetArchive @Actor int,@ID int,@ExpectedVersion int,@Archive bit AS
BEGIN
 SET NOCOUNT ON;
 SET XACT_ABORT ON;
 BEGIN TRY
  BEGIN TRANSACTION;
  IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WITH(HOLDLOCK) WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
   THROW 51801,'Administrator required.',1;
  DECLARE @Now datetime2(0)=SYSUTCDATETIME();
  UPDATE dbo.Circulars SET IsArchived=@Archive,IsEnabled=0,Version=Version+1,ModifiedBy=@Actor,ModifiedUtc=@Now
   WHERE ID=@ID AND Version=@ExpectedVersion AND IsArchived<>@Archive;
  IF @@ROWCOUNT<>1 THROW 51809,'Circular changed. Reload the list.',1;
  INSERT dbo.Circular_Logs(CircularID,Version,TitleSnapshot,UserID,EmployeeNumber,Action,Source,EventID,ArchiveChange)
   SELECT c.ID,c.Version,c.Title,@Actor,u.Employee_Number,'update','Portal',NEWID(),@Archive
   FROM dbo.Circulars c JOIN dbo.UsersMembers u ON u.ID=@Actor WHERE c.ID=@ID;
  UPDATE dbo.Circular_Mail SET Status='cancelled',CompletedUtc=@Now,ErrorCode='SUPERSEDED' WHERE CircularID=@ID AND Status='pending';
  COMMIT;
  SELECT @ID ID;
 END TRY
 BEGIN CATCH
  IF @@TRANCOUNT>0 ROLLBACK;
  THROW;
 END CATCH
END;
GO
-- Prevent stale editor, toggle and restore calls from modifying archived records.
IF OBJECT_ID('dbo.Circular_ArchiveGuard','TR') IS NULL EXEC('CREATE TRIGGER dbo.Circular_ArchiveGuard ON dbo.Circulars AFTER UPDATE AS RETURN');
GO
ALTER TRIGGER dbo.Circular_ArchiveGuard ON dbo.Circulars AFTER UPDATE AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS(SELECT 1 FROM inserted i INNER JOIN deleted d ON d.ID=i.ID WHERE d.IsArchived=1 AND i.IsArchived=1)
  THROW 51809,'Restore the archived circular first.',1;
END;
GO
ALTER PROCEDURE dbo.Circular_AdminData @Actor int,@Mode varchar(10)='list',@ID int=0,@Page int=1 AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0) THROW 51801,'Administrator required.',1;
 IF @Mode='list' BEGIN
  SELECT c.ID,c.IsArchived,c.BrandID,b.Title_Ar BrandName,c.Title,c.Title_EN,c.Summary,c.Summary_EN,c.CircularDate,c.HasPeriod,c.StartUtc,c.EndUtc,c.IsEnabled,c.AllowDownload,c.Audience,c.FileName,c.Version,
   CASE WHEN c.IsEnabled=0 THEN 'disabled' WHEN c.StartUtc>SYSUTCDATETIME() THEN 'scheduled' WHEN c.EndUtc<=SYSUTCDATETIME() THEN 'expired' ELSE 'active' END Status,
   (SELECT COUNT(*) FROM dbo.Circular_Reads r WHERE r.CircularID=c.ID AND r.Version=c.Version)+(SELECT COUNT(*) FROM dbo.Circular_CustomerReads r WHERE r.CircularID=c.ID AND r.Version=c.Version) ReadCount,
   (SELECT COUNT(*) FROM dbo.Circular_Mail m WHERE m.CircularID=c.ID AND m.Version=c.Version AND m.Status='submitted') MailSubmitted,
   (SELECT COUNT(*) FROM dbo.Circular_Mail m WHERE m.CircularID=c.ID AND m.Version=c.Version AND m.Status IN('failed','unknown')) MailFailed
  FROM dbo.Circulars c LEFT JOIN dbo.Brands b ON b.ID=c.BrandID ORDER BY c.CircularDate DESC,c.ID DESC;
  RETURN;
 END;
 IF @Mode='editor' BEGIN
  SELECT ID,BrandID,Title,Title_EN,Summary,Summary_EN,CircularDate,HasPeriod,StartUtc,EndUtc,IsEnabled,AllowDownload,Audience,FileName,Version FROM dbo.Circulars WHERE ID=@ID AND IsArchived=0;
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
  SELECT l.ID,l.Version,l.TitleSnapshot,CAST(CASE WHEN l.ArchiveChange=1 THEN 'archive' WHEN l.ArchiveChange=0 THEN 'unarchive' ELSE l.Action END AS varchar(16)) Action,CAST(l.Source AS varchar(20)) Source,l.RecordedUtc,CAST(u.FullName_Ar AS nvarchar(500)) ActorName,'employee' ActorKind,l.UserID ActorID,l.EmployeeNumber,l.DeviceID,l.AppVersion,l.OccurredAtUtc,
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

ALTER PROCEDURE dbo.Circular_VersionLogs @Actor int,@ID int,@Version int,@Page int=1
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51801,'Administrator required.',1;
 IF @Page<1 OR @Page>100000 OR @Version<1 THROW 51800,'Invalid log request.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.Circulars WHERE ID=@ID AND Version>=@Version) THROW 51804,'Circular unavailable.',1;
 SELECT l.ID,l.Version,
  CAST(CASE WHEN l.ArchiveChange=1 THEN 'archive' WHEN l.ArchiveChange=0 THEN 'unarchive' WHEN l.Action='update' AND v.RestoredFromVersion IS NOT NULL THEN 'restore' ELSE l.Action END AS varchar(16)) Action,
  CAST(l.Source AS varchar(20)) Source,l.RecordedUtc,CAST(u.FullName_Ar AS nvarchar(500)) ActorName,
  CAST('employee' AS varchar(16)) ActorKind,l.UserID ActorID,l.EmployeeNumber,l.DeviceID,l.AppVersion,l.OccurredAtUtc,
  CAST(NULL AS varchar(16)) MailStatus,CAST(NULL AS varchar(40)) ErrorCode
 INTO #VersionLogs FROM dbo.Circular_Logs l JOIN dbo.UsersMembers u ON u.ID=l.UserID
 LEFT JOIN dbo.Circular_Versions v ON v.CircularID=l.CircularID AND v.Version=l.Version
 WHERE l.CircularID=@ID AND l.Version=@Version;
 INSERT #VersionLogs
 SELECT ID,Version,Action,'CustomerPortal',RecordedUtc,ActorName,'customer',AccountID,NULL,NULL,NULL,NULL,NULL,NULL
 FROM dbo.Circular_CustomerLogs WHERE CircularID=@ID AND Version=@Version;
 INSERT #VersionLogs
 SELECT m.ID,m.Version,'email','Service',COALESCE(m.CompletedUtc,m.ClaimedUtc,n.CreatedUtc),COALESCE(u.FullName_Ar,a.Name_AR),
  m.RecipientKind,m.RecipientID,u.Employee_Number,NULL,NULL,NULL,m.Status,m.ErrorCode
 FROM dbo.Circular_Mail m JOIN dbo.Circular_Notices n ON n.CircularID=m.CircularID AND n.Version=m.Version AND n.RecipientKind=m.RecipientKind AND n.RecipientID=m.RecipientID
 LEFT JOIN dbo.UsersMembers u ON m.RecipientKind='employee' AND u.ID=m.RecipientID
 LEFT JOIN dbo.CRM_Accounts a ON m.RecipientKind='customer' AND a.ID=m.RecipientID WHERE m.CircularID=@ID AND m.Version=@Version;
 SELECT COUNT(*) Total FROM #VersionLogs;
 SELECT * FROM #VersionLogs ORDER BY RecordedUtc DESC,Source,ID DESC OFFSET (@Page-1)*50 ROWS FETCH NEXT 50 ROWS ONLY;
END;

GO
