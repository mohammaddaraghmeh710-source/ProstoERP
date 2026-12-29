SET XACT_ABORT ON;
IF DB_NAME()<>'Prosto_Live' OR SERVERPROPERTY('MachineName')<>HOST_NAME() THROW 52110,'Local development only',1;
BEGIN TRAN;
DECLARE @actor int=(SELECT TOP 1 ID FROM dbo.UsersMembers WHERE Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0 ORDER BY CASE WHEN UserName='admin' THEN 0 ELSE 1 END,ID);
IF @actor IS NULL THROW 52111,'No active admin',1;

DECLARE @mapping TABLE(BranchID int PRIMARY KEY,NameAr nvarchar(150),Kind nvarchar(150));
INSERT @mapping VALUES(25,N'عبد الله غوشة',N'مطعم'),(26,N'المدينة',N'مطعم'),(27,N'دابوق',N'مطعم'),(28,N'أبو نصير',N'مطعم'),(29,N'طبربور',N'مطعم'),(30,N'توصيل',N'توصيل'),(31,N'المشغل المركزي',N'مشغل');
IF EXISTS(SELECT 1 FROM @mapping m LEFT JOIN dbo.Branches b WITH(UPDLOCK,HOLDLOCK) ON b.ID=m.BranchID AND b.BrandID=29 AND b.Title_Ar=m.NameAr AND b.IsDeleted=0 WHERE b.ID IS NULL) THROW 52310,'Branch list changed',1;
IF NOT EXISTS(SELECT 1 FROM dbo.BranchTypes WHERE NameAr=N'توصيل' AND Archived=0)
 EXEC dbo.SaveBranchType @actor,0,0,'save',N'توصيل',N'Delivery',1,3,1;
IF NOT EXISTS(SELECT 1 FROM dbo.BranchTypes WHERE NameAr=N'مشغل' AND Archived=0)
 EXEC dbo.SaveBranchType @actor,0,0,'save',N'مشغل',N'Production Facility',1,4,1;
DECLARE @added TABLE(BranchID int,TypeID int);
INSERT dbo.BranchTypeLinks(BranchID,TypeID)
 OUTPUT inserted.BranchID,inserted.TypeID INTO @added
 SELECT m.BranchID,t.ID FROM @mapping m JOIN dbo.BranchTypes t ON t.NameAr=m.Kind AND t.Active=1 AND t.Archived=0 AND t.Category=1
 WHERE NOT EXISTS(SELECT 1 FROM dbo.BranchTypeLinks l WHERE l.BranchID=m.BranchID);
INSERT dbo.BranchTypeEvents(TypeID,BranchID,Actor,Operation) SELECT TypeID,BranchID,@actor,'initial' FROM @added;
IF EXISTS(SELECT 1 FROM dbo.Branches b LEFT JOIN dbo.BranchTypeLinks l ON l.BranchID=b.ID WHERE b.IsDeleted=0 AND l.TypeID IS NULL) THROW 52311,'Unmapped branch',1;
COMMIT;
