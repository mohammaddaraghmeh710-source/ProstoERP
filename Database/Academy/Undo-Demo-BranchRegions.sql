SET XACT_ABORT ON;
IF DB_NAME()<>'Prosto_Live' OR SERVERPROPERTY('MachineName')<>HOST_NAME() THROW 52110,'Local development only',1;
BEGIN TRAN;
DECLARE @actor int=(SELECT TOP 1 ID FROM dbo.UsersMembers WHERE Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0 ORDER BY CASE WHEN UserName='admin' THEN 0 ELSE 1 END,ID);
IF @actor IS NULL THROW 52111,'No active admin',1;

-- Refuse to remove any edited record or a region now used elsewhere.
IF EXISTS(SELECT 1 FROM dbo.AcademyStructure s WITH(UPDLOCK,HOLDLOCK) JOIN dbo.DemoRegionLinks29 d ON d.ID=s.ID
 WHERE s.Archived=0 AND (s.Revision<>1 OR s.BrandID<>29 OR s.Kind NOT IN ('coverage','region') OR EXISTS(
 SELECT 1 FROM dbo.AcademyStructure x WHERE x.ParentID=s.ID AND x.Archived=0 AND NOT EXISTS(SELECT 1 FROM dbo.DemoRegionLinks29 t WHERE t.ID=x.ID))))
 THROW 52113,'Demo records changed or in use. Review first.',1;
DECLARE @id int,@kind varchar(16);
WHILE EXISTS(SELECT 1 FROM dbo.AcademyStructure s JOIN dbo.DemoRegionLinks29 d ON d.ID=s.ID WHERE s.Archived=0)
BEGIN
 SELECT TOP 1 @id=s.ID,@kind=s.Kind FROM dbo.AcademyStructure s JOIN dbo.DemoRegionLinks29 d ON d.ID=s.ID WHERE s.Archived=0 ORDER BY s.Kind;
 EXEC dbo.AcademyStructureSave @actor,29,@kind,@id,1,'archive',N'',N'',N'',N'',NULL,NULL,0,0;
END;
COMMIT;
