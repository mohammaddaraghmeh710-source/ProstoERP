SET XACT_ABORT ON;
BEGIN TRY
 BEGIN TRAN;
 IF OBJECT_ID('dbo.AcademyRoleVersion','U') IS NOT NULL
  EXEC(N'IF EXISTS(SELECT 1 FROM dbo.AcademyRoleVersion WITH(TABLOCKX,HOLDLOCK)) THROW 52501,''Review existing approval history before retiring it.'',1;');
 IF OBJECT_ID('dbo.AcademyRoleScope','U') IS NOT NULL
  EXEC(N'IF EXISTS(SELECT 1 FROM dbo.AcademyRoleScope WITH(TABLOCKX,HOLDLOCK)) THROW 52502,''Review existing approval links before retiring them.'',1;');
 IF OBJECT_ID('dbo.AcademyRoleGuard','TR') IS NOT NULL DROP TRIGGER dbo.AcademyRoleGuard;
 IF OBJECT_ID('dbo.AcademyRoleSave','P') IS NOT NULL DROP PROCEDURE dbo.AcademyRoleSave;
 IF OBJECT_ID('dbo.AcademyRoleScope','U') IS NOT NULL DROP TABLE dbo.AcademyRoleScope;
 IF OBJECT_ID('dbo.AcademyRoleVersion','U') IS NOT NULL DROP TABLE dbo.AcademyRoleVersion;
 COMMIT;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK;
 THROW;
END CATCH;
