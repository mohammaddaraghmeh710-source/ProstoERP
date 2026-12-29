-- Retire obsolete academy-only units. Do not touch operational departments or branches.
SET XACT_ABORT ON;
BEGIN TRAN;
DECLARE @removed TABLE(ID int PRIMARY KEY);
INSERT @removed SELECT ID FROM dbo.AcademyStructure WITH(UPDLOCK,HOLDLOCK)
 WHERE Kind IN ('directorate','office');
IF EXISTS(SELECT 1 FROM dbo.AcademyStructure a WHERE a.ID NOT IN (SELECT ID FROM @removed)
 AND (a.ParentID IN (SELECT ID FROM @removed) OR a.TargetID IN (SELECT ID FROM @removed)))
 THROW 52320,'Unexpected references to obsolete units. Review before removal.',1;

DECLARE @proc nvarchar(max)=OBJECT_DEFINITION(OBJECT_ID(N'dbo.AcademyStructureSave'));
IF @proc IS NULL THROW 52321,'Missing AcademyStructureSave definition.',1;
IF @proc LIKE '%directorate%' OR @proc LIKE '%''office''%'
BEGIN
 SET @proc=REPLACE(@proc,N'''directorate'',''office'',',N'');
 SET @proc=REPLACE(@proc,N',''directorate'') SET',N') SET');
 SET @proc=REPLACE(@proc,N' OR (@Kind=''office'' AND Kind=''directorate'')',N'');
 IF @proc LIKE '%directorate%' OR @proc LIKE '%''office''%' THROW 52322,'Unexpected procedure version. Review before removal.',1;
 SET @proc=STUFF(@proc,1,CHARINDEX('PROCEDURE',@proc)-1,N'ALTER ');
 EXEC sys.sp_executesql @proc;
END;
DELETE h FROM dbo.AcademyStructureHistory h JOIN @removed r ON r.ID=h.RecordID;
DELETE FROM dbo.AcademyStructure WHERE ID IN (SELECT ID FROM @removed);
DECLARE @constraint sysname=(SELECT name FROM sys.check_constraints
 WHERE parent_object_id=OBJECT_ID('dbo.AcademyStructure') AND definition LIKE '%directorate%' AND definition LIKE '%office%' AND definition LIKE '%family%');
IF @constraint IS NOT NULL
BEGIN
 DECLARE @ddl nvarchar(max)=N'ALTER TABLE dbo.AcademyStructure DROP CONSTRAINT '+QUOTENAME(@constraint);
 EXEC sys.sp_executesql @ddl;
 ALTER TABLE dbo.AcademyStructure WITH CHECK ADD CONSTRAINT CK_AcademyStructure_Kind
 CHECK(Kind IN ('family','job','grade','path','region','coverage'));
END;
IF EXISTS(SELECT 1 FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID('dbo.AcademyStructure') AND definition LIKE '%directorate%')
 THROW 52323,'Unexpected constraint version.',1;
COMMIT;
