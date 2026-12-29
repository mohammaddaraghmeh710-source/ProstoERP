SET XACT_ABORT ON;
IF DB_NAME()<>'Prosto_Live' OR SERVERPROPERTY('MachineName')<>HOST_NAME() THROW 52110,'Local development only',1;
BEGIN TRAN;
DECLARE @actor int=(SELECT TOP 1 ID FROM dbo.UsersMembers WHERE Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0 ORDER BY CASE WHEN UserName='admin' THEN 0 ELSE 1 END,ID);
IF @actor IS NULL THROW 52111,'No active admin',1;

SET NOCOUNT ON;
IF EXISTS(SELECT 1 FROM dbo.DemoAcademyProsto m JOIN dbo.AcademyStructure a WITH(UPDLOCK,HOLDLOCK) ON a.ID=m.NodeID WHERE a.Archived=0 AND
 (a.BrandID<>29 OR a.Revision<>1 OR EXISTS(SELECT 1 FROM dbo.EmployeeCareer e WITH(HOLDLOCK) WHERE a.ID IN (e.FamilyID,e.JobID,e.GradeID))))
 THROW 52304,'Demo has been edited or assigned. Review before removing.',1;
DECLARE @id int,@kind varchar(16);
WHILE EXISTS(SELECT 1 FROM dbo.DemoAcademyProsto m JOIN dbo.AcademyStructure a ON a.ID=m.NodeID WHERE a.Archived=0)
BEGIN
 SELECT TOP 1 @id=a.ID,@kind=a.Kind FROM dbo.DemoAcademyProsto m JOIN dbo.AcademyStructure a ON a.ID=m.NodeID WHERE a.Archived=0 ORDER BY a.ID DESC;
 EXEC dbo.AcademyStructureSave @actor,29,@kind,@id,1,'archive',N'',N'',N'',N'',NULL,NULL,0,0;
END;
COMMIT;
