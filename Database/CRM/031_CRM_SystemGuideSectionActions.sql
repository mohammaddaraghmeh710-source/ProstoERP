IF @@TRANCOUNT=0 THROW 51605,N'Run through the transactional deployment script.',1;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_GetSection @GuideID int,@ID int AS
 SELECT ID,TitleAr,TitleEn,DetailsAr,DetailsEn FROM dbo.SystemGuideSections WHERE GuideID=@GuideID AND ID=@ID;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_UpdateSection
 @Actor int,@GuideID int,@ID int,@TitleAr nvarchar(200),@TitleEn nvarchar(200),@DetailsAr nvarchar(max),@DetailsEn nvarchar(max)
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51604,N'هذه الإدارة لمدير النظام فقط.',1;
 IF NULLIF(TRIM(@TitleAr),N'') IS NULL OR NULLIF(TRIM(@TitleEn),N'') IS NULL
  THROW 51600,N'أدخل عنوان القسم بالعربية والإنجليزية.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.SystemGuides WITH (UPDLOCK,HOLDLOCK) WHERE ID=@GuideID)
  THROW 51600,N'دليل العمل غير موجود.',1;
 UPDATE dbo.SystemGuideSections SET TitleAr=@TitleAr,TitleEn=@TitleEn,DetailsAr=@DetailsAr,DetailsEn=@DetailsEn
 WHERE GuideID=@GuideID AND ID=@ID;
 IF @@ROWCOUNT=0 THROW 51600,N'القسم غير موجود في هذا الدليل.',1;
 SELECT @ID;
END;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_DeleteSection @Actor int,@GuideID int,@ID int AS
BEGIN
 SET NOCOUNT ON;
 SET XACT_ABORT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51604,N'هذه الإدارة لمدير النظام فقط.',1;
 BEGIN TRY
  BEGIN TRANSACTION;
  IF NOT EXISTS(SELECT 1 FROM dbo.SystemGuides WITH (UPDLOCK,HOLDLOCK) WHERE ID=@GuideID)
   THROW 51600,N'دليل العمل غير موجود.',1;
  IF NOT EXISTS(SELECT 1 FROM dbo.SystemGuideSections WITH (XLOCK,HOLDLOCK) WHERE GuideID=@GuideID AND ID=@ID)
   THROW 51600,N'القسم غير موجود في هذا الدليل.',1;
  DELETE dbo.SystemGuideMedia WHERE GuideID=@GuideID AND SectionID=@ID;
  DELETE dbo.SystemGuideSections WHERE GuideID=@GuideID AND ID=@ID;
  COMMIT;
 END TRY
 BEGIN CATCH
  IF @@TRANCOUNT>0 ROLLBACK;
  THROW;
 END CATCH
END;
GO
