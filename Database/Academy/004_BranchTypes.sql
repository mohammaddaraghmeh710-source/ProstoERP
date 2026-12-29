SET XACT_ABORT ON;
BEGIN TRAN;
IF OBJECT_ID('dbo.BranchTypes','U') IS NULL
BEGIN
 CREATE TABLE dbo.BranchTypes(
 ID int IDENTITY PRIMARY KEY, NameAr nvarchar(150) NOT NULL, NameEn nvarchar(150) NOT NULL,
 Category tinyint NOT NULL CHECK(Category IN (1,2)), SortOrder int NOT NULL CHECK(SortOrder>=0),
 Active bit NOT NULL DEFAULT 1, Archived bit NOT NULL DEFAULT 0, Revision int NOT NULL DEFAULT 1);
 CREATE UNIQUE INDEX UX_BranchTypes_Ar ON dbo.BranchTypes(NameAr) WHERE Archived=0;
 CREATE UNIQUE INDEX UX_BranchTypes_En ON dbo.BranchTypes(NameEn) WHERE Archived=0;
 INSERT dbo.BranchTypes(NameAr,NameEn,Category,SortOrder) VALUES(N'مطعم',N'Restaurant',1,1),(N'إدارة عامة',N'Head Office',2,2);
 CREATE TABLE dbo.BranchTypeLinks(BranchID int PRIMARY KEY REFERENCES dbo.Branches(ID),TypeID int NOT NULL REFERENCES dbo.BranchTypes(ID));
 CREATE INDEX IX_BranchTypeLinks_Type ON dbo.BranchTypeLinks(TypeID);
 CREATE TABLE dbo.BranchTypeEvents(ID int IDENTITY PRIMARY KEY,TypeID int NOT NULL REFERENCES dbo.BranchTypes(ID),
 BranchID int NULL REFERENCES dbo.Branches(ID),Actor int NOT NULL REFERENCES dbo.UsersMembers(ID),Operation varchar(12) NOT NULL,
 Stamp datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),NameAr nvarchar(150),NameEn nvarchar(150),Category tinyint,SortOrder int,Active bit);
END;
COMMIT;
GO
IF OBJECT_ID('dbo.SaveBranchType','P') IS NULL EXEC('CREATE PROCEDURE dbo.SaveBranchType AS RETURN');
GO
ALTER PROCEDURE dbo.SaveBranchType @Actor int,@ID int,@Revision int,@Operation varchar(12),@Ar nvarchar(150),@En nvarchar(150),@Category int,@Sort int,@Active bit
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
 INSERT dbo.BranchTypeEvents(TypeID,Actor,Operation,NameAr,NameEn,Category,SortOrder,Active)
 SELECT ID,@Actor,@Operation,NameAr,NameEn,Category,SortOrder,Active FROM dbo.BranchTypes WHERE ID=@ID;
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
