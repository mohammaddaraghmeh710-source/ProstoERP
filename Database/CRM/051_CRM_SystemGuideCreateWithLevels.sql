CREATE OR ALTER PROCEDURE dbo.SystemGuide_CreateBasic
 @Actor int,@CategoryID int,@NameAr nvarchar(200),@NameEn nvarchar(200),@SortOrder int
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51604,N'هذه الإدارة لمدير النظام فقط.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.SystemGuideCategories WHERE ID=@CategoryID)
  THROW 51600,N'التصنيف غير موجود.',1;
 IF NULLIF(TRIM(@NameAr),N'') IS NULL OR NULLIF(TRIM(@NameEn),N'') IS NULL OR @SortOrder IS NULL OR @SortOrder<0
  THROW 51600,N'أدخل الاسمين والترتيب.',1;
 INSERT dbo.SystemGuides(CategoryID,SortOrder,NameAr,NameEn,SummaryAr,SummaryEn,DetailsAr,DetailsEn,AddedBy)
 OUTPUT inserted.ID
 VALUES(@CategoryID,@SortOrder,@NameAr,@NameEn,N'',N'',N'',N'',@Actor);
END;
GO
