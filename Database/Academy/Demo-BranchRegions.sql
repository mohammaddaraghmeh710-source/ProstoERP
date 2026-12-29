SET XACT_ABORT ON;
IF DB_NAME()<>'Prosto_Live' OR SERVERPROPERTY('MachineName')<>HOST_NAME() THROW 52110,'Local development only',1;
BEGIN TRAN;
DECLARE @actor int=(SELECT TOP 1 ID FROM dbo.UsersMembers WHERE Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0 ORDER BY CASE WHEN UserName='admin' THEN 0 ELSE 1 END,ID);
IF @actor IS NULL THROW 52111,'No active admin',1;

IF OBJECT_ID('dbo.DemoRegionLinks29','U') IS NULL CREATE TABLE dbo.DemoRegionLinks29(ID int PRIMARY KEY);
DECLARE @m TABLE(branch int, title nvarchar(150),zone int);
INSERT @m VALUES (25,N'عبد الله غوشة',1),(26,N'المدينة',1),(27,N'دابوق',1),(28,N'أبو نصير',2),(29,N'طبربور',2),(30,N'توصيل',3),(31,N'المشغل المركزي',3);
IF EXISTS(SELECT 1 FROM @m m LEFT JOIN dbo.Branches b WITH(UPDLOCK,HOLDLOCK) ON b.ID=m.branch AND b.BrandID=29 AND b.Title_Ar=m.title AND ISNULL(b.IsDeleted,0)=0 WHERE b.ID IS NULL) THROW 52112,'Unexpected branches',1;
DECLARE @z int=1,@id int,@b int,@ar nvarchar(150),@en nvarchar(150);
WHILE @z<=3
BEGIN
 SELECT @ar=CHOOSE(@z,N'غرب عمّان',N'شمال عمّان',N'العمليات المركزية'),@en=CHOOSE(@z,N'West Amman',N'North Amman',N'Central Operations');
 DELETE m FROM @m m JOIN dbo.AcademyStructure c WITH(UPDLOCK,HOLDLOCK) ON c.BranchID=m.branch AND c.Archived=0;
 IF EXISTS(SELECT 1 FROM @m WHERE zone=@z)
 BEGIN
   SET @id=(SELECT ID FROM dbo.AcademyStructure WHERE BrandID=29 AND Kind='region' AND Archived=0 AND Active=1 AND NameAr=@ar AND NameEn=@en);
   IF @id IS NULL
   BEGIN
    DECLARE @created TABLE(ID int);
    DELETE FROM @created;
    INSERT @created EXEC dbo.AcademyStructureSave @actor,29,'region',0,0,'save',@ar,@en,N'منطقة تجريبية لتنظيم فروع بروستو',N'Trial grouping for Prosto branches',NULL,NULL,@z,1;
    SELECT @id=ID FROM @created;
    INSERT dbo.DemoRegionLinks29 VALUES(@id);
   END;
   WHILE EXISTS(SELECT 1 FROM @m WHERE zone=@z)
   BEGIN
    SELECT TOP 1 @b=branch FROM @m WHERE zone=@z;
    EXEC dbo.SetBranchRegion @actor,@b,@id;
    INSERT dbo.DemoRegionLinks29 SELECT ID FROM dbo.AcademyStructure WHERE BranchID=@b AND Archived=0 AND ParentID=@id;
    DELETE FROM @m WHERE branch=@b;
   END;
 END;
 SET @z+=1;
END;
COMMIT;
