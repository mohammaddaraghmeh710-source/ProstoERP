-- Run in the portal database selected in SSMS. Deploy before the portal binaries.
-- This script only updates the guide creation procedure.
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF OBJECT_ID(N'dbo.SystemGuide_CreateBasic', N'P') IS NULL
    THROW 51051, 'The existing System Guides schema is required.', 1;
IF OBJECT_ID(N'dbo.SystemGuide_SetLevels', N'P') IS NULL OR OBJECT_ID(N'dbo.SystemGuide_Levels', N'P') IS NULL
    THROW 51051, 'The existing System Guide levels schema (041) is required.', 1;
IF NOT EXISTS (SELECT 1 FROM sys.parameters WHERE object_id = OBJECT_ID(N'dbo.SystemGuide_CreateSection', N'P') AND name = N'@SortOrder')
    THROW 51051, 'The ordered section creation procedure (032) is required.', 1;
IF COL_LENGTH(N'dbo.SystemGuideMedia', N'StorageKey') IS NULL
    OR OBJECT_ID(N'dbo.SystemGuide_AddSectionMediaFile', N'P') IS NULL
    OR OBJECT_ID(N'dbo.SystemGuide_MediaBounds', N'IF') IS NULL
    THROW 51051, 'The existing media range and file storage schema (047 and 050) is required.', 1;

EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE dbo.SystemGuide_CreateBasic
 @Actor int,@CategoryID int,@NameAr nvarchar(200),@NameEn nvarchar(200),@SortOrder int
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51604,N''هذه الإدارة لمدير النظام فقط.'',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.SystemGuideCategories WHERE ID=@CategoryID)
  THROW 51600,N''التصنيف غير موجود.'',1;
 IF NULLIF(TRIM(@NameAr),N'''') IS NULL OR NULLIF(TRIM(@NameEn),N'''') IS NULL OR @SortOrder IS NULL OR @SortOrder<0
  THROW 51600,N''أدخل الاسمين والترتيب.'',1;
 INSERT dbo.SystemGuides(CategoryID,SortOrder,NameAr,NameEn,SummaryAr,SummaryEn,DetailsAr,DetailsEn,AddedBy)
 OUTPUT inserted.ID
 VALUES(@CategoryID,@SortOrder,@NameAr,@NameEn,N'''',N'''',N'''',N'''',@Actor);
END;
';
SELECT DB_NAME() AS DatabaseName, N'051 applied' AS Result;
