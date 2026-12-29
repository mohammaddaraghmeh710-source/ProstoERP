-- Academy foundation. No changes to employees, permissions, branches or legacy JobTitles.
SET XACT_ABORT ON;
BEGIN TRAN;
IF OBJECT_ID('dbo.AcademyStructure','U') IS NULL
BEGIN
 CREATE TABLE dbo.AcademyStructure(
 ID int IDENTITY PRIMARY KEY, BrandID int NOT NULL REFERENCES dbo.Brands(ID),
 Kind varchar(16) NOT NULL CHECK(Kind IN ('family','job','grade','path','region','coverage')),
 ParentID int NULL, TargetID int NULL, BranchID int NULL REFERENCES dbo.Branches(ID),
 NameAr nvarchar(150) NOT NULL, NameEn nvarchar(150) NOT NULL,
 DescriptionAr nvarchar(2000) NOT NULL, DescriptionEn nvarchar(2000) NOT NULL,
 SortOrder int NOT NULL CHECK(SortOrder>=0), Active bit NOT NULL, Archived bit NOT NULL DEFAULT 0,
 Revision int NOT NULL DEFAULT 1, ModifiedBy int NOT NULL REFERENCES dbo.UsersMembers(ID), ModifiedUtc datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
 UNIQUE(BrandID,ID),
 FOREIGN KEY(BrandID,ParentID) REFERENCES dbo.AcademyStructure(BrandID,ID),
 FOREIGN KEY(BrandID,TargetID) REFERENCES dbo.AcademyStructure(BrandID,ID),
 CHECK(ParentID<>ID AND TargetID<>ID AND TargetID<>ParentID),
 CHECK(Kind='coverage' OR (LEN(NameAr)>0 AND LEN(NameEn)>0 AND LEN(DescriptionAr)>0 AND LEN(DescriptionEn)>0))
 );
 CREATE UNIQUE INDEX UX_AcademyAr ON dbo.AcademyStructure(BrandID,Kind,ParentID,NameAr) WHERE Archived=0 AND BranchID IS NULL;
 CREATE UNIQUE INDEX UX_AcademyEn ON dbo.AcademyStructure(BrandID,Kind,ParentID,NameEn) WHERE Archived=0 AND BranchID IS NULL;
 CREATE UNIQUE INDEX UX_AcademyPath ON dbo.AcademyStructure(ParentID,TargetID) WHERE Archived=0 AND TargetID IS NOT NULL;
 CREATE UNIQUE INDEX UX_AcademyCoverage ON dbo.AcademyStructure(BranchID) WHERE Archived=0 AND BranchID IS NOT NULL;
 CREATE TABLE dbo.AcademyStructureHistory(
 RecordID int NOT NULL REFERENCES dbo.AcademyStructure(ID), Revision int NOT NULL,
 Operation varchar(12) NOT NULL, Actor int NOT NULL, RecordedUtc datetime2 NOT NULL,
 NameAr nvarchar(150),NameEn nvarchar(150),DescriptionAr nvarchar(2000),DescriptionEn nvarchar(2000),
 ParentID int, TargetID int, BranchID int, SortOrder int, Active bit, PRIMARY KEY(RecordID,Revision));
END;
COMMIT;
GO
IF OBJECT_ID('dbo.AcademyStructureSave','P') IS NULL EXEC('CREATE PROCEDURE dbo.AcademyStructureSave AS RETURN');
GO
ALTER PROCEDURE dbo.AcademyStructureSave
 @Actor int,@Brand int,@Kind varchar(16),@ID int,@Revision int,@Operation varchar(12),
 @Ar nvarchar(max),@En nvarchar(max),@DescAr nvarchar(max),@DescEn nvarchar(max),
 @Parent int,@Target int,@Branch int,@Sort int,@Active bit
AS
BEGIN
 SET NOCOUNT ON;
 SET XACT_ABORT ON;
 BEGIN TRY
  BEGIN TRAN;
  IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WITH(HOLDLOCK) WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
   THROW 52001,N'هذه الإدارة لمدير النظام فقط.',1;
  IF NOT EXISTS(SELECT 1 FROM dbo.Brands WITH(UPDLOCK,HOLDLOCK) WHERE ID=@Brand AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
   THROW 52002,N'اختر علامة تجارية فعّالة.',1;
  IF @Operation NOT IN ('save','archive') OR @Kind NOT IN ('family','job','grade','path','region','coverage') OR @ID<0 OR (@ID=0 AND @Operation='archive')
   THROW 52003,N'العملية غير متاحة.',1;
  IF @ID<>0 AND NOT EXISTS(SELECT 1 FROM dbo.AcademyStructure WITH(UPDLOCK,HOLDLOCK) WHERE ID=@ID AND BrandID=@Brand AND Kind=@Kind AND Revision=@Revision AND Archived=0)
   THROW 52004,N'تغير السجل. حدّث القائمة وأعد المحاولة.',1;
  IF @ID<>0 AND EXISTS(SELECT 1 FROM dbo.AcademyStructure WHERE (ParentID=@ID OR TargetID=@ID) AND Archived=0 AND (@Operation='archive' OR (@Active=0 AND Active=1)))
   THROW 52005,N'هناك سجلات مرتبطة. راجع الارتباطات قبل الإيقاف أو الحذف.',1;
  IF @Operation='archive'
   UPDATE dbo.AcademyStructure SET Archived=1,Active=0,Revision=Revision+1,ModifiedBy=@Actor,ModifiedUtc=SYSUTCDATETIME() WHERE ID=@ID;
  ELSE
  BEGIN
   SELECT @Parent=NULLIF(@Parent,0),@Target=NULLIF(@Target,0),@Branch=NULLIF(@Branch,0);
   IF @Sort<0 OR (@Kind<>'coverage' AND (LEN(@Ar) NOT BETWEEN 1 AND 150 OR LEN(@En) NOT BETWEEN 1 AND 150 OR LEN(@DescAr) NOT BETWEEN 1 AND 2000 OR LEN(@DescEn) NOT BETWEEN 1 AND 2000))
    THROW 52006,N'أدخل الاسم والوصف باللغتين وترتيبًا صحيحًا.',1;
   IF @Kind IN ('family','region') SET @Parent=NULL;
   IF @Kind<>'path' SET @Target=NULL;
   IF @Kind<>'coverage' SET @Branch=NULL;
   IF @Kind IN ('job','grade','coverage','path') AND @Parent IS NULL THROW 52007,N'اختر الارتباط المطلوب.',1;
   IF @Parent IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.AcademyStructure WHERE ID=@Parent AND BrandID=@Brand AND Archived=0 AND (Active=1 OR @Active=0)
     AND ((@Kind='job' AND Kind='family') OR (@Kind='grade' AND Kind='job') OR (@Kind='coverage' AND Kind='region') OR (@Kind='path' AND Kind IN ('job','grade'))))
    THROW 52008,N'الارتباط غير متاح ضمن هذه العلامة.',1;
   IF @Kind='coverage'
   BEGIN
    IF NOT EXISTS(SELECT 1 FROM dbo.Branches WITH(HOLDLOCK) WHERE ID=@Branch AND BrandID=@Brand AND ISNULL(IsDeleted,0)=0 AND IsActive=1)
     THROW 52009,N'اختر فرعًا فعّالًا من العلامة نفسها.',1;
    SELECT @Ar='',@En='',@DescAr='',@DescEn='';
   END;
   IF @Kind='path'
   BEGIN
    IF @Target=@Parent OR NOT EXISTS(SELECT 1 FROM dbo.AcademyStructure WHERE ID=@Target AND BrandID=@Brand AND Kind IN ('job','grade') AND Archived=0 AND (Active=1 OR @Active=0))
     THROW 52010,N'اختر وجهة وظيفية مختلفة ضمن العلامة.',1;
    IF @Active=1
    BEGIN
     DECLARE @seen TABLE(Node int PRIMARY KEY);
     INSERT @seen VALUES(@Target);
     WHILE 1=1
     BEGIN
      INSERT @seen SELECT DISTINCT p.TargetID FROM dbo.AcademyStructure p JOIN @seen s ON p.ParentID=s.Node
       WHERE p.Kind='path' AND p.BrandID=@Brand AND p.ID<>@ID AND p.Active=1 AND p.Archived=0 AND NOT EXISTS(SELECT 1 FROM @seen WHERE Node=p.TargetID);
      IF @@ROWCOUNT=0 BREAK;
     END;
     IF EXISTS(SELECT 1 FROM @seen WHERE Node=@Parent) THROW 52011,N'هذا الانتقال يؤدي إلى حلقة في سلم الترقيات.',1;
    END;
   END;
   IF @ID=0
   BEGIN
    INSERT dbo.AcademyStructure(BrandID,Kind,ParentID,TargetID,BranchID,NameAr,NameEn,DescriptionAr,DescriptionEn,SortOrder,Active,ModifiedBy)
     VALUES(@Brand,@Kind,@Parent,@Target,@Branch,@Ar,@En,@DescAr,@DescEn,@Sort,@Active,@Actor);
    SET @ID=SCOPE_IDENTITY();
   END
   ELSE
    UPDATE dbo.AcademyStructure SET NameAr=@Ar,NameEn=@En,DescriptionAr=@DescAr,DescriptionEn=@DescEn,ParentID=@Parent,TargetID=@Target,BranchID=@Branch,
     SortOrder=@Sort,Active=@Active,ModifiedBy=@Actor,ModifiedUtc=SYSUTCDATETIME(),Revision=Revision+1 WHERE ID=@ID;
  END;
  INSERT dbo.AcademyStructureHistory(RecordID,Revision,Operation,Actor,RecordedUtc,NameAr,NameEn,DescriptionAr,DescriptionEn,ParentID,TargetID,BranchID,SortOrder,Active)
   SELECT ID,Revision,@Operation,ModifiedBy,ModifiedUtc,NameAr,NameEn,DescriptionAr,DescriptionEn,ParentID,TargetID,BranchID,SortOrder,Active FROM dbo.AcademyStructure WHERE ID=@ID;
  COMMIT;
  SELECT @ID;
 END TRY
 BEGIN CATCH
  IF @@TRANCOUNT>0 ROLLBACK;
  IF ERROR_NUMBER() IN (2601,2627) THROW 52012,N'الاسم أو الارتباط مسجّل مسبقًا ضمن هذا النطاق.',1;
  THROW;
 END CATCH
END;
GO
