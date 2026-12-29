IF @@TRANCOUNT=0 THROW 51605,N'Run through the transactional deployment script.',1;
DECLARE @Lock int;
EXEC @Lock=sys.sp_getapplock @Resource=N'CRM_Write',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=15000;
IF @Lock<0 THROW 51605,N'CRM is busy.',1;
IF OBJECT_ID('dbo.SystemGuides','U') IS NULL
BEGIN
 CREATE TABLE dbo.SystemGuides(
  ID int IDENTITY PRIMARY KEY, BrandID int NOT NULL REFERENCES dbo.Brands(ID),
  SortOrder int NOT NULL CHECK(SortOrder>=0), NameAr nvarchar(200) NOT NULL, NameEn nvarchar(200) NOT NULL,
  SummaryAr nvarchar(2000) NOT NULL, SummaryEn nvarchar(2000) NOT NULL,
  DetailsAr nvarchar(max) NOT NULL, DetailsEn nvarchar(max) NOT NULL,
  AddedBy int NOT NULL REFERENCES dbo.UsersMembers(ID), AddedUtc datetime2 NOT NULL DEFAULT SYSUTCDATETIME());
 CREATE TABLE dbo.SystemGuideMedia(
  ID int IDENTITY PRIMARY KEY, GuideID int NOT NULL REFERENCES dbo.SystemGuides(ID),
  FileName nvarchar(255) NOT NULL, MediaType varchar(30) NOT NULL CHECK(MediaType IN ('image/jpeg','image/png','video/mp4','video/webm')),
  Payload varbinary(max) NOT NULL CHECK(DATALENGTH(Payload) BETWEEN 1 AND 52428800));
 CREATE INDEX IX_SystemGuideMedia_Guide ON dbo.SystemGuideMedia(GuideID,ID);
END;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_Brands AS
 SELECT ID,Title_Ar FROM dbo.Brands WHERE IsActive=1 AND ISNULL(IsDeleted,0)=0 ORDER BY Title_Ar,ID;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_List AS
 SELECT g.ID,g.SortOrder,g.NameAr,g.NameEn,g.SummaryAr,g.SummaryEn,g.DetailsAr,g.DetailsEn,b.Title_Ar Brand
 FROM dbo.SystemGuides g JOIN dbo.Brands b ON b.ID=g.BrandID ORDER BY g.SortOrder,g.ID;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_MediaList AS
 SELECT ID,GuideID,FileName FROM dbo.SystemGuideMedia ORDER BY ID;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_GetMedia @ID int AS
 SELECT FileName,MediaType,Payload FROM dbo.SystemGuideMedia WHERE ID=@ID;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_Create
 @Actor int,@BrandID int,@SortOrder int,@NameAr nvarchar(200),@NameEn nvarchar(200),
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
 INSERT dbo.SystemGuides(BrandID,SortOrder,NameAr,NameEn,SummaryAr,SummaryEn,DetailsAr,DetailsEn,AddedBy)
 VALUES(@BrandID,@SortOrder,@NameAr,@NameEn,@SummaryAr,@SummaryEn,@DetailsAr,@DetailsEn,@Actor);
 SELECT CONVERT(int,SCOPE_IDENTITY());
END;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_AddMedia
 @GuideID int,@FileName nvarchar(255),@MediaType varchar(30),@Payload varbinary(max)
AS
 INSERT dbo.SystemGuideMedia(GuideID,FileName,MediaType,Payload) VALUES(@GuideID,@FileName,@MediaType,@Payload);
GO
CREATE OR ALTER PROCEDURE dbo.CRM_Overview_Extensions @Actor_ID int AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor_ID AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51200,N'هذه الإدارة لمدير النظام فقط.',1;
 SELECT (SELECT COUNT_BIG(*) FROM dbo.CRM_Contract_Types WHERE Is_Deleted=0) Contract_Types,
        (SELECT COUNT_BIG(*) FROM dbo.CRM_Payment_Methods WHERE Is_Deleted=0) Payment_Methods;
END;
GO
DECLARE @Retired table(ID int PRIMARY KEY);
INSERT @Retired SELECT object_id FROM sys.objects
WHERE schema_id=SCHEMA_ID('dbo') AND type IN ('U','P','V','FN','IF','TF')
AND (name LIKE 'CRM[_]%WorkGuide%' OR name LIKE 'Customer[_]WorkGuide[_]%');
IF EXISTS (
 SELECT 1 FROM sys.sql_expression_dependencies d JOIN @Retired r ON r.ID=d.referenced_id
 WHERE NOT EXISTS(SELECT 1 FROM @Retired x WHERE x.ID=d.referencing_id)
 AND NOT EXISTS(SELECT 1 FROM sys.objects o JOIN @Retired x ON x.ID=o.parent_object_id WHERE o.object_id=d.referencing_id)
)
 THROW 51605,N'Unexpected consumer of the retired CRM guide objects.',1;
DECLARE @drop nvarchar(max);
SELECT @drop=STRING_AGG(CONVERT(nvarchar(max),
 CASE type WHEN 'P' THEN 'DROP PROCEDURE ' WHEN 'V' THEN 'DROP VIEW ' ELSE 'DROP FUNCTION ' END
 + QUOTENAME(SCHEMA_NAME(schema_id))+'.'+QUOTENAME(name)+';'),CHAR(10))
FROM sys.objects JOIN @Retired ON ID=object_id WHERE type<>'U';
IF @drop IS NOT NULL EXEC sys.sp_executesql @drop;
DROP TABLE IF EXISTS dbo.CRM_WorkGuide_AccessState, dbo.CRM_WorkGuide_Access, dbo.CRM_WorkGuide_ItemCategories;
DROP TABLE IF EXISTS dbo.CRM_WorkGuide_Items, dbo.CRM_WorkGuide_Categories;
IF OBJECT_ID('dbo.CRM_Activity_Logs','U') IS NOT NULL
 DELETE dbo.CRM_Activity_Logs WHERE Entity IN ('WorkGuide_Items','WorkGuide_Categories','WorkGuide_Permissions');
IF OBJECT_ID('dbo.Customer_Portal_Activity','U') IS NOT NULL
 DELETE dbo.Customer_Portal_Activity WHERE Entity IN ('WorkGuide_Items','WorkGuide_Categories','WorkGuide_Permissions')
 OR Action IN ('guide-list','guide-view','guide-details','guide-download');
GO
