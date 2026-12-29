-- Apply after News/002_BilingualDetails and CRM/022_CRM_MultiBrand_Content.
-- Existing news starts at version 1 and retains its existing visibility.
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF COL_LENGTH('dbo.News','PublishStartUtc') IS NULL
 ALTER TABLE dbo.News ADD PublishStartUtc datetime2(0) NULL, PublishEndUtc datetime2(0) NULL;
IF COL_LENGTH('dbo.News','VersionNumber') IS NULL
 ALTER TABLE dbo.News ADD VersionNumber int NOT NULL CONSTRAINT DF_News_VersionNumber DEFAULT (1);
GO
IF OBJECT_ID('dbo.CK_News_PublishWindow','C') IS NULL
 ALTER TABLE dbo.News ADD CONSTRAINT CK_News_PublishWindow CHECK (
  (PublishStartUtc IS NULL AND PublishEndUtc IS NULL) OR
  (PublishStartUtc IS NOT NULL AND PublishEndUtc IS NOT NULL AND PublishEndUtc>PublishStartUtc));
IF OBJECT_ID('dbo.News_Versions','U') IS NULL
 CREATE TABLE dbo.News_Versions(
  NewsID int NOT NULL, VersionNumber int NOT NULL,
  TitleAr nvarchar(max) NULL, TitleEn nvarchar(max) NULL, BriefAr nvarchar(max) NULL, BriefEn nvarchar(max) NULL,
  DetailsAr nvarchar(max) NULL, DetailsEn nvarchar(max) NULL, Image nvarchar(max) NULL, NewsDate datetime NULL, ItemOrder int NULL,
  BrandID int NULL, IsActive bit NULL, PublishStartUtc datetime2(0) NULL, PublishEndUtc datetime2(0) NULL,
  SavedAtUtc datetime2(0) NOT NULL CONSTRAINT DF_News_Versions_SavedAt DEFAULT(SYSUTCDATETIME()),
  CONSTRAINT PK_News_Versions PRIMARY KEY (NewsID,VersionNumber)
 );
IF OBJECT_ID('dbo.News_Audit','U') IS NULL
 CREATE TABLE dbo.News_Audit(
  AuditID bigint IDENTITY(1,1) PRIMARY KEY, NewsID int NOT NULL, VersionNumber int NOT NULL,
  ActionName varchar(12) NOT NULL, ActorID int NOT NULL, SourceVersion int NULL,
  OccurredAtUtc datetime2(0) NOT NULL CONSTRAINT DF_News_Audit_OccurredAt DEFAULT(SYSUTCDATETIME()),
  CONSTRAINT CK_News_Audit_Action CHECK (ActionName IN ('create','update','restore','delete'))
 );
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.News_Audit') AND name='IX_News_Audit_News')
 CREATE INDEX IX_News_Audit_News ON dbo.News_Audit(NewsID,AuditID DESC);

INSERT dbo.News_Versions(NewsID,VersionNumber,TitleAr,TitleEn,BriefAr,BriefEn,DetailsAr,DetailsEn,Image,NewsDate,ItemOrder,BrandID,IsActive,PublishStartUtc,PublishEndUtc)
SELECT PID,VersionNumber,Title_AR,Title_En,Brief_Ar,Brief_En,Details,Details_EN,Image,[Date],Item_Order,Brand_ID,IsActive,PublishStartUtc,PublishEndUtc
FROM dbo.News n
WHERE ISNULL(n.IsDeleted,0)=0 AND NOT EXISTS(SELECT 1 FROM dbo.News_Versions v WHERE v.NewsID=n.PID AND v.VersionNumber=n.VersionNumber);
GO

IF OBJECT_ID('dbo.News_RecordChange','P') IS NULL EXEC(N'CREATE PROCEDURE dbo.News_RecordChange AS RETURN;');
GO
ALTER PROCEDURE dbo.News_RecordChange
 @ID int,@Actor int,@Action varchar(12),@SourceVersion int=NULL
AS
BEGIN
 SET NOCOUNT ON;
 IF @@TRANCOUNT=0 THROW 51954,'News write transaction required.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51950,'Administrator required.',1;
 IF @Action<>'delete'
  INSERT dbo.News_Versions(NewsID,VersionNumber,TitleAr,TitleEn,BriefAr,BriefEn,DetailsAr,DetailsEn,Image,NewsDate,ItemOrder,BrandID,IsActive,PublishStartUtc,PublishEndUtc)
  SELECT PID,VersionNumber,Title_AR,Title_En,Brief_Ar,Brief_En,Details,Details_EN,Image,[Date],Item_Order,Brand_ID,IsActive,PublishStartUtc,PublishEndUtc
  FROM dbo.News WHERE PID=@ID;
 INSERT dbo.News_Audit(NewsID,VersionNumber,ActionName,ActorID,SourceVersion)
 SELECT PID,VersionNumber,@Action,@Actor,@SourceVersion FROM dbo.News WHERE PID=@ID;
END;
GO

IF OBJECT_ID('dbo.News_Published','V') IS NULL EXEC(N'CREATE VIEW dbo.News_Published AS SELECT PID FROM dbo.News WHERE 1=0;');
GO
ALTER VIEW dbo.News_Published
AS
 SELECT n.* FROM dbo.News n
 WHERE n.IsActive=1 AND ISNULL(n.IsDeleted,0)=0
 AND (n.PublishStartUtc IS NULL OR (n.PublishStartUtc<=SYSUTCDATETIME() AND n.PublishEndUtc>SYSUTCDATETIME()));
GO

IF OBJECT_ID('dbo.Customer_News','P') IS NULL EXEC(N'CREATE PROCEDURE dbo.Customer_News AS RETURN;');
GO
ALTER PROCEDURE dbo.Customer_News @AccountID int,@Stamp uniqueidentifier,@ID int=NULL AS
BEGIN
 SET NOCOUNT ON;SET XACT_ABORT ON;
 BEGIN TRY BEGIN TRAN;
 EXEC dbo.Customer_WriteCheck @AccountID,@Stamp;

 IF @ID IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.News_Published News WITH(HOLDLOCK) WHERE PID=@ID AND IsActive=1 AND ISNULL(IsDeleted,0)=0 AND EXISTS(SELECT 1 FROM dbo.CRM_Account_Brands ab JOIN dbo.Brands b ON b.ID=ab.Brand_ID AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0 WHERE ab.Account_ID=@AccountID AND ab.Brand_ID=News.Brand_ID))
  THROW 51912,N'الخبر غير متاح.',1;
 SELECT n.PID,n.Title_AR,n.Title_En,n.Brief_Ar,n.Brief_En,n.Image,n.[Date],n.Brand_ID,b.Title_Ar Brand_Name,b.Title_En Brand_Name_EN,CASE WHEN @ID IS NULL THEN NULL ELSE n.Details END Details,CASE WHEN @ID IS NULL THEN NULL ELSE n.Details_EN END Details_EN
 FROM dbo.News_Published n WITH(HOLDLOCK) JOIN dbo.Brands b ON b.ID=n.Brand_ID AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0 WHERE n.IsActive=1 AND ISNULL(n.IsDeleted,0)=0 AND (@ID IS NULL OR PID=@ID) AND EXISTS(SELECT 1 FROM dbo.CRM_Account_Brands ab WHERE ab.Account_ID=@AccountID AND ab.Brand_ID=n.Brand_ID)
 ORDER BY n.Item_Order,n.[Date] DESC,n.PID DESC;
 INSERT dbo.Customer_Portal_Activity(AccountID,Action,Entity,RecordID,Note)
 VALUES(@AccountID,CASE WHEN @ID IS NULL THEN 'news-list' ELSE 'news-details' END,N'News',@ID,CASE WHEN @ID IS NULL THEN N'عرض أخبار العلامة التجارية' ELSE N'عرض تفاصيل خبر العلامة التجارية' END);
 COMMIT;
 END TRY BEGIN CATCH IF XACT_STATE()<>0 ROLLBACK;THROW;END CATCH;
END;
GO

IF OBJECT_ID('dbo.EmployeePortal_News','P') IS NULL EXEC(N'CREATE PROCEDURE dbo.EmployeePortal_News AS RETURN;');
GO
ALTER PROCEDURE dbo.EmployeePortal_News @Actor int,@ID int=NULL
AS BEGIN SET NOCOUNT ON;
 DECLARE @Brand int;
 SELECT @Brand=Brand_ID FROM dbo.UsersMembers WHERE ID=@Actor AND IsActive=1 AND ISNULL(IsDeleted,0)=0;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND IsActive=1 AND ISNULL(IsDeleted,0)=0) THROW 51912,'Employee access denied.',1;
 IF @ID IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.News_Published n JOIN dbo.Brands b ON b.ID=n.Brand_ID AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0 WHERE n.PID=@ID AND n.Brand_ID=@Brand AND n.IsActive=1 AND ISNULL(n.IsDeleted,0)=0) THROW 51912,'News unavailable.',1;
 SELECT n.PID,n.Title_AR,n.Title_En,n.Brief_Ar,n.Brief_En,n.Image,n.[Date],n.Brand_ID,b.Title_Ar Brand_Name,
        CASE WHEN @ID IS NOT NULL THEN n.Details END Details,CASE WHEN @ID IS NOT NULL THEN n.Details_EN END Details_EN
 FROM dbo.News_Published n JOIN dbo.Brands b ON b.ID=n.Brand_ID AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0
 WHERE n.Brand_ID=@Brand AND (@ID IS NULL OR n.PID=@ID) ORDER BY n.Item_Order,n.[Date] DESC,n.PID DESC;
END;
GO

IF OBJECT_ID('dbo.MobileApi_News','P') IS NULL EXEC(N'CREATE PROCEDURE dbo.MobileApi_News AS RETURN;');
GO
ALTER PROCEDURE dbo.MobileApi_News @Actor int,@BrandID int
AS BEGIN SET NOCOUNT ON;SET XACT_ABORT ON;
 BEGIN TRY BEGIN TRAN;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WITH(HOLDLOCK) WHERE ID=@Actor AND IsActive=1 AND ISNULL(IsDeleted,0)=0 AND Brand_ID=@BrandID)
  OR NOT EXISTS(SELECT 1 FROM dbo.Brands WITH(HOLDLOCK) WHERE ID=@BrandID AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51953,'Brand access denied.',1;
 SELECT PID,Title_AR,Title_En,Brief_Ar,Brief_En,Details,Image,[Date],Item_Order,AddedUser,AddedDate,ModifyUser,ModifyDate,IsDeleted,IsActive,Brand_ID
 FROM dbo.News_Published WHERE Brand_ID=@BrandID AND IsActive=1 AND ISNULL(IsDeleted,0)=0 ORDER BY Item_Order,[Date] DESC,PID DESC;
 COMMIT;
 END TRY BEGIN CATCH IF @@TRANCOUNT>0 ROLLBACK;THROW;END CATCH;
END;
GO

COMMIT TRANSACTION;
GO
