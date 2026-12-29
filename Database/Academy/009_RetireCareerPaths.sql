-- Retire career transitions. Preserve all other nodes, employees and grade history.
SET XACT_ABORT ON;
BEGIN TRY
 BEGIN TRAN;
 DECLARE @nodes TABLE(id int PRIMARY KEY);
 INSERT @nodes SELECT ID FROM dbo.AcademyStructure WITH(UPDLOCK,HOLDLOCK) WHERE Kind='path';
 IF EXISTS(SELECT 1 FROM dbo.AcademyStructure WHERE Kind<>'path' AND ParentID IN(SELECT id FROM @nodes))
  THROW 52330,'Unexpected dependent structure record.',1;
 IF COL_LENGTH('dbo.AcademyStructure','TargetID') IS NOT NULL
  EXEC(N'IF EXISTS(SELECT 1 FROM dbo.AcademyStructure WHERE Kind<>''path'' AND TargetID IS NOT NULL)
   OR EXISTS(SELECT 1 FROM dbo.AcademyStructureHistory h JOIN dbo.AcademyStructure a ON a.ID=h.RecordID WHERE a.Kind<>''path'' AND h.TargetID IS NOT NULL)
   THROW 52331,''Unexpected non-path target.'',1;');
 IF OBJECT_ID('dbo.DemoAcademyProsto','U') IS NOT NULL
  EXEC(N'DELETE d FROM dbo.DemoAcademyProsto d JOIN dbo.AcademyStructure a ON a.ID=d.NodeID WHERE a.Kind=''path'';');
 DELETE FROM dbo.AcademyStructureHistory WHERE RecordID IN(SELECT id FROM @nodes);
 DELETE FROM dbo.AcademyStructure WHERE ID IN(SELECT id FROM @nodes);
 DECLARE @ddl nvarchar(max)=N'';
 SELECT @ddl+=N'ALTER TABLE dbo.AcademyStructure DROP CONSTRAINT '+QUOTENAME(name)+';'
 FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID('dbo.AcademyStructure') AND (definition LIKE '%TargetID%' OR definition LIKE '%''path''%');
 SELECT @ddl+=N'ALTER TABLE dbo.AcademyStructure DROP CONSTRAINT '+QUOTENAME(OBJECT_NAME(constraint_object_id))+';'
 FROM sys.foreign_key_columns WHERE parent_object_id=OBJECT_ID('dbo.AcademyStructure') AND COL_NAME(parent_object_id,parent_column_id)='TargetID';
 IF LEN(@ddl)>0 EXEC sys.sp_executesql @ddl;
 IF EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.AcademyStructure') AND name='UX_AcademyPath')
  DROP INDEX UX_AcademyPath ON dbo.AcademyStructure;
 IF COL_LENGTH('dbo.AcademyStructure','TargetID') IS NOT NULL ALTER TABLE dbo.AcademyStructure DROP COLUMN TargetID;
 IF COL_LENGTH('dbo.AcademyStructureHistory','TargetID') IS NOT NULL ALTER TABLE dbo.AcademyStructureHistory DROP COLUMN TargetID;
 IF OBJECT_ID('dbo.CK_AcademyStructure_NoSelfParent','C') IS NULL
  ALTER TABLE dbo.AcademyStructure WITH CHECK ADD CONSTRAINT CK_AcademyStructure_NoSelfParent CHECK(ParentID<>ID);
 IF OBJECT_ID('dbo.CK_AcademyStructure_Kind','C') IS NULL
  ALTER TABLE dbo.AcademyStructure WITH CHECK ADD CONSTRAINT CK_AcademyStructure_Kind CHECK(Kind IN ('family','job','grade','region','coverage'));
 EXEC(N'ALTER PROCEDURE dbo.AcademyStructureSave
 @Actor int,@Brand int,@Kind varchar(16),@ID int,@Revision int,@Operation varchar(12),
 @Ar nvarchar(max),@En nvarchar(max),@DescAr nvarchar(max),@DescEn nvarchar(max),
 @Parent int,@Branch int,@Sort int,@Active bit
AS
BEGIN
 SET NOCOUNT ON;
 SET XACT_ABORT ON;
 BEGIN TRY
  BEGIN TRAN;
  IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WITH(HOLDLOCK) WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
   THROW 52001,N''هذه الإدارة لمدير النظام فقط.'',1;
  IF NOT EXISTS(SELECT 1 FROM dbo.Brands WITH(UPDLOCK,HOLDLOCK) WHERE ID=@Brand AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
   THROW 52002,N''اختر علامة تجارية فعّالة.'',1;
  IF @Operation NOT IN (''save'',''archive'') OR @Kind NOT IN (''family'',''job'',''grade'',''region'',''coverage'') OR @ID<0 OR (@ID=0 AND @Operation=''archive'')
   THROW 52003,N''العملية غير متاحة.'',1;
  IF @ID<>0 AND NOT EXISTS(SELECT 1 FROM dbo.AcademyStructure WITH(UPDLOCK,HOLDLOCK) WHERE ID=@ID AND BrandID=@Brand AND Kind=@Kind AND Revision=@Revision AND Archived=0)
   THROW 52004,N''تغير السجل. حدّث القائمة وأعد المحاولة.'',1;
  IF @ID<>0 AND EXISTS(SELECT 1 FROM dbo.AcademyStructure WHERE (ParentID=@ID) AND Archived=0 AND (@Operation=''archive'' OR (@Active=0 AND Active=1)))
   THROW 52005,N''هناك سجلات مرتبطة. راجع الارتباطات قبل الإيقاف أو الحذف.'',1;
  IF @Operation=''archive''
   UPDATE dbo.AcademyStructure SET Archived=1,Active=0,Revision=Revision+1,ModifiedBy=@Actor,ModifiedUtc=SYSUTCDATETIME() WHERE ID=@ID;
  ELSE
  BEGIN
   SELECT @Parent=NULLIF(@Parent,0),@Branch=NULLIF(@Branch,0);
   IF @Sort<0 OR (@Kind<>''coverage'' AND (LEN(@Ar) NOT BETWEEN 1 AND 150 OR LEN(@En) NOT BETWEEN 1 AND 150 OR LEN(@DescAr) NOT BETWEEN 1 AND 2000 OR LEN(@DescEn) NOT BETWEEN 1 AND 2000))
    THROW 52006,N''أدخل الاسم والوصف باللغتين وترتيبًا صحيحًا.'',1;
   IF @Kind IN (''family'',''region'') SET @Parent=NULL;
   IF @Kind<>''coverage'' SET @Branch=NULL;
   IF @Kind IN (''job'',''grade'',''coverage'') AND @Parent IS NULL THROW 52007,N''اختر الارتباط المطلوب.'',1;
   IF @Parent IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.AcademyStructure WHERE ID=@Parent AND BrandID=@Brand AND Archived=0 AND (Active=1 OR @Active=0)
     AND ((@Kind=''job'' AND Kind=''family'') OR (@Kind=''grade'' AND Kind=''job'') OR (@Kind=''coverage'' AND Kind=''region'')))
    THROW 52008,N''الارتباط غير متاح ضمن هذه العلامة.'',1;
   IF @Kind=''coverage''
   BEGIN
    IF NOT EXISTS(SELECT 1 FROM dbo.Branches WITH(HOLDLOCK) WHERE ID=@Branch AND BrandID=@Brand AND ISNULL(IsDeleted,0)=0 AND IsActive=1)
     THROW 52009,N''اختر فرعًا فعّالًا من العلامة نفسها.'',1;
    SELECT @Ar='''',@En='''',@DescAr='''',@DescEn='''';
   END;
   IF @ID=0
   BEGIN
    INSERT dbo.AcademyStructure(BrandID,Kind,ParentID,BranchID,NameAr,NameEn,DescriptionAr,DescriptionEn,SortOrder,Active,ModifiedBy)
     VALUES(@Brand,@Kind,@Parent,@Branch,@Ar,@En,@DescAr,@DescEn,@Sort,@Active,@Actor);
    SET @ID=SCOPE_IDENTITY();
   END
   ELSE
    UPDATE dbo.AcademyStructure SET NameAr=@Ar,NameEn=@En,DescriptionAr=@DescAr,DescriptionEn=@DescEn,ParentID=@Parent,BranchID=@Branch,
     SortOrder=@Sort,Active=@Active,ModifiedBy=@Actor,ModifiedUtc=SYSUTCDATETIME(),Revision=Revision+1 WHERE ID=@ID;
  END;
  INSERT dbo.AcademyStructureHistory(RecordID,Revision,Operation,Actor,RecordedUtc,NameAr,NameEn,DescriptionAr,DescriptionEn,ParentID,BranchID,SortOrder,Active)
   SELECT ID,Revision,@Operation,ModifiedBy,ModifiedUtc,NameAr,NameEn,DescriptionAr,DescriptionEn,ParentID,BranchID,SortOrder,Active FROM dbo.AcademyStructure WHERE ID=@ID;
  COMMIT;
  SELECT @ID;
 END TRY
 BEGIN CATCH
  IF @@TRANCOUNT>0 ROLLBACK;
  IF ERROR_NUMBER() IN (2601,2627) THROW 52012,N''الاسم أو الارتباط مسجّل مسبقًا ضمن هذا النطاق.'',1;
  THROW;
 END CATCH
END;');
 COMMIT;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK;
 THROW;
END CATCH;
