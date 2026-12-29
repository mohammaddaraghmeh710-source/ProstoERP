IF @@TRANCOUNT=0 THROW 51605,N'Run through the transactional deployment script.',1;

IF OBJECT_ID('dbo.SystemGuideAccess','U') IS NULL
BEGIN
 CREATE TABLE dbo.SystemGuideAccess(
  TargetKind varchar(10) NOT NULL CHECK(TargetKind IN ('employee','customer')),
  TargetID int NOT NULL CHECK(TargetID>0),
  IsCustom bit NOT NULL,
  Revision int NOT NULL CHECK(Revision>0),
  CONSTRAINT PK_SystemGuideAccess PRIMARY KEY(TargetKind,TargetID)
 );
END;
IF OBJECT_ID('dbo.SystemGuideCategoryAccess','U') IS NULL
BEGIN
 CREATE TABLE dbo.SystemGuideCategoryAccess(
  TargetKind varchar(10) NOT NULL,TargetID int NOT NULL,
  CategoryID int NOT NULL REFERENCES dbo.SystemGuideCategories(ID) ON DELETE CASCADE,
  CONSTRAINT PK_SystemGuideCategoryAccess PRIMARY KEY(TargetKind,TargetID,CategoryID),
  CONSTRAINT FK_SystemGuideCategoryAccess_Policy FOREIGN KEY(TargetKind,TargetID) REFERENCES dbo.SystemGuideAccess(TargetKind,TargetID)
 );
 CREATE INDEX IX_SystemGuideCategoryAccess_Node ON dbo.SystemGuideCategoryAccess(CategoryID);
END;
IF OBJECT_ID('dbo.SystemGuideItemAccess','U') IS NULL
BEGIN
 CREATE TABLE dbo.SystemGuideItemAccess(
  TargetKind varchar(10) NOT NULL,TargetID int NOT NULL,
  GuideID int NOT NULL REFERENCES dbo.SystemGuides(ID) ON DELETE CASCADE,
  CONSTRAINT PK_SystemGuideItemAccess PRIMARY KEY(TargetKind,TargetID,GuideID),
  CONSTRAINT FK_SystemGuideItemAccess_Policy FOREIGN KEY(TargetKind,TargetID) REFERENCES dbo.SystemGuideAccess(TargetKind,TargetID)
 );
 CREATE INDEX IX_SystemGuideItemAccess_Node ON dbo.SystemGuideItemAccess(GuideID);
END;
IF OBJECT_ID('dbo.SystemGuideSectionAccess','U') IS NULL
BEGIN
 CREATE TABLE dbo.SystemGuideSectionAccess(
  TargetKind varchar(10) NOT NULL,TargetID int NOT NULL,
  SectionID int NOT NULL REFERENCES dbo.SystemGuideSections(ID) ON DELETE CASCADE,
  CONSTRAINT PK_SystemGuideSectionAccess PRIMARY KEY(TargetKind,TargetID,SectionID),
  CONSTRAINT FK_SystemGuideSectionAccess_Policy FOREIGN KEY(TargetKind,TargetID) REFERENCES dbo.SystemGuideAccess(TargetKind,TargetID)
 );
 CREATE INDEX IX_SystemGuideSectionAccess_Node ON dbo.SystemGuideSectionAccess(SectionID);
END;
GO
CREATE OR ALTER FUNCTION dbo.SystemGuide_AccessTargets(@Kind varchar(10))
RETURNS TABLE AS RETURN
(
 SELECT ID,FullName_Ar NameAr,FullName_En NameEn FROM dbo.UsersMembers
 WHERE @Kind='employee' AND Type<>7 AND IsActive=1 AND ISNULL(IsDeleted,0)=0
 UNION ALL
 SELECT a.ID,a.Name_AR,a.Name_EN FROM dbo.CRM_Accounts a JOIN dbo.Customer_Logins l ON l.AccountID=a.ID
 WHERE @Kind='customer' AND a.Is_Active=1 AND a.Is_Deleted=0 AND l.IsActive=1
);
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_AccessAdmin @Actor int,@Kind varchar(10),@TargetID int=0
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51604,N'هذه الإدارة لمدير النظام فقط.',1;
 IF @Kind IS NULL OR @Kind NOT IN('employee','customer') OR @TargetID IS NULL OR @TargetID<0
  THROW 51600,N'اختر نوع الحساب والحساب المطلوب.',1;
 IF @TargetID=0
 BEGIN
  SELECT ID,NameAr,NameEn FROM dbo.SystemGuide_AccessTargets(@Kind) ORDER BY NameAr,NameEn,ID;
  RETURN;
 END;
 IF NOT EXISTS(SELECT 1 FROM dbo.SystemGuide_AccessTargets(@Kind) WHERE ID=@TargetID)
  THROW 51600,N'الحساب غير متاح.',1;

 SET XACT_ABORT ON;
 BEGIN TRY
  BEGIN TRANSACTION;
  DECLARE @IsCustom bit=0,@Revision int=0;
  SELECT @IsCustom=IsCustom,@Revision=Revision FROM dbo.SystemGuideAccess WITH(HOLDLOCK)
  WHERE TargetKind=@Kind AND TargetID=@TargetID;

  SELECT n.Kind,n.ID,n.ParentKind,n.ParentID,n.NameAr,n.NameEn,n.SortOrder,
         CONVERT(bit,CASE WHEN @IsCustom=0 OR n.GrantID IS NOT NULL THEN 1 ELSE 0 END) Allowed,
         @IsCustom IsCustom,@Revision Revision
  FROM (
   SELECT 'category' Kind,c.ID,CASE WHEN c.ParentID IS NOT NULL THEN 'category' END ParentKind,
          c.ParentID,c.NameAr,c.NameEn,c.SortOrder,a.CategoryID GrantID
   FROM dbo.SystemGuideCategories c
   LEFT JOIN dbo.SystemGuideCategoryAccess a ON a.TargetKind=@Kind AND a.TargetID=@TargetID AND a.CategoryID=c.ID
   UNION ALL
   SELECT 'guide',g.ID,'category',g.CategoryID,g.NameAr,g.NameEn,g.SortOrder,a.GuideID
   FROM dbo.SystemGuides g
   LEFT JOIN dbo.SystemGuideItemAccess a ON a.TargetKind=@Kind AND a.TargetID=@TargetID AND a.GuideID=g.ID
   UNION ALL
   SELECT 'section',s.ID,'guide',s.GuideID,s.TitleAr,s.TitleEn,s.SortOrder,a.SectionID
   FROM dbo.SystemGuideSections s
   LEFT JOIN dbo.SystemGuideSectionAccess a ON a.TargetKind=@Kind AND a.TargetID=@TargetID AND a.SectionID=s.ID
   UNION ALL
   SELECT 'state',0,NULL,NULL,N'',N'',0,NULL
   WHERE NOT EXISTS(SELECT 1 FROM dbo.SystemGuideCategories)
  ) n
  ORDER BY n.Kind,n.SortOrder,n.ID;
  COMMIT;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK;
  THROW;
 END CATCH
END;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_SaveAccess
 @Actor int,@Kind varchar(10),@TargetID int,@Revision int,@UseDefault bit,@Grants xml
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51604,N'هذه الإدارة لمدير النظام فقط.',1;
 IF @Kind IS NULL OR @Kind NOT IN('employee','customer') OR @TargetID IS NULL OR @TargetID<=0
    OR @Revision IS NULL OR @Revision<0 OR @UseDefault IS NULL
  THROW 51600,N'اختر نوع الحساب والحساب المطلوب.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.SystemGuide_AccessTargets(@Kind) WHERE ID=@TargetID)
  THROW 51600,N'الحساب غير متاح.',1;

 DECLARE @Nodes table(Kind varchar(16) NOT NULL,ID int NULL);
 IF @UseDefault=0
 BEGIN
  IF @Grants IS NULL OR @Grants.value('count(/*)','int')<>1 OR @Grants.exist('/grants')<>1
     OR @Grants.value('count(/grants/*)','int')<>@Grants.value('count(/grants/node)','int')
   THROW 51600,N'قائمة الصلاحيات غير صالحة.',1;
  INSERT @Nodes SELECT n.value('(@kind)[1]','varchar(16)'),TRY_CONVERT(int,n.value('(@id)[1]','varchar(24)'))
  FROM @Grants.nodes('/grants/node') AS grants(n)
  WHERE n.exist('@kind')=1;
  IF @@ROWCOUNT<>@Grants.value('count(/grants/node)','int')
   OR EXISTS(SELECT 1 FROM @Nodes WHERE ID IS NULL OR ID<=0 OR Kind NOT IN('category','guide','section'))
   OR EXISTS(SELECT 1 FROM @Nodes GROUP BY Kind,ID HAVING COUNT(*)>1)
   THROW 51600,N'قائمة الصلاحيات غير صالحة.',1;
 END;

 SET XACT_ABORT ON;
 BEGIN TRY
  BEGIN TRANSACTION;
  DECLARE @Current int=0;
  SELECT @Current=Revision FROM dbo.SystemGuideAccess WITH(UPDLOCK,HOLDLOCK)
  WHERE TargetKind=@Kind AND TargetID=@TargetID;
  IF @Current<>@Revision
   THROW 51600,N'تغيّرت صلاحيات هذا الحساب. أعد فتح الحساب قبل الحفظ.',1;

  IF EXISTS(SELECT 1 FROM @Nodes n WHERE n.Kind='category' AND NOT EXISTS(
    SELECT 1 FROM dbo.SystemGuideCategories c WITH(HOLDLOCK) WHERE c.ID=n.ID))
   OR EXISTS(SELECT 1 FROM @Nodes n WHERE n.Kind='guide' AND NOT EXISTS(
    SELECT 1 FROM dbo.SystemGuides g WITH(HOLDLOCK) WHERE g.ID=n.ID))
   OR EXISTS(SELECT 1 FROM @Nodes n WHERE n.Kind='section' AND NOT EXISTS(
    SELECT 1 FROM dbo.SystemGuideSections s WITH(HOLDLOCK) WHERE s.ID=n.ID))
   THROW 51600,N'تغيّرت عناصر دليل العمل. أعد فتح الحساب قبل الحفظ.',1;

  IF @Current=0
   INSERT dbo.SystemGuideAccess(TargetKind,TargetID,IsCustom,Revision)
   VALUES(@Kind,@TargetID,1-@UseDefault,1);
  ELSE
   UPDATE dbo.SystemGuideAccess SET IsCustom=1-@UseDefault,Revision=@Current+1
   WHERE TargetKind=@Kind AND TargetID=@TargetID;

  DELETE dbo.SystemGuideCategoryAccess WHERE TargetKind=@Kind AND TargetID=@TargetID;
  DELETE dbo.SystemGuideItemAccess WHERE TargetKind=@Kind AND TargetID=@TargetID;
  DELETE dbo.SystemGuideSectionAccess WHERE TargetKind=@Kind AND TargetID=@TargetID;
  INSERT dbo.SystemGuideCategoryAccess(TargetKind,TargetID,CategoryID)
   SELECT @Kind,@TargetID,ID FROM @Nodes WHERE Kind='category';
  INSERT dbo.SystemGuideItemAccess(TargetKind,TargetID,GuideID)
   SELECT @Kind,@TargetID,ID FROM @Nodes WHERE Kind='guide';
  INSERT dbo.SystemGuideSectionAccess(TargetKind,TargetID,SectionID)
   SELECT @Kind,@TargetID,ID FROM @Nodes WHERE Kind='section';
  COMMIT;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK;
  THROW;
 END CATCH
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

  DECLARE @Kind varchar(10)=CASE WHEN @AccountID IS NULL THEN 'employee' ELSE 'customer' END,
          @TargetID int=COALESCE(@AccountID,@Actor),@IsCustom bit=0;
  SELECT @IsCustom=IsCustom FROM dbo.SystemGuideAccess WITH(HOLDLOCK)
  WHERE TargetKind=@Kind AND TargetID=@TargetID;

  DECLARE @AllowedCategories table(ID int PRIMARY KEY);
  IF @IsCustom=1
  BEGIN
   -- Starting at granted roots makes a missing ancestor deny the entire branch.
   INSERT @AllowedCategories
   SELECT c.ID FROM dbo.SystemGuideCategories c JOIN dbo.SystemGuideCategoryAccess a ON a.CategoryID=c.ID
   WHERE a.TargetKind=@Kind AND a.TargetID=@TargetID AND c.ParentID IS NULL;
   WHILE @@ROWCOUNT>0
   BEGIN
    INSERT @AllowedCategories
    SELECT c.ID FROM dbo.SystemGuideCategories c JOIN @AllowedCategories p ON p.ID=c.ParentID
    JOIN dbo.SystemGuideCategoryAccess a ON a.CategoryID=c.ID
    WHERE a.TargetKind=@Kind AND a.TargetID=@TargetID
      AND NOT EXISTS(SELECT 1 FROM @AllowedCategories existing WHERE existing.ID=c.ID);
   END;
  END;

  DECLARE @Readable table(ID int PRIMARY KEY,CategoryID int NOT NULL);
  INSERT @Readable
   SELECT g.ID,g.CategoryID FROM dbo.SystemGuides g WITH(HOLDLOCK)
   WHERE (g.BrandID IS NULL OR EXISTS(SELECT 1 FROM @Brands b WHERE b.ID=g.BrandID))
     AND (@IsCustom=0 OR (EXISTS(SELECT 1 FROM @AllowedCategories c WHERE c.ID=g.CategoryID)
          AND EXISTS(SELECT 1 FROM dbo.SystemGuideItemAccess a
                     WHERE a.TargetKind=@Kind AND a.TargetID=@TargetID AND a.GuideID=g.ID)))
     AND (@GuideID IS NULL OR g.ID=@GuideID)
     AND (@MediaID IS NULL OR EXISTS(SELECT 1 FROM dbo.SystemGuideMedia m WHERE m.ID=@MediaID AND m.GuideID=g.ID AND m.SectionID IS NOT NULL));

  IF @MediaID IS NOT NULL
  BEGIN
   SELECT m.FileName,m.MediaType,m.Payload FROM dbo.SystemGuideMedia m JOIN @Readable r ON r.ID=m.GuideID
   WHERE m.ID=@MediaID AND m.SectionID IS NOT NULL
     AND (@IsCustom=0 OR EXISTS(SELECT 1 FROM dbo.SystemGuideSectionAccess a
          WHERE a.TargetKind=@Kind AND a.TargetID=@TargetID AND a.SectionID=m.SectionID));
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
    WHERE @IsCustom=0 OR EXISTS(SELECT 1 FROM dbo.SystemGuideSectionAccess a
          WHERE a.TargetKind=@Kind AND a.TargetID=@TargetID AND a.SectionID=s.ID)
    UNION ALL
    SELECT 'media',m.ID,m.SectionID,m.FileName,NULL,m.SortOrder,NULL,NULL,m.MediaType
    FROM dbo.SystemGuideMedia m JOIN @Readable r ON r.ID=m.GuideID WHERE m.SectionID IS NOT NULL
      AND (@IsCustom=0 OR EXISTS(SELECT 1 FROM dbo.SystemGuideSectionAccess a
           WHERE a.TargetKind=@Kind AND a.TargetID=@TargetID AND a.SectionID=m.SectionID))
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



