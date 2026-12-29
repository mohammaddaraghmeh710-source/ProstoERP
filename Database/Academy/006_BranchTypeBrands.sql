SET XACT_ABORT ON;
BEGIN TRAN;
IF COL_LENGTH('dbo.BranchTypes','AllBrands') IS NULL
 ALTER TABLE dbo.BranchTypes ADD AllBrands bit NOT NULL CONSTRAINT DF_BranchTypes_AllBrands DEFAULT(1) WITH VALUES;
IF OBJECT_ID('dbo.BranchTypeBrands','U') IS NULL
 CREATE TABLE dbo.BranchTypeBrands(TypeID int NOT NULL REFERENCES dbo.BranchTypes(ID), BrandID int NOT NULL REFERENCES dbo.Brands(ID), PRIMARY KEY(TypeID,BrandID));
IF COL_LENGTH('dbo.BranchTypeEvents','AllBrands') IS NULL
 ALTER TABLE dbo.BranchTypeEvents ADD AllBrands bit NULL,BrandScope xml NULL;
COMMIT;
GO
ALTER PROCEDURE dbo.SaveBranchType @Actor int,@ID int,@Revision int,@Operation varchar(12),@Ar nvarchar(150),@En nvarchar(150),@Category int,@Sort int,@Active bit,@AllBrands bit=NULL,@Brands xml=NULL
AS
BEGIN
 SET NOCOUNT ON;
 SET XACT_ABORT ON;
 BEGIN TRY
 BEGIN TRAN;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WITH(HOLDLOCK) WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
 THROW 52001,N'الإجراء غير متاح.',1;
 IF @Operation NOT IN ('save','archive') OR (@ID=0 AND @Operation='archive') THROW 52003,N'الإجراء غير متاح.',1;
 IF @ID<>0 AND NOT EXISTS(SELECT 1 FROM dbo.BranchTypes WITH(UPDLOCK,HOLDLOCK) WHERE ID=@ID AND Archived=0 AND Revision=@Revision)
 THROW 52004,N'تغيّر نوع الفرع. حدّث الصفحة وأعد المحاولة.',1;
 IF @ID<>0 AND (@Active=0 OR @Operation='archive') AND EXISTS(SELECT 1 FROM dbo.BranchTypeLinks WITH(HOLDLOCK) WHERE TypeID=@ID)
 THROW 52005,N'لا يمكن إيقاف أو حذف نوع مرتبط بفروع. غيّر نوع الفروع المرتبطة أولًا.',1;
 DECLARE @selection TABLE(BrandID int PRIMARY KEY);
 IF @Operation='save'
 BEGIN
  IF @AllBrands IS NULL AND @ID<>0 THROW 52004,N'حدّث الصفحة لاختيار العلامات التجارية.',1;
  SET @AllBrands=ISNULL(@AllBrands,1);
  IF @AllBrands=0
  BEGIN
   INSERT @selection SELECT DISTINCT b.value('@id','int') FROM @Brands.nodes('/brands/b') n(b);
   IF NOT EXISTS(SELECT 1 FROM @selection) THROW 52006,N'اختر علامة تجارية واحدة على الأقل.',1;
   IF EXISTS(SELECT 1 FROM @selection s WHERE NOT EXISTS(SELECT 1 FROM dbo.Brands b WITH(HOLDLOCK) WHERE b.ID=s.BrandID AND ISNULL(b.IsDeleted,0)=0 AND b.IsActive=1)
    AND NOT EXISTS(SELECT 1 FROM dbo.BranchTypeBrands x WHERE x.TypeID=@ID AND x.BrandID=s.BrandID))
    THROW 52006,N'إحدى العلامات المختارة غير متاحة.',1;
   IF EXISTS(SELECT 1 FROM dbo.BranchTypeLinks l WITH(HOLDLOCK) JOIN dbo.Branches b WITH(HOLDLOCK) ON b.ID=l.BranchID WHERE l.TypeID=@ID AND ISNULL(b.IsDeleted,0)=0 AND NOT EXISTS(SELECT 1 FROM @selection s WHERE s.BrandID=b.BrandID))
    THROW 52005,N'لا يمكن استبعاد علامة تجارية لها أفرع تستخدم هذا النوع. غيّر نوع هذه الأفرع أولًا.',1;
  END;
 END;
 IF @Operation='archive'
  UPDATE dbo.BranchTypes SET Archived=1,Active=0,Revision=Revision+1 WHERE ID=@ID;
 ELSE
 BEGIN
  IF @Category NOT IN (1,2) OR @Sort<0 OR LEN(@Ar)=0 OR LEN(@En)=0 THROW 52006,N'راجع الاسم باللغتين والتصنيف والترتيب.',1;
  IF @ID=0
  BEGIN
   INSERT dbo.BranchTypes(NameAr,NameEn,Category,SortOrder,Active) VALUES(@Ar,@En,@Category,@Sort,@Active);
   SET @ID=SCOPE_IDENTITY();
  END
  ELSE UPDATE dbo.BranchTypes SET NameAr=@Ar,NameEn=@En,Category=@Category,SortOrder=@Sort,Active=@Active,Revision=Revision+1 WHERE ID=@ID;
 END;
 IF @Operation='save'
 BEGIN
  UPDATE dbo.BranchTypes SET AllBrands=@AllBrands WHERE ID=@ID;
  DELETE dbo.BranchTypeBrands WHERE TypeID=@ID;
  INSERT dbo.BranchTypeBrands(TypeID,BrandID) SELECT @ID,BrandID FROM @selection;
 END;
 INSERT dbo.BranchTypeEvents(TypeID,Actor,Operation,NameAr,NameEn,Category,SortOrder,Active,AllBrands,BrandScope)
 SELECT ID,@Actor,@Operation,NameAr,NameEn,Category,SortOrder,Active,AllBrands,
 (SELECT BrandID [@id] FROM dbo.BranchTypeBrands WHERE TypeID=@ID ORDER BY BrandID FOR XML PATH('b'),ROOT('brands'),TYPE) FROM dbo.BranchTypes WHERE ID=@ID;
 COMMIT;
 SELECT @ID;
 END TRY
 BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK;
 IF ERROR_NUMBER() IN (2601,2627) THROW 52012,N'اسم نوع الفرع مسجّل مسبقًا.',1;
 THROW;
 END CATCH
END;
GO
