IF @@TRANCOUNT=0 THROW 51605,N'Run through the transactional deployment script.',1;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_SaveCategory
 @Actor int,@ID int,@NameAr nvarchar(200),@NameEn nvarchar(200),@SortOrder int
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51604,N'هذه الإدارة لمدير النظام فقط.',1;
 IF NULLIF(TRIM(@NameAr),N'') IS NULL OR NULLIF(TRIM(@NameEn),N'') IS NULL OR @SortOrder IS NULL OR @SortOrder<0
  THROW 51600,N'أدخل الاسمين والترتيب.',1;
 IF @ID=0
 BEGIN
  INSERT dbo.SystemGuideCategories(NameAr,NameEn,SortOrder) OUTPUT inserted.ID VALUES(@NameAr,@NameEn,@SortOrder);
  RETURN;
 END;
 UPDATE dbo.SystemGuideCategories SET NameAr=@NameAr,NameEn=@NameEn,SortOrder=@SortOrder WHERE ID=@ID;
 IF @@ROWCOUNT=0 THROW 51600,N'التصنيف غير موجود.',1;
END;
GO
DROP PROCEDURE IF EXISTS dbo.SystemGuide_CreateCategory;
GO
