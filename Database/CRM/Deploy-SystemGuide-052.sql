-- System Guide notes, migration 052.
-- Compatible deployment. Open in SSMS and select the existing ERP portal database.
-- Use @Preview = 1 to validate the migration and roll it back.
-- Take your normal database backup before applying in production.
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Preview bit = 0;

IF DB_ID() <= 4 OR @@TRANCOUNT <> 0
    THROW 51605, N'Select the ERP portal database and run with no open transaction.', 1;

IF OBJECT_ID(N'dbo.SystemGuides', N'U') IS NULL
    OR OBJECT_ID(N'dbo.SystemGuideCategories', N'U') IS NULL
    OR OBJECT_ID(N'dbo.SystemGuideSections', N'U') IS NULL
    OR OBJECT_ID(N'dbo.CRM_Accounts', N'U') IS NULL
    OR OBJECT_ID(N'dbo.UsersMembers', N'U') IS NULL
    OR OBJECT_ID(N'dbo.SystemGuide_Read', N'P') IS NULL
    OR (
        SELECT COUNT(*) FROM sys.parameters
        WHERE object_id = OBJECT_ID(N'dbo.SystemGuide_Read')
          AND name IN (N'@Actor', N'@AccountID', N'@Stamp', N'@CategoryID', N'@GuideID', N'@SectionID', N'@RequireLevels')
    ) <> 7
    THROW 51605, N'The existing System Guide schema and level-aware reader are required. No changes were made.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @LockResult int;
    EXEC @LockResult = sys.sp_getapplock
        @Resource = N'CRM_Write',
        @LockMode = 'Exclusive',
        @LockOwner = 'Transaction',
        @LockTimeout = 15000;
    IF @LockResult < 0
        THROW 51605, N'Could not obtain the CRM migration lock. Retry after the conflicting operation completes.', 1;
    EXEC sys.sp_executesql N'IF OBJECT_ID(''dbo.SystemGuideNotes'',''U'') IS NULL
BEGIN
 CREATE TABLE dbo.SystemGuideNotes(
  ID int IDENTITY PRIMARY KEY,
  CategoryID int NULL REFERENCES dbo.SystemGuideCategories(ID) ON DELETE CASCADE,
  SectionID int NULL REFERENCES dbo.SystemGuideSections(ID) ON DELETE CASCADE,
  SourceKind varchar(8) NOT NULL CHECK(SourceKind IN(''employee'',''customer'')),
  SourceID int NOT NULL, AuthorName nvarchar(200) NOT NULL,
  Body nvarchar(2000) NOT NULL, RequestID uniqueidentifier NOT NULL,
  State tinyint NOT NULL DEFAULT 0 CHECK(State IN(0,1,2)),
  CreatedUtc datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
  ModifiedUtc datetime2 NULL, ModifiedBy int NULL,
  CONSTRAINT CK_SystemGuideNotes_Target CHECK(
   (CategoryID IS NOT NULL AND SectionID IS NULL) OR (CategoryID IS NULL AND SectionID IS NOT NULL)),
  CONSTRAINT UQ_SystemGuideNotes_Request UNIQUE(SourceKind,SourceID,RequestID)
 );
 CREATE INDEX IX_SystemGuideNotes_Category ON dbo.SystemGuideNotes(CategoryID,State,ID);
 CREATE INDEX IX_SystemGuideNotes_Section ON dbo.SystemGuideNotes(SectionID,State,ID);
 CREATE INDEX IX_SystemGuideNotes_State ON dbo.SystemGuideNotes(State,ID) INCLUDE(CategoryID,SectionID,CreatedUtc);
END;';

    -- Issue CREATE or ALTER as the first statement of its own batch.
    DECLARE @Definition nvarchar(max);
    SET @Definition = CASE WHEN OBJECT_ID(N'dbo.SystemGuide_NoteItems', N'V') IS NULL THEN N'CREATE' ELSE N'ALTER' END
        + N' VIEW dbo.SystemGuide_NoteItems AS
 SELECT n.ID,CASE WHEN n.CategoryID IS NOT NULL THEN ''category'' ELSE ''section'' END Kind,
        COALESCE(n.CategoryID,n.SectionID) TargetID,n.CategoryID,s.GuideID,n.SectionID,
        COALESCE(c.NameAr,s.TitleAr) Title,n.AuthorName,n.SourceKind,n.Body,n.State,n.CreatedUtc
 FROM dbo.SystemGuideNotes n
 LEFT JOIN dbo.SystemGuideCategories c ON c.ID=n.CategoryID
 LEFT JOIN dbo.SystemGuideSections s ON s.ID=n.SectionID;';
    EXEC sys.sp_executesql @Definition;

    SET @Definition = CASE WHEN OBJECT_ID(N'dbo.SystemGuide_NoteCreate', N'P') IS NULL THEN N'CREATE' ELSE N'ALTER' END
        + N' PROCEDURE dbo.SystemGuide_NoteCreate
 @Actor int=NULL,@AccountID int=NULL,@Stamp uniqueidentifier=NULL,
 @Kind varchar(8),@TargetID int,@Body nvarchar(max),@RequestID uniqueidentifier
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF @Kind NOT IN(''category'',''section'') OR NULLIF(LTRIM(RTRIM(@Body)),N'''') IS NULL OR LEN(@Body)>2000 OR @RequestID IS NULL
  THROW 51604,N''أدخل ملاحظة صحيحة.'',1;
 BEGIN TRY
  BEGIN TRANSACTION;
  DECLARE @Name nvarchar(200),@Source varchar(8),@SourceID int,@Guide int;
  IF @AccountID IS NOT NULL AND @Actor IS NULL
   SELECT @Name=COALESCE(NULLIF(LTRIM(RTRIM(Name_AR)),N''''),Name_EN),@Source=''customer'',@SourceID=ID FROM dbo.CRM_Accounts WITH(HOLDLOCK) WHERE ID=@AccountID;
  ELSE IF @Actor IS NOT NULL AND @AccountID IS NULL
   SELECT @Name=COALESCE(NULLIF(LTRIM(RTRIM(FullName_Ar)),N''''),FullName_En,UserName),@Source=''employee'',@SourceID=ID FROM dbo.UsersMembers WITH(HOLDLOCK) WHERE ID=@Actor AND Type NOT IN(1,7);
  IF @Name IS NULL THROW 51604,N''يلزم حساب موظف أو عميل.'',1;
  IF @Kind=''category''
  BEGIN
   DECLARE @Catalog table(Kind varchar(8),ID int,ParentID int,NameAr nvarchar(200),NameEn nvarchar(200),SortOrder int,ChildCount int,GuideCount int,RootCount int);
   INSERT @Catalog EXEC dbo.SystemGuide_Read @Actor=@Actor,@AccountID=@AccountID,@Stamp=@Stamp,@CategoryID=@TargetID,@RequireLevels=1;
   IF NOT EXISTS(SELECT 1 FROM @Catalog WHERE Kind=''current'' AND ID=@TargetID) THROW 51604,N''التصنيف غير متاح.'',1;
  END
  ELSE
  BEGIN
   SELECT @Guide=GuideID FROM dbo.SystemGuideSections WITH(HOLDLOCK) WHERE ID=@TargetID;
   IF @Guide IS NULL THROW 51604,N''القسم غير متاح.'',1;
   DECLARE @Detail table(Kind varchar(8),ID int,ParentID int,NameAr nvarchar(200),NameEn nvarchar(200),SortOrder int,DetailsAr nvarchar(max),DetailsEn nvarchar(max),MediaType varchar(30));
   INSERT @Detail EXEC dbo.SystemGuide_Read @Actor=@Actor,@AccountID=@AccountID,@Stamp=@Stamp,@GuideID=@Guide,@SectionID=@TargetID,@RequireLevels=1;
   IF NOT EXISTS(SELECT 1 FROM @Detail WHERE Kind=''section'' AND ID=@TargetID) THROW 51604,N''القسم غير متاح.'',1;
  END;
  IF NOT EXISTS(SELECT 1 FROM dbo.SystemGuideNotes WITH(UPDLOCK,HOLDLOCK) WHERE SourceKind=@Source AND SourceID=@SourceID AND RequestID=@RequestID)
   INSERT dbo.SystemGuideNotes(CategoryID,SectionID,SourceKind,SourceID,AuthorName,Body,RequestID)
   VALUES(CASE WHEN @Kind=''category'' THEN @TargetID END,CASE WHEN @Kind=''section'' THEN @TargetID END,@Source,@SourceID,@Name,LTRIM(RTRIM(@Body)),@RequestID);
  COMMIT;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK;
  THROW;
 END CATCH;
END;';
    EXEC sys.sp_executesql @Definition;

    SET @Definition = CASE WHEN OBJECT_ID(N'dbo.SystemGuide_NoteCounts', N'P') IS NULL THEN N'CREATE' ELSE N'ALTER' END
        + N' PROCEDURE dbo.SystemGuide_NoteCounts @Actor int AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0) THROW 51604,N''غير مسموح.'',1;
 SELECT Kind,TargetID,COUNT(*) NoteCount FROM dbo.SystemGuide_NoteItems WHERE State=0 GROUP BY Kind,TargetID
 UNION ALL SELECT ''guide'',GuideID,COUNT(*) FROM dbo.SystemGuide_NoteItems WHERE State=0 AND GuideID IS NOT NULL GROUP BY GuideID;
END;';
    EXEC sys.sp_executesql @Definition;

    SET @Definition = CASE WHEN OBJECT_ID(N'dbo.SystemGuide_NoteList', N'P') IS NULL THEN N'CREATE' ELSE N'ALTER' END
        + N' PROCEDURE dbo.SystemGuide_NoteList @Actor int,@Kind varchar(8)=NULL,@TargetID int=NULL AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0) THROW 51604,N''غير مسموح.'',1;
 SELECT TOP(200) * FROM dbo.SystemGuide_NoteItems
 WHERE State<>2 AND ((Kind=@Kind AND TargetID=@TargetID) OR (@Kind=''guide'' AND GuideID=@TargetID) OR (@Kind IS NULL AND State=0))
 ORDER BY State,ID DESC;
END;';
    EXEC sys.sp_executesql @Definition;

    SET @Definition = CASE WHEN OBJECT_ID(N'dbo.SystemGuide_NoteAction', N'P') IS NULL THEN N'CREATE' ELSE N'ALTER' END
        + N' PROCEDURE dbo.SystemGuide_NoteAction @Actor int,@ID int,@State tinyint AS
BEGIN
 SET NOCOUNT ON;
 IF @State NOT IN(1,2) OR NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0) THROW 51604,N''غير مسموح.'',1;
 UPDATE dbo.SystemGuideNotes SET State=@State,ModifiedUtc=SYSUTCDATETIME(),ModifiedBy=@Actor WHERE ID=@ID AND State<>2;
 IF @@ROWCOUNT=0 THROW 51604,N''الملاحظة غير متاحة.'',1;
END;';
    EXEC sys.sp_executesql @Definition;

    IF OBJECT_ID(N'dbo.SystemGuideNotes', N'U') IS NULL
        OR OBJECT_ID(N'dbo.SystemGuide_NoteItems', N'V') IS NULL
        OR OBJECT_ID(N'dbo.SystemGuide_NoteCreate', N'P') IS NULL
        OR OBJECT_ID(N'dbo.SystemGuide_NoteCounts', N'P') IS NULL
        OR OBJECT_ID(N'dbo.SystemGuide_NoteList', N'P') IS NULL
        OR OBJECT_ID(N'dbo.SystemGuide_NoteAction', N'P') IS NULL
        THROW 51605, N'System Guide notes verification failed.', 1;

    IF @Preview = 1
        ROLLBACK TRANSACTION;
    ELSE
        COMMIT TRANSACTION;

    SELECT DB_NAME() AS DatabaseName,
           CASE WHEN @Preview = 1 THEN N'052 verified and rolled back' ELSE N'052 applied' END AS Result;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
