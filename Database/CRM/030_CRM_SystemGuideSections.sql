IF @@TRANCOUNT=0 THROW 51605,N'Run through the transactional deployment script.',1;
IF OBJECT_ID('dbo.SystemGuideSections','U') IS NULL
BEGIN
 CREATE TABLE dbo.SystemGuideSections(
  ID int IDENTITY PRIMARY KEY, GuideID int NOT NULL REFERENCES dbo.SystemGuides(ID),
  TitleAr nvarchar(200) NOT NULL, TitleEn nvarchar(200) NOT NULL,
  DetailsAr nvarchar(max) NOT NULL, DetailsEn nvarchar(max) NOT NULL,
  CONSTRAINT UQ_SystemGuideSections_Guide UNIQUE(GuideID,ID));
END;
IF COL_LENGTH('dbo.SystemGuideMedia','SectionID') IS NULL
BEGIN
 ALTER TABLE dbo.SystemGuideMedia ADD SectionID int NULL;
 ALTER TABLE dbo.SystemGuideMedia ADD CONSTRAINT FK_SystemGuideMedia_Section
  FOREIGN KEY(GuideID,SectionID) REFERENCES dbo.SystemGuideSections(GuideID,ID);
END;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_Get @ID int,@CategoryID int=NULL AS
 SELECT ID,CategoryID,NameAr,NameEn,SortOrder FROM dbo.SystemGuides
 WHERE ID=@ID AND (@CategoryID IS NULL OR CategoryID=@CategoryID);
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_UpdateBasic
 @Actor int,@CategoryID int,@ID int,@NameAr nvarchar(200),@NameEn nvarchar(200),@SortOrder int
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51604,N'هذه الإدارة لمدير النظام فقط.',1;
 IF NULLIF(TRIM(@NameAr),N'') IS NULL OR NULLIF(TRIM(@NameEn),N'') IS NULL OR @SortOrder IS NULL OR @SortOrder<0
  THROW 51600,N'أدخل الاسمين والترتيب.',1;
 UPDATE dbo.SystemGuides SET NameAr=@NameAr,NameEn=@NameEn,SortOrder=@SortOrder WHERE ID=@ID AND CategoryID=@CategoryID;
 IF @@ROWCOUNT=0 THROW 51600,N'دليل العمل غير موجود في هذا التصنيف.',1;
END;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_Delete @Actor int,@CategoryID int,@ID int AS
BEGIN
 SET NOCOUNT ON;
 SET XACT_ABORT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51604,N'هذه الإدارة لمدير النظام فقط.',1;
 BEGIN TRY
  BEGIN TRANSACTION;
  IF NOT EXISTS(SELECT 1 FROM dbo.SystemGuides WITH (XLOCK,HOLDLOCK) WHERE ID=@ID AND CategoryID=@CategoryID)
   THROW 51600,N'دليل العمل غير موجود في هذا التصنيف.',1;
  DELETE dbo.SystemGuideMedia WHERE GuideID=@ID;
  DELETE dbo.SystemGuideSections WHERE GuideID=@ID;
  DELETE dbo.SystemGuides WHERE ID=@ID;
  COMMIT;
 END TRY
 BEGIN CATCH
  IF @@TRANCOUNT>0 ROLLBACK;
  THROW;
 END CATCH
END;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_Sections @GuideID int AS
 SELECT ID,TitleAr,TitleEn,DetailsAr,DetailsEn FROM dbo.SystemGuideSections WHERE GuideID=@GuideID ORDER BY ID;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_SectionMedia @GuideID int AS
 SELECT ID,SectionID,FileName,MediaType FROM dbo.SystemGuideMedia WHERE GuideID=@GuideID AND SectionID IS NOT NULL ORDER BY ID;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_CreateSection
 @Actor int,@GuideID int,@TitleAr nvarchar(200),@TitleEn nvarchar(200),@DetailsAr nvarchar(max),@DetailsEn nvarchar(max)
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51604,N'هذه الإدارة لمدير النظام فقط.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.SystemGuides WITH (UPDLOCK,HOLDLOCK) WHERE ID=@GuideID)
  THROW 51600,N'دليل العمل غير موجود.',1;
 IF NULLIF(TRIM(@TitleAr),N'') IS NULL OR NULLIF(TRIM(@TitleEn),N'') IS NULL
  THROW 51600,N'أدخل عنوان القسم بالعربية والإنجليزية.',1;
 INSERT dbo.SystemGuideSections(GuideID,TitleAr,TitleEn,DetailsAr,DetailsEn)
 VALUES(@GuideID,@TitleAr,@TitleEn,@DetailsAr,@DetailsEn);
 SELECT CONVERT(int,SCOPE_IDENTITY()) ID;
END;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_AddSectionMedia
 @GuideID int,@SectionID int,@FileName nvarchar(255),@MediaType varchar(30),@Payload varbinary(max)
AS
 INSERT dbo.SystemGuideMedia(GuideID,SectionID,FileName,MediaType,Payload)
 VALUES(@GuideID,@SectionID,@FileName,@MediaType,@Payload);
GO
