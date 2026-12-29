IF @@TRANCOUNT=0 THROW 51605,N'Run through the transactional deployment script.',1;
DECLARE @Lock int;
EXEC @Lock=sys.sp_getapplock @Resource=N'CRM_Write',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=15000;
IF @Lock<0 THROW 51605,N'CRM is busy.',1;
IF OBJECT_ID('dbo.SystemGuideCategories','U') IS NULL
 CREATE TABLE dbo.SystemGuideCategories(
  ID int IDENTITY PRIMARY KEY, NameAr nvarchar(200) NOT NULL, NameEn nvarchar(200) NOT NULL,
  SortOrder int NOT NULL CHECK(SortOrder>=0));
IF COL_LENGTH('dbo.SystemGuides','CategoryID') IS NULL
 ALTER TABLE dbo.SystemGuides ADD CategoryID int NULL REFERENCES dbo.SystemGuideCategories(ID);
GO
IF EXISTS(SELECT 1 FROM dbo.SystemGuides WHERE CategoryID IS NULL)
BEGIN
 DECLARE @General int;
 INSERT dbo.SystemGuideCategories(NameAr,NameEn,SortOrder) VALUES(N'عام',N'General',0);
 SET @General=CONVERT(int,SCOPE_IDENTITY());
 UPDATE dbo.SystemGuides SET CategoryID=@General WHERE CategoryID IS NULL;
END;
IF EXISTS(SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID('dbo.SystemGuides') AND name='CategoryID' AND is_nullable=1)
BEGIN
 ALTER TABLE dbo.SystemGuides ALTER COLUMN CategoryID int NOT NULL;
 CREATE INDEX IX_SystemGuides_CategoryOrder ON dbo.SystemGuides(CategoryID,SortOrder,ID);
END;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_Categories @ID int=NULL AS
 SELECT ID,NameAr,NameEn,SortOrder FROM dbo.SystemGuideCategories WHERE @ID IS NULL OR ID=@ID ORDER BY SortOrder,ID;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_CreateCategory
 @Actor int,@NameAr nvarchar(200),@NameEn nvarchar(200),@SortOrder int
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51604,N'هذه الإدارة لمدير النظام فقط.',1;
 IF NULLIF(TRIM(@NameAr),N'') IS NULL OR NULLIF(TRIM(@NameEn),N'') IS NULL OR @SortOrder<0
  THROW 51600,N'أدخل الاسمين والترتيب.',1;
 INSERT dbo.SystemGuideCategories(NameAr,NameEn,SortOrder) OUTPUT inserted.ID VALUES(@NameAr,@NameEn,@SortOrder);
END;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_List @CategoryID int AS
 SELECT g.ID,g.SortOrder,g.NameAr,g.NameEn,g.SummaryAr,g.SummaryEn,g.DetailsAr,g.DetailsEn,b.Title_Ar Brand
 FROM dbo.SystemGuides g JOIN dbo.Brands b ON b.ID=g.BrandID WHERE g.CategoryID=@CategoryID ORDER BY g.SortOrder,g.ID;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_MediaList @CategoryID int AS
 SELECT m.ID,m.GuideID,m.FileName,m.MediaType FROM dbo.SystemGuideMedia m
 JOIN dbo.SystemGuides g ON g.ID=m.GuideID WHERE g.CategoryID=@CategoryID ORDER BY m.ID;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_Create
 @Actor int,@CategoryID int,@BrandID int,@SortOrder int,@NameAr nvarchar(200),@NameEn nvarchar(200),
 @SummaryAr nvarchar(2000),@SummaryEn nvarchar(2000),@DetailsAr nvarchar(max),@DetailsEn nvarchar(max)
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51604,N'هذه الإدارة لمدير النظام فقط.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.Brands WITH (UPDLOCK,HOLDLOCK) WHERE ID=@BrandID AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51600,N'اختر علامة تجارية فعالة.',1;
 IF NULLIF(TRIM(@NameAr),N'') IS NULL OR NULLIF(TRIM(@NameEn),N'') IS NULL OR @SortOrder<0
  THROW 51600,N'أدخل الاسمين والترتيب.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.SystemGuideCategories WHERE ID=@CategoryID) THROW 51600,N'التصنيف غير موجود.',1;
 INSERT dbo.SystemGuides(CategoryID,BrandID,SortOrder,NameAr,NameEn,SummaryAr,SummaryEn,DetailsAr,DetailsEn,AddedBy)
 VALUES(@CategoryID,@BrandID,@SortOrder,@NameAr,@NameEn,@SummaryAr,@SummaryEn,@DetailsAr,@DetailsEn,@Actor);
 SELECT CONVERT(int,SCOPE_IDENTITY());
END;
GO
