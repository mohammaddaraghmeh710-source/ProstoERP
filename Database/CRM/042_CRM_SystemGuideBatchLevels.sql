IF @@TRANCOUNT=0 THROW 51605,N'Run through the transactional deployment script.',1;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_SetAccountLevelsBatch
 @Actor int,@Kind varchar(8),@Targets xml,@Levels xml
AS
BEGIN
 SET NOCOUNT ON;
 SET XACT_ABORT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51604,N'هذه الإدارة لمدير النظام فقط.',1;
 IF @Kind IS NULL OR @Kind NOT IN('employee','customer')
  THROW 51600,N'اختر نوع الحساب.',1;

 DECLARE @Accounts table(ID int NULL);
 DECLARE @Selected table(ID int NULL);
 INSERT @Accounts SELECT DISTINCT TRY_CONVERT(int,n.value('(@id)[1]','varchar(30)'))
  FROM @Targets.nodes('/targets/account') x(n);
 INSERT @Selected SELECT DISTINCT TRY_CONVERT(int,n.value('(@id)[1]','varchar(30)'))
  FROM @Levels.nodes('/levels/level') x(n);
 IF NOT EXISTS(SELECT 1 FROM @Accounts) OR EXISTS(SELECT 1 FROM @Accounts WHERE ID IS NULL OR ID<=0)
  THROW 51600,N'اختر حسابًا واحدًا على الأقل.',1;
 IF NOT EXISTS(SELECT 1 FROM @Selected) OR EXISTS(SELECT 1 FROM @Selected WHERE ID IS NULL OR ID<=0)
  THROW 51600,N'اختر مستوى واحدًا على الأقل.',1;

 BEGIN TRY
  BEGIN TRANSACTION;
  DECLARE @Lock int;
  EXEC @Lock=sys.sp_getapplock @Resource=N'SystemGuideLevels',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;
  IF @Lock<0 THROW 51600,N'يجري تحديث المستويات. حاول مجددًا.',1;
  IF EXISTS(SELECT 1 FROM @Accounts a WHERE NOT EXISTS(
     SELECT 1 FROM dbo.SystemGuideLevelTargets t WITH(HOLDLOCK) WHERE t.Kind=@Kind AND t.ID=a.ID))
   THROW 51600,N'أحد الحسابات المحددة لم يعد متاحًا.',1;
  IF EXISTS(SELECT 1 FROM @Selected s WHERE NOT EXISTS(SELECT 1 FROM dbo.SystemGuideLevels l WHERE l.ID=s.ID))
   THROW 51600,N'تغيّرت قائمة المستويات. أعد فتح الصفحة ثم حاول مجددًا.',1;

  DELETE link FROM dbo.SystemGuideLevelLinks link JOIN @Accounts a ON a.ID=link.TargetID
   WHERE link.TargetKind=@Kind;
  INSERT dbo.SystemGuideLevelLinks(LevelID,EmployeeID,CustomerID)
   SELECT s.ID,CASE WHEN @Kind='employee' THEN a.ID END,CASE WHEN @Kind='customer' THEN a.ID END
   FROM @Accounts a CROSS JOIN @Selected s;
  COMMIT;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK;
  THROW;
 END CATCH;
END;
GO
