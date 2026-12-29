IF @@TRANCOUNT=0 THROW 51605,N'Run through the transactional deployment script.',1;
IF COL_LENGTH('dbo.SystemGuideSections','SortOrder') IS NULL
BEGIN
 ALTER TABLE dbo.SystemGuideSections ADD SortOrder int NOT NULL CONSTRAINT DF_SystemGuideSections_SortOrder DEFAULT(0) CHECK(SortOrder>=0);
 EXEC(N'WITH Ranked AS (SELECT SortOrder,ROW_NUMBER() OVER(PARTITION BY GuideID ORDER BY ID) Position FROM dbo.SystemGuideSections)
 UPDATE Ranked SET SortOrder=Position;');
END;
IF COL_LENGTH('dbo.SystemGuideMedia','SortOrder') IS NULL
BEGIN
 ALTER TABLE dbo.SystemGuideMedia ADD SortOrder int NOT NULL CONSTRAINT DF_SystemGuideMedia_SortOrder DEFAULT(0) CHECK(SortOrder>=0);
 EXEC(N'WITH Ranked AS (SELECT SortOrder,ROW_NUMBER() OVER(PARTITION BY GuideID,SectionID ORDER BY ID) Position FROM dbo.SystemGuideMedia)
 UPDATE Ranked SET SortOrder=Position;');
END;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_Sections @GuideID int AS
 SELECT ID,TitleAr,TitleEn,DetailsAr,DetailsEn,SortOrder FROM dbo.SystemGuideSections WHERE GuideID=@GuideID ORDER BY SortOrder,ID;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_GetSection @GuideID int,@ID int AS
 SELECT ID,TitleAr,TitleEn,DetailsAr,DetailsEn,SortOrder FROM dbo.SystemGuideSections WHERE GuideID=@GuideID AND ID=@ID;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_SectionMedia @GuideID int,@SectionID int=NULL AS
 SELECT ID,SectionID,FileName,MediaType,SortOrder FROM dbo.SystemGuideMedia
 WHERE GuideID=@GuideID AND SectionID IS NOT NULL AND (@SectionID IS NULL OR SectionID=@SectionID)
 ORDER BY SortOrder,ID;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_UpdateSectionMedia
 @Actor int,@GuideID int,@SectionID int,@Changes xml
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51604,N'هذه الإدارة لمدير النظام فقط.',1;
 DECLARE @Items table(ID int PRIMARY KEY, SortOrder int NOT NULL, Remove bit NOT NULL);
 INSERT @Items SELECT x.value('@id','int'),x.value('@sort','int'),x.value('@remove','bit')
 FROM @Changes.nodes('/media/file') AS items(x);
 IF EXISTS(SELECT 1 FROM @Items i WHERE i.SortOrder<0 OR NOT EXISTS(
  SELECT 1 FROM dbo.SystemGuideMedia m WHERE m.ID=i.ID AND m.GuideID=@GuideID AND m.SectionID=@SectionID))
  THROW 51600,N'تغيّرت مرفقات القسم. أعد فتح التعديل وحاول مجددًا.',1;
 DELETE m FROM dbo.SystemGuideMedia m JOIN @Items i ON i.ID=m.ID
 WHERE m.GuideID=@GuideID AND m.SectionID=@SectionID AND i.Remove=1;
 UPDATE m SET SortOrder=i.SortOrder FROM dbo.SystemGuideMedia m JOIN @Items i ON i.ID=m.ID
 WHERE m.GuideID=@GuideID AND m.SectionID=@SectionID AND i.Remove=0 AND m.SortOrder<>i.SortOrder;
END;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_AddSectionMedia
 @GuideID int,@SectionID int,@FileName nvarchar(255),@MediaType varchar(30),@Payload varbinary(max)
AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @Last int=ISNULL((SELECT MAX(SortOrder) FROM dbo.SystemGuideMedia WHERE GuideID=@GuideID AND SectionID=@SectionID),0);
 INSERT dbo.SystemGuideMedia(GuideID,SectionID,FileName,MediaType,Payload,SortOrder)
 VALUES(@GuideID,@SectionID,@FileName,@MediaType,@Payload,CASE WHEN @Last<2147483647 THEN @Last+1 ELSE @Last END);
END;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_CreateSection
 @Actor int,@GuideID int,@TitleAr nvarchar(200),@TitleEn nvarchar(200),@DetailsAr nvarchar(max),@DetailsEn nvarchar(max),@SortOrder int=0
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51604,N'هذه الإدارة لمدير النظام فقط.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.SystemGuides WITH (UPDLOCK,HOLDLOCK) WHERE ID=@GuideID)
  THROW 51600,N'دليل العمل غير موجود.',1;
 IF NULLIF(TRIM(@TitleAr),N'') IS NULL OR NULLIF(TRIM(@TitleEn),N'') IS NULL
  THROW 51600,N'أدخل عنوان القسم بالعربية والإنجليزية.',1;
 IF @SortOrder IS NULL OR @SortOrder<0 THROW 51600,N'أدخل ترتيبًا صحيحًا.',1;
 INSERT dbo.SystemGuideSections(GuideID,TitleAr,TitleEn,DetailsAr,DetailsEn,SortOrder)
 VALUES(@GuideID,@TitleAr,@TitleEn,@DetailsAr,@DetailsEn,@SortOrder);
 SELECT CONVERT(int,SCOPE_IDENTITY()) ID;
END;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_UpdateSection
 @Actor int,@GuideID int,@ID int,@TitleAr nvarchar(200),@TitleEn nvarchar(200),@DetailsAr nvarchar(max),@DetailsEn nvarchar(max),@SortOrder int=0
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51604,N'هذه الإدارة لمدير النظام فقط.',1;
 IF NULLIF(TRIM(@TitleAr),N'') IS NULL OR NULLIF(TRIM(@TitleEn),N'') IS NULL
  THROW 51600,N'أدخل عنوان القسم بالعربية والإنجليزية.',1;
 IF @SortOrder IS NULL OR @SortOrder<0 THROW 51600,N'أدخل ترتيبًا صحيحًا.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.SystemGuides WITH (UPDLOCK,HOLDLOCK) WHERE ID=@GuideID)
  THROW 51600,N'دليل العمل غير موجود.',1;
 UPDATE dbo.SystemGuideSections SET TitleAr=@TitleAr,TitleEn=@TitleEn,DetailsAr=@DetailsAr,DetailsEn=@DetailsEn,SortOrder=@SortOrder
 WHERE GuideID=@GuideID AND ID=@ID;
 IF @@ROWCOUNT=0 THROW 51600,N'القسم غير موجود في هذا الدليل.',1;
 SELECT @ID;
END;
GO
