IF @@TRANCOUNT=0 THROW 51605,N'Run through the transactional deployment script.',1;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_DeleteCategory
 @Actor int,@ID int,@ParentID int=NULL
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51604,N'هذه الإدارة لمدير النظام فقط.',1;
 BEGIN TRY
  DELETE dbo.SystemGuideCategories
  WHERE ID=@ID AND (ParentID=@ParentID OR (ParentID IS NULL AND @ParentID IS NULL));
  IF @@ROWCOUNT=0 THROW 51600,N'التصنيف غير موجود في هذه الصفحة.',1;
 END TRY
 BEGIN CATCH
  IF ERROR_NUMBER()=547 THROW 51600,N'لا يمكن حذف تصنيف يحتوي على تصنيفات فرعية أو أدلة عمل.',1;
  THROW;
 END CATCH
END;
GO
