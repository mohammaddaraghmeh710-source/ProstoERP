-- Run after 001_Structure.sql. Caller owns the branch transaction.
IF OBJECT_ID('dbo.SetBranchRegion','P') IS NULL EXEC('CREATE PROCEDURE dbo.SetBranchRegion AS RETURN');
GO
ALTER PROCEDURE dbo.SetBranchRegion @Actor int,@Branch int,@Region int
AS
BEGIN
 SET NOCOUNT ON;
 SET XACT_ABORT ON;
 IF @@TRANCOUNT=0 THROW 52100,N'يلزم حفظ الفرع والمنطقة معًا.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WITH(HOLDLOCK) WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
   THROW 52101,N'الإجراء غير متاح.',1;
 DECLARE @brand int,@deleted bit,@id int,@old int,@oldBrand int,@active bit;
 SELECT @brand=BrandID,@deleted=ISNULL(IsDeleted,0) FROM dbo.Branches WITH(UPDLOCK,HOLDLOCK) WHERE ID=@Branch;
 IF @brand IS NULL THROW 52102,N'الفرع غير متاح.',1;
 IF @deleted=0 AND NOT EXISTS(SELECT 1 FROM dbo.AcademyStructure r WITH(HOLDLOCK)
   JOIN dbo.Brands b WITH(HOLDLOCK) ON b.ID=r.BrandID
   WHERE r.ID=@Region AND r.Kind='region' AND r.BrandID=@brand AND r.Active=1 AND r.Archived=0 AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0)
   THROW 52103,N'اختر منطقة فعالة تتبع العلامة التجارية.',1;
 SELECT @id=ID,@old=ParentID,@oldBrand=BrandID,@active=Active FROM dbo.AcademyStructure WITH(UPDLOCK,HOLDLOCK)
 WHERE BranchID=@Branch AND Archived=0 AND Kind='coverage';
 IF @deleted=0 AND @old=@Region AND @oldBrand=@brand AND @active=1 RETURN;
 IF @id IS NOT NULL
 BEGIN
   UPDATE dbo.AcademyStructure SET Archived=1,Active=0,Revision=Revision+1,ModifiedBy=@Actor,ModifiedUtc=SYSUTCDATETIME() WHERE ID=@id;
   INSERT dbo.AcademyStructureHistory(RecordID,Revision,Operation,Actor,RecordedUtc,ParentID,BranchID,SortOrder,Active)
   SELECT ID,Revision,'archive',ModifiedBy,ModifiedUtc,ParentID,BranchID,SortOrder,Active FROM dbo.AcademyStructure WHERE ID=@id;
 END;
 IF @deleted=1 RETURN;
 INSERT dbo.AcademyStructure(BrandID,Kind,ParentID,BranchID,NameAr,NameEn,DescriptionAr,DescriptionEn,SortOrder,Active,ModifiedBy)
 VALUES(@brand,'coverage',@Region,@Branch,N'',N'',N'',N'',0,1,@Actor);
 SET @id=SCOPE_IDENTITY();
 INSERT dbo.AcademyStructureHistory(RecordID,Revision,Operation,Actor,RecordedUtc,ParentID,BranchID,SortOrder,Active)
 SELECT ID,Revision,'save',ModifiedBy,ModifiedUtc,ParentID,BranchID,SortOrder,Active FROM dbo.AcademyStructure WHERE ID=@id;
END;
GO
