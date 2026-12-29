-- Run after the circular audience migrations. Existing files and logs are retained.
SET XACT_ABORT ON;
IF OBJECT_ID(N'dbo.Circular_VersionFiles', N'U') IS NULL
 CREATE TABLE dbo.Circular_VersionFiles(
  CircularID int NOT NULL REFERENCES dbo.Circulars(ID),
  FileHash binary(32) NOT NULL,
  FileBytes varbinary(max) NOT NULL,
  PRIMARY KEY(CircularID,FileHash)
 );
IF OBJECT_ID(N'dbo.Circular_Versions', N'U') IS NULL
 CREATE TABLE dbo.Circular_Versions(
  CircularID int NOT NULL,
  Version int NOT NULL,
  BrandID int NULL,
  Title nvarchar(250) NOT NULL, Title_EN nvarchar(250) NULL,
  Summary nvarchar(2000) NOT NULL, Summary_EN nvarchar(2000) NULL,
  CircularDate date NOT NULL,
  FileName nvarchar(250) NOT NULL, FileHash binary(32) NOT NULL,
  ModifiedBy int NOT NULL, ModifiedUtc datetime2(0) NOT NULL,
  RestoredFromVersion int NULL,
  PRIMARY KEY(CircularID,Version),
  FOREIGN KEY(CircularID,FileHash) REFERENCES dbo.Circular_VersionFiles(CircularID,FileHash)
 );
GO
CREATE OR ALTER TRIGGER dbo.Circular_CaptureVersion ON dbo.Circulars
AFTER INSERT, UPDATE
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT UPDATE(Version) RETURN;

 DECLARE @Capture TABLE(CircularID int PRIMARY KEY,Version int,FileHash binary(32));
 INSERT @Capture
 SELECT i.ID,i.Version,HASHBYTES('SHA2_256',i.FileBytes)
 FROM inserted i
 WHERE NOT EXISTS(SELECT 1 FROM dbo.Circular_Versions v WHERE v.CircularID=i.ID AND v.Version=i.Version);

 INSERT dbo.Circular_VersionFiles(CircularID,FileHash,FileBytes)
 SELECT c.CircularID,c.FileHash,i.FileBytes FROM @Capture c JOIN inserted i ON i.ID=c.CircularID
 WHERE NOT EXISTS(SELECT 1 FROM dbo.Circular_VersionFiles f WHERE f.CircularID=c.CircularID AND f.FileHash=c.FileHash);

 INSERT dbo.Circular_Versions(CircularID,Version,BrandID,Title,Title_EN,Summary,Summary_EN,CircularDate,FileName,FileHash,ModifiedBy,ModifiedUtc)
 SELECT i.ID,i.Version,i.BrandID,i.Title,i.Title_EN,i.Summary,i.Summary_EN,i.CircularDate,i.FileName,c.FileHash,i.ModifiedBy,i.ModifiedUtc
 FROM inserted i JOIN @Capture c ON c.CircularID=i.ID;
END;
GO
-- Backfill only the live versions without rewriting existing circulars.
INSERT dbo.Circular_VersionFiles(CircularID,FileHash,FileBytes)
SELECT c.ID,h.FileHash,c.FileBytes
FROM dbo.Circulars c CROSS APPLY (SELECT CONVERT(binary(32),HASHBYTES('SHA2_256',c.FileBytes)) FileHash) h
WHERE NOT EXISTS(SELECT 1 FROM dbo.Circular_Versions v WHERE v.CircularID=c.ID AND v.Version=c.Version)
 AND NOT EXISTS(SELECT 1 FROM dbo.Circular_VersionFiles f WHERE f.CircularID=c.ID AND f.FileHash=h.FileHash);
INSERT dbo.Circular_Versions(CircularID,Version,BrandID,Title,Title_EN,Summary,Summary_EN,CircularDate,FileName,FileHash,ModifiedBy,ModifiedUtc)
SELECT c.ID,c.Version,c.BrandID,c.Title,c.Title_EN,c.Summary,c.Summary_EN,c.CircularDate,c.FileName,
 CONVERT(binary(32),HASHBYTES('SHA2_256',c.FileBytes)),c.ModifiedBy,c.ModifiedUtc
FROM dbo.Circulars c
WHERE NOT EXISTS(SELECT 1 FROM dbo.Circular_Versions v WHERE v.CircularID=c.ID AND v.Version=c.Version);
GO
CREATE OR ALTER PROCEDURE dbo.Circular_VersionHistory @Actor int,@ID int
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51801,'Administrator required.',1;
 DECLARE @Current int,@Brand int;
 SELECT @Current=Version,@Brand=BrandID FROM dbo.Circulars WHERE ID=@ID;
 IF @Current IS NULL THROW 51804,'Circular unavailable.',1;

 SELECT @Current CurrentVersion;
 ;WITH Logged AS (
  SELECT Version,MIN(RecordedUtc) RecordedUtc FROM dbo.Circular_Logs WHERE CircularID=@ID GROUP BY Version
 ), Versions AS (
  SELECT Version FROM dbo.Circular_Versions WHERE CircularID=@ID
  UNION SELECT Version FROM Logged
 )
 SELECT x.Version,COALESCE(v.Title,l.TitleSnapshot) Title,v.Title_EN,v.FileName,
  COALESCE(v.ModifiedUtc,g.RecordedUtc) RecordedUtc,v.RestoredFromVersion,
  CONVERT(bit,CASE WHEN x.Version=@Current THEN 1 ELSE 0 END) IsCurrent,
  CONVERT(bit,CASE WHEN v.Version IS NOT NULL THEN 1 ELSE 0 END) HasSnapshot,
  CONVERT(bit,CASE WHEN v.Version<@Current AND v.BrandID=@Brand THEN 1 ELSE 0 END) CanRestore
 FROM Versions x LEFT JOIN dbo.Circular_Versions v ON v.CircularID=@ID AND v.Version=x.Version
 LEFT JOIN Logged g ON g.Version=x.Version
 OUTER APPLY (SELECT TOP(1) TitleSnapshot FROM dbo.Circular_Logs WHERE CircularID=@ID AND Version=x.Version ORDER BY ID) l
 ORDER BY x.Version DESC;
END;
GO
CREATE OR ALTER PROCEDURE dbo.Circular_RestoreVersion @Actor int,@ID int,@ExpectedVersion int,@FromVersion int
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
   CircularDate=v.CircularDate,FileName=v.FileName,FileBytes=f.FileBytes,Version=@Next,ModifiedBy=@Actor,ModifiedUtc=@Now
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
CREATE OR ALTER PROCEDURE dbo.Circular_VersionLogs @Actor int,@ID int,@Version int,@Page int=1
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51801,'Administrator required.',1;
 IF @Page<1 OR @Page>100000 OR @Version<1 THROW 51800,'Invalid log request.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.Circulars WHERE ID=@ID AND Version>=@Version) THROW 51804,'Circular unavailable.',1;
 SELECT l.ID,l.Version,
  CAST(CASE WHEN l.Action='update' AND v.RestoredFromVersion IS NOT NULL THEN 'restore' ELSE l.Action END AS varchar(16)) Action,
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
