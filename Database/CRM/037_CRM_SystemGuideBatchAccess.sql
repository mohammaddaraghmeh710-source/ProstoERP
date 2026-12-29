IF @@TRANCOUNT=0 THROW 51605,N'Run through the transactional deployment script.',1;
GO
CREATE OR ALTER FUNCTION dbo.SystemGuide_AccessTargets(@Kind varchar(10))
RETURNS TABLE AS RETURN
(
 SELECT ID,FullName_Ar NameAr,FullName_En NameEn FROM dbo.UsersMembers
 WHERE @Kind='employee' AND Type<>7 AND IsActive=1 AND ISNULL(IsDeleted,0)=0
 UNION ALL
 SELECT a.ID,a.Name_AR,a.Name_EN FROM dbo.CRM_Accounts a
 WHERE @Kind='customer' AND a.Is_Active=1 AND a.Is_Deleted=0
);
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_AccessBatchState
 @Actor int,@Kind varchar(10),@Targets xml
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51604,N'هذه الإدارة لمدير النظام فقط.',1;
 IF @Kind IS NULL OR @Kind NOT IN('employee','customer')
  THROW 51600,N'اختر نوع الحساب.',1;
 IF @Targets IS NULL OR @Targets.value('count(/*)','int')<>1 OR @Targets.exist('/targets')<>1
    OR @Targets.exist('/targets/target')<>1 OR @Targets.exist('/targets/target/*')=1
    OR @Targets.value('count(/targets/*)','int')<>@Targets.value('count(/targets/target)','int')
  THROW 51600,N'اختر حسابًا واحدًا على الأقل.',1;

 DECLARE @Selected table(ID int NULL);
 INSERT @Selected(ID)
 SELECT TRY_CONVERT(int,NULLIF(LTRIM(RTRIM(n.value('(@id)[1]','varchar(4000)'))),'')) FROM @Targets.nodes('/targets/target') AS targets(n);
 IF EXISTS(SELECT 1 FROM @Selected WHERE ID IS NULL OR ID<=0)
    OR EXISTS(SELECT 1 FROM @Selected GROUP BY ID HAVING COUNT(*)>1)
  THROW 51600,N'قائمة الحسابات المختارة غير صالحة.',1;
 IF EXISTS(SELECT 1 FROM @Selected s WHERE NOT EXISTS(SELECT 1 FROM dbo.SystemGuide_AccessTargets(@Kind) a WHERE a.ID=s.ID))
  THROW 51600,N'أحد الحسابات المختارة غير متاح.',1;

 SELECT s.ID,ISNULL(p.Revision,0) Revision,ISNULL(p.IsCustom,CONVERT(bit,0)) IsCustom
 FROM @Selected s
 LEFT JOIN dbo.SystemGuideAccess p ON p.TargetKind=@Kind AND p.TargetID=s.ID
 ORDER BY s.ID;
END;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_SaveAccessBatch
 @Actor int,@Kind varchar(10),@Targets xml,@UseDefault bit,@Grants xml
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51604,N'هذه الإدارة لمدير النظام فقط.',1;
 IF @Kind IS NULL OR @Kind NOT IN('employee','customer') OR @UseDefault IS NULL
  THROW 51600,N'اختر نوع الحساب وطريقة تحديد الصلاحيات.',1;
 IF @Targets IS NULL OR @Targets.value('count(/*)','int')<>1 OR @Targets.exist('/targets')<>1
    OR @Targets.exist('/targets/target')<>1 OR @Targets.exist('/targets/target/*')=1
    OR @Targets.value('count(/targets/*)','int')<>@Targets.value('count(/targets/target)','int')
  THROW 51600,N'اختر حسابًا واحدًا على الأقل.',1;

 DECLARE @Selected table(ID int NULL,Revision int NULL);
 INSERT @Selected(ID,Revision)
 SELECT TRY_CONVERT(int,NULLIF(LTRIM(RTRIM(n.value('(@id)[1]','varchar(4000)'))),'')),TRY_CONVERT(int,NULLIF(LTRIM(RTRIM(n.value('(@revision)[1]','varchar(4000)'))),''))
 FROM @Targets.nodes('/targets/target') AS targets(n);
 IF EXISTS(SELECT 1 FROM @Selected WHERE ID IS NULL OR ID<=0 OR Revision IS NULL OR Revision<0)
    OR EXISTS(SELECT 1 FROM @Selected GROUP BY ID HAVING COUNT(*)>1)
  THROW 51600,N'قائمة الحسابات المختارة غير صالحة.',1;
 IF EXISTS(SELECT 1 FROM @Selected s WHERE NOT EXISTS(SELECT 1 FROM dbo.SystemGuide_AccessTargets(@Kind) a WHERE a.ID=s.ID))
  THROW 51600,N'أحد الحسابات المختارة غير متاح.',1;

 SET XACT_ABORT ON;
 BEGIN TRY
  BEGIN TRANSACTION;
  DECLARE @TargetID int=0,@Revision int;
  -- Acquire policy locks in the same order across overlapping batches.
  WHILE 1=1
  BEGIN
   SET @TargetID=(SELECT MIN(ID) FROM @Selected WHERE ID>@TargetID);
   IF @TargetID IS NULL BREAK;
   SELECT @Revision=Revision FROM @Selected WHERE ID=@TargetID;
   EXEC dbo.SystemGuide_SaveAccess @Actor=@Actor,@Kind=@Kind,@TargetID=@TargetID,
    @Revision=@Revision,@UseDefault=@UseDefault,@Grants=@Grants;
  END;
  COMMIT;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK;
  THROW;
 END CATCH;
END;
GO
