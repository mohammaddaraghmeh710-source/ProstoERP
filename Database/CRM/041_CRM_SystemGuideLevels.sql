IF @@TRANCOUNT=0 THROW 51605,N'Run through the transactional deployment script.',1;

IF OBJECT_ID('dbo.SystemGuideLevels','U') IS NULL
BEGIN
 CREATE TABLE dbo.SystemGuideLevels(
  ID int IDENTITY PRIMARY KEY,
  NameAr nvarchar(200) NOT NULL, NameEn nvarchar(200) NOT NULL,
  SortOrder int NOT NULL CHECK(SortOrder>=0)
 );
 CREATE TABLE dbo.SystemGuideLevelLinks(
  LevelID int NOT NULL REFERENCES dbo.SystemGuideLevels(ID) ON DELETE CASCADE,
  CategoryID int NULL REFERENCES dbo.SystemGuideCategories(ID) ON DELETE CASCADE,
  GuideID int NULL REFERENCES dbo.SystemGuides(ID) ON DELETE CASCADE,
  SectionID int NULL REFERENCES dbo.SystemGuideSections(ID) ON DELETE CASCADE,
  EmployeeID int NULL REFERENCES dbo.UsersMembers(ID) ON DELETE CASCADE,
  CustomerID int NULL REFERENCES dbo.CRM_Accounts(ID) ON DELETE CASCADE,
  TargetKind AS (CASE WHEN CategoryID IS NOT NULL THEN 'category' WHEN GuideID IS NOT NULL THEN 'guide'
    WHEN SectionID IS NOT NULL THEN 'section' WHEN EmployeeID IS NOT NULL THEN 'employee' ELSE 'customer' END) PERSISTED,
  TargetID AS COALESCE(CategoryID,GuideID,SectionID,EmployeeID,CustomerID) PERSISTED,
  CONSTRAINT CK_SystemGuideLevelLinks_Target CHECK (
   CASE WHEN CategoryID IS NULL THEN 0 ELSE 1 END + CASE WHEN GuideID IS NULL THEN 0 ELSE 1 END +
   CASE WHEN SectionID IS NULL THEN 0 ELSE 1 END + CASE WHEN EmployeeID IS NULL THEN 0 ELSE 1 END +
   CASE WHEN CustomerID IS NULL THEN 0 ELSE 1 END = 1)
 );
 CREATE UNIQUE CLUSTERED INDEX IX_SystemGuideLevelLinks_Target ON dbo.SystemGuideLevelLinks(TargetKind,TargetID,LevelID);
 CREATE INDEX IX_SystemGuideLevelLinks_Level ON dbo.SystemGuideLevelLinks(LevelID);
END;
GO
CREATE OR ALTER VIEW dbo.SystemGuideLevelTargets AS
 SELECT 'category' Kind,ID,ParentID,NameAr,NameEn FROM dbo.SystemGuideCategories
 UNION ALL SELECT 'guide',ID,CategoryID,NameAr,NameEn FROM dbo.SystemGuides
 UNION ALL SELECT 'section',ID,GuideID,TitleAr,TitleEn FROM dbo.SystemGuideSections
 UNION ALL SELECT 'employee',ID,NULL,FullName_Ar,FullName_En FROM dbo.UsersMembers
  WHERE Type<>7 AND ISNULL(IsDeleted,0)=0
 UNION ALL SELECT 'customer',ID,NULL,Name_AR,Name_EN FROM dbo.CRM_Accounts WHERE Is_Deleted=0;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_LevelTargets @Actor int,@Kind varchar(8),@TargetID int=NULL
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51604,N'هذه الإدارة لمدير النظام فقط.',1;
 SELECT ID,ParentID,NameAr,NameEn FROM dbo.SystemGuideLevelTargets
 WHERE Kind=@Kind AND (@TargetID IS NULL OR ID=@TargetID) ORDER BY NameAr,NameEn,ID;
END;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_Levels @Actor int,@Kind varchar(8)=NULL,@TargetID int=NULL
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51604,N'هذه الإدارة لمدير النظام فقط.',1;
 SELECT l.ID,l.NameAr,l.NameEn,l.SortOrder,CONVERT(bit,CASE WHEN x.LevelID IS NULL THEN 0 ELSE 1 END) Selected
 FROM dbo.SystemGuideLevels l LEFT JOIN dbo.SystemGuideLevelLinks x
  ON x.TargetKind=@Kind AND x.TargetID=@TargetID AND x.LevelID=l.ID
 ORDER BY l.SortOrder,l.ID;
END;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_SaveLevel
 @Actor int,@ID int,@NameAr nvarchar(200)=NULL,@NameEn nvarchar(200)=NULL,@SortOrder int=NULL,@Delete bit=0
AS
BEGIN
 SET NOCOUNT ON;
 SET XACT_ABORT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51604,N'هذه الإدارة لمدير النظام فقط.',1;
 IF @ID IS NULL OR @ID<0 THROW 51600,N'المستوى غير موجود.',1;
 IF @Delete=0 AND (NULLIF(TRIM(@NameAr),N'') IS NULL OR NULLIF(TRIM(@NameEn),N'') IS NULL OR @SortOrder IS NULL OR @SortOrder<0)
  THROW 51600,N'أدخل الاسمين والترتيب.',1;
 BEGIN TRY
  BEGIN TRANSACTION;
  DECLARE @Lock int;
  EXEC @Lock=sys.sp_getapplock @Resource=N'SystemGuideLevels',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;
  IF @Lock<0 THROW 51600,N'يجري تحديث المستويات. حاول مجددًا.',1;
  IF @Delete=1
  BEGIN
   IF EXISTS(SELECT 1 FROM dbo.SystemGuideLevelLinks WHERE LevelID=@ID AND TargetKind IN('category','guide','section'))
    THROW 51600,N'أزل ارتباط المستوى بالتصنيفات والأدلة والأقسام قبل حذفه.',1;
   DELETE dbo.SystemGuideLevels WHERE ID=@ID;
   IF @@ROWCOUNT=0 THROW 51600,N'المستوى غير موجود.',1;
  END
  ELSE IF @ID=0 INSERT dbo.SystemGuideLevels(NameAr,NameEn,SortOrder) VALUES(TRIM(@NameAr),TRIM(@NameEn),@SortOrder);
  ELSE
  BEGIN
   UPDATE dbo.SystemGuideLevels SET NameAr=TRIM(@NameAr),NameEn=TRIM(@NameEn),SortOrder=@SortOrder WHERE ID=@ID;
   IF @@ROWCOUNT=0 THROW 51600,N'المستوى غير موجود.',1;
  END;
  COMMIT;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK;
  THROW;
 END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_SetLevels @Actor int,@Kind varchar(8),@TargetID int,@Levels xml
AS
BEGIN
 SET NOCOUNT ON;
 SET XACT_ABORT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51604,N'هذه الإدارة لمدير النظام فقط.',1;
 IF ISNULL(@Levels.exist('/levels'),0)<>1 THROW 51600,N'اختيار المستويات غير صالح.',1;
 DECLARE @Selected table(ID int NOT NULL PRIMARY KEY);
 IF EXISTS(SELECT 1 FROM @Levels.nodes('/levels/level') x(n) WHERE
   ISNULL(TRY_CONVERT(int,n.value('(@id)[1]','varchar(30)')),0)<=0)
  THROW 51600,N'اختيار المستويات غير صالح.',1;
 INSERT @Selected SELECT DISTINCT n.value('(@id)[1]','int') FROM @Levels.nodes('/levels/level') x(n);
 BEGIN TRY
  BEGIN TRANSACTION;
  DECLARE @Lock int;
  EXEC @Lock=sys.sp_getapplock @Resource=N'SystemGuideLevels',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;
  IF @Lock<0 THROW 51600,N'يجري تحديث المستويات. حاول مجددًا.',1;
  IF NOT EXISTS(SELECT 1 FROM dbo.SystemGuideLevelTargets WHERE Kind=@Kind AND ID=@TargetID)
   THROW 51600,N'العنصر المطلوب غير موجود.',1;
  IF EXISTS(SELECT 1 FROM @Selected s WHERE NOT EXISTS(SELECT 1 FROM dbo.SystemGuideLevels l WHERE l.ID=s.ID))
   THROW 51600,N'تغيّرت قائمة المستويات. أعد فتح الصفحة ثم حاول مجددًا.',1;
  DELETE dbo.SystemGuideLevelLinks WHERE TargetKind=@Kind AND TargetID=@TargetID;
  INSERT dbo.SystemGuideLevelLinks(LevelID,CategoryID,GuideID,SectionID,EmployeeID,CustomerID)
  SELECT ID,CASE WHEN @Kind='category' THEN @TargetID END,CASE WHEN @Kind='guide' THEN @TargetID END,
   CASE WHEN @Kind='section' THEN @TargetID END,CASE WHEN @Kind='employee' THEN @TargetID END,
   CASE WHEN @Kind='customer' THEN @TargetID END FROM @Selected;
  COMMIT;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK;
  THROW;
 END CATCH;
END;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_Read
 @Actor int=NULL,@AccountID int=NULL,@Stamp uniqueidentifier=NULL,
 @CategoryID int=NULL,@GuideID int=NULL,@MediaID int=NULL
AS
BEGIN
 SET NOCOUNT ON;
 SET XACT_ABORT ON;
 BEGIN TRY
  BEGIN TRANSACTION;
  DECLARE @Brands table(ID int PRIMARY KEY);
  IF @AccountID IS NOT NULL AND @Actor IS NULL
  BEGIN
   EXEC dbo.Customer_WriteCheck @AccountID,@Stamp;
   INSERT @Brands SELECT b.ID FROM dbo.CRM_Account_Brands ab WITH(HOLDLOCK)
   JOIN dbo.Brands b WITH(HOLDLOCK) ON b.ID=ab.Brand_ID AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0
   WHERE ab.Account_ID=@AccountID;
  END
  ELSE IF @Actor IS NOT NULL AND @AccountID IS NULL
  BEGIN
   DECLARE @Type int,@BrandID int;
   SELECT @Type=Type,@BrandID=Brand_ID FROM dbo.UsersMembers WITH(HOLDLOCK)
   WHERE ID=@Actor AND Type<>7 AND IsActive=1 AND ISNULL(IsDeleted,0)=0;
   IF @Type IS NULL THROW 51604,N'يلزم حساب موظف فعال.',1;
   INSERT @Brands SELECT ID FROM dbo.Brands WITH(HOLDLOCK)
   WHERE ID=@BrandID AND IsActive=1 AND ISNULL(IsDeleted,0)=0;
  END
  ELSE THROW 51604,N'يلزم تسجيل الدخول.',1;

  DECLARE @Blocked table(Kind varchar(8),ID int,PRIMARY KEY(Kind,ID));
  INSERT @Blocked
   SELECT assigned.TargetKind,assigned.TargetID
   FROM dbo.SystemGuideLevelLinks assigned WITH(HOLDLOCK)
   LEFT JOIN dbo.SystemGuideLevelLinks owned WITH(HOLDLOCK)
    ON owned.TargetKind=CASE WHEN @Actor IS NOT NULL THEN 'employee' ELSE 'customer' END
    AND owned.TargetID=COALESCE(@Actor,@AccountID) AND owned.LevelID=assigned.LevelID
   WHERE assigned.TargetKind IN('category','guide','section')
   GROUP BY assigned.TargetKind,assigned.TargetID HAVING COUNT(owned.LevelID)=0;

  DECLARE @CategoryScope table(ID int PRIMARY KEY);
  DECLARE @Available table(ID int PRIMARY KEY,ParentID int,BrandID int,INDEX IX_Parent NONCLUSTERED (ParentID));
  INSERT @Available
   SELECT c.ID,c.ParentID,c.BrandID FROM dbo.SystemGuideCategories c WITH(HOLDLOCK)
   WHERE NOT EXISTS(SELECT 1 FROM @Blocked blocked WHERE blocked.Kind='category' AND blocked.ID=c.ID);
  ;WITH AvailableCategories AS (
   SELECT c.ID FROM @Available c
   WHERE c.ParentID IS NULL AND (c.BrandID IS NULL OR EXISTS(SELECT 1 FROM @Brands b WHERE b.ID=c.BrandID))
   UNION ALL
   SELECT c.ID FROM @Available c
   JOIN AvailableCategories parent ON parent.ID=c.ParentID
  )
  INSERT @CategoryScope SELECT ID FROM AvailableCategories OPTION (MAXRECURSION 0);

  DECLARE @Readable table(ID int PRIMARY KEY,CategoryID int NOT NULL);
  INSERT @Readable
   SELECT g.ID,g.CategoryID FROM dbo.SystemGuides g WITH(HOLDLOCK) JOIN @CategoryScope scope ON scope.ID=g.CategoryID
   WHERE (g.BrandID IS NULL OR EXISTS(SELECT 1 FROM @Brands b WHERE b.ID=g.BrandID))
     AND NOT EXISTS(SELECT 1 FROM @Blocked blocked WHERE blocked.Kind='guide' AND blocked.ID=g.ID)
     AND (@GuideID IS NULL OR g.ID=@GuideID)
     AND (@MediaID IS NULL OR EXISTS(SELECT 1 FROM dbo.SystemGuideMedia m WHERE m.ID=@MediaID AND m.GuideID=g.ID AND m.SectionID IS NOT NULL));

  IF @MediaID IS NOT NULL
  BEGIN
   SELECT m.FileName,m.MediaType,m.Payload FROM dbo.SystemGuideMedia m JOIN @Readable r ON r.ID=m.GuideID
   WHERE m.ID=@MediaID AND m.SectionID IS NOT NULL
    AND NOT EXISTS(SELECT 1 FROM @Blocked blocked WHERE blocked.Kind='section' AND blocked.ID=m.SectionID);
  END
  ELSE IF @GuideID IS NOT NULL
  BEGIN
   SELECT v.* FROM (
    SELECT 'guide' Kind,g.ID,g.CategoryID ParentID,g.NameAr,g.NameEn,0 SortOrder,
           CONVERT(nvarchar(max),NULL) DetailsAr,CONVERT(nvarchar(max),NULL) DetailsEn,CONVERT(varchar(30),NULL) MediaType
    FROM dbo.SystemGuides g JOIN @Readable r ON r.ID=g.ID
    UNION ALL
    SELECT 'section',s.ID,s.GuideID,s.TitleAr,s.TitleEn,s.SortOrder,s.DetailsAr,s.DetailsEn,NULL
    FROM dbo.SystemGuideSections s JOIN @Readable r ON r.ID=s.GuideID
    WHERE NOT EXISTS(SELECT 1 FROM @Blocked blocked WHERE blocked.Kind='section' AND blocked.ID=s.ID)
    UNION ALL
    SELECT 'media',m.ID,m.SectionID,m.FileName,NULL,m.SortOrder,NULL,NULL,m.MediaType
    FROM dbo.SystemGuideMedia m JOIN @Readable r ON r.ID=m.GuideID WHERE m.SectionID IS NOT NULL
     AND NOT EXISTS(SELECT 1 FROM @Blocked blocked WHERE blocked.Kind='section' AND blocked.ID=m.SectionID)
   ) v ORDER BY SortOrder,ID;
  END
  ELSE
  BEGIN
   DECLARE @Categories table(ID int PRIMARY KEY);
   INSERT @Categories SELECT DISTINCT CategoryID FROM @Readable;
   WHILE @@ROWCOUNT>0
   BEGIN
    INSERT @Categories
    SELECT DISTINCT c.ParentID FROM dbo.SystemGuideCategories c JOIN @Categories x ON x.ID=c.ID
    WHERE c.ParentID IS NOT NULL AND NOT EXISTS(SELECT 1 FROM @Categories p WHERE p.ID=c.ParentID);
   END;

   SELECT v.* FROM (
    SELECT 'category' Kind,c.ID,c.ParentID,c.NameAr,c.NameEn,c.SortOrder,
           (SELECT COUNT(*) FROM dbo.SystemGuideCategories child JOIN @Categories visible ON visible.ID=child.ID WHERE child.ParentID=c.ID) ChildCount,
           (SELECT COUNT(*) FROM @Readable r WHERE r.CategoryID=c.ID) GuideCount,0 RootCount
    FROM dbo.SystemGuideCategories c JOIN @Categories x ON x.ID=c.ID
    WHERE c.ParentID=@CategoryID OR (c.ParentID IS NULL AND @CategoryID IS NULL)
    UNION ALL
    SELECT 'current',c.ID,c.ParentID,c.NameAr,c.NameEn,c.SortOrder,0,0,0
    FROM dbo.SystemGuideCategories c JOIN @Categories x ON x.ID=c.ID WHERE c.ID=@CategoryID
    UNION ALL
    SELECT 'guide',g.ID,g.CategoryID,g.NameAr,g.NameEn,g.SortOrder,0,0,0
    FROM dbo.SystemGuides g JOIN @Readable r ON r.ID=g.ID WHERE g.CategoryID=@CategoryID
    UNION ALL
    SELECT 'stats',0,NULL,N'',N'',0,
           (SELECT COUNT(*) FROM dbo.SystemGuideCategories c JOIN @Categories x ON x.ID=c.ID WHERE c.ParentID IS NOT NULL),
           (SELECT COUNT(*) FROM @Readable),
           (SELECT COUNT(*) FROM dbo.SystemGuideCategories c JOIN @Categories x ON x.ID=c.ID WHERE c.ParentID IS NULL)
   ) v ORDER BY SortOrder,ID;
  END;
  COMMIT;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK;
  THROW;
 END CATCH
END;
GO
