SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @brand int=(SELECT MIN(ID) FROM dbo.Brands WHERE IsActive=1 AND ISNULL(IsDeleted,0)=0),
 @actor int=(SELECT MIN(ID) FROM dbo.UsersMembers WHERE Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0);
DECLARE @other int=(SELECT MIN(ID) FROM dbo.Brands WHERE ID<>@brand AND IsActive=1 AND ISNULL(IsDeleted,0)=0);
IF @brand IS NULL OR @other IS NULL OR @actor IS NULL THROW 52999,'Missing fixtures',1;
DECLARE @case int=0,@parent int,@err int;
WHILE @case<5
BEGIN
 SET @case=@case+1;
 BEGIN TRY
  BEGIN TRAN;
  EXEC dbo.AcademyStructureSave @actor,@brand,'family',0,0,'save',N'أسرة اختبار مؤقتة',N'QA temporary integration family',N'وصف',N'Description',0,0,1,1;
  SELECT @parent=ID FROM dbo.AcademyStructure WHERE BrandID=@brand AND Kind='family' AND NameEn=N'QA temporary integration family' AND Archived=0;
  IF @case=1 EXEC dbo.AcademyStructureSave @actor,@other,'job',0,0,'save',N'طباخ',N'Chef',N'وصف',N'Description',@parent,0,1,1;
  IF @case=2 EXEC dbo.AcademyStructureSave @actor,@brand,'family',@parent,99,'save',N'عائلة',N'Family',N'وصف',N'Description',0,0,1,1;
  IF @case=3 EXEC dbo.AcademyStructureSave @actor,@brand,'family',0,0,'save',N'أسرة اختبار مؤقتة',N'Other family',N'وصف',N'Description',0,0,1,1;
  IF @case=4 EXEC dbo.AcademyStructureSave -1,@brand,'family',@parent,1,'archive','','','','',0,0,0,0;
  IF @case=5
  BEGIN
   EXEC dbo.AcademyStructureSave @actor,@brand,'family',@parent,1,'save',N'أسرة اختبار مؤقتة',N'QA temporary integration family',N'وصف',N'Description',0,0,1,0;
   IF NOT EXISTS(SELECT 1 FROM dbo.AcademyStructure WHERE ID=@parent AND Active=0 AND Revision=2) THROW 52999,'Status failed',1;
   EXEC dbo.AcademyStructureSave @actor,@brand,'family',@parent,2,'save',N'أسرة اختبار مؤقتة',N'QA temporary integration family',N'وصف',N'Description',0,0,1,1;
   IF (SELECT COUNT(*) FROM dbo.AcademyStructureHistory WHERE RecordID=@parent)<>3 THROW 52999,'History failed',1;
  END;
  ROLLBACK;
  IF @case<>5 THROW 52999,'Expected refusal',1;
 END TRY
 BEGIN CATCH
  SET @err=ERROR_NUMBER();
  IF @@TRANCOUNT>0 ROLLBACK;
  IF @err<>CASE @case WHEN 1 THEN 52008 WHEN 2 THEN 52004 WHEN 3 THEN 52012 WHEN 4 THEN 52001 ELSE 0 END THROW;
 END CATCH;
END;

