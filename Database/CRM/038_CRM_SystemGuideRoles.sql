IF @@TRANCOUNT=0 THROW 51605,N'Run through the transactional deployment script.',1;

IF OBJECT_ID('dbo.SystemGuideRoles','U') IS NULL
BEGIN
 CREATE TABLE dbo.SystemGuideRoles(
  ID int IDENTITY PRIMARY KEY, Name nvarchar(150) NOT NULL UNIQUE,
  Revision int NOT NULL CHECK(Revision>0)
 );
 CREATE TABLE dbo.SystemGuideRoleGrants(
  ID int IDENTITY PRIMARY KEY,
  RoleID int NOT NULL REFERENCES dbo.SystemGuideRoles(ID) ON DELETE CASCADE,
  CategoryID int NULL REFERENCES dbo.SystemGuideCategories(ID) ON DELETE CASCADE,
  GuideID int NULL REFERENCES dbo.SystemGuides(ID) ON DELETE CASCADE,
  SectionID int NULL REFERENCES dbo.SystemGuideSections(ID) ON DELETE CASCADE,
  MediaID int NULL REFERENCES dbo.SystemGuideMedia(ID) ON DELETE CASCADE,
  CHECK (CASE WHEN CategoryID IS NULL THEN 0 ELSE 1 END + CASE WHEN GuideID IS NULL THEN 0 ELSE 1 END
       + CASE WHEN SectionID IS NULL THEN 0 ELSE 1 END + CASE WHEN MediaID IS NULL THEN 0 ELSE 1 END = 1)
 );
 CREATE INDEX IX_SystemGuideRoleGrants_Role ON dbo.SystemGuideRoleGrants(RoleID);
 CREATE INDEX IX_SystemGuideRoleGrants_Category ON dbo.SystemGuideRoleGrants(CategoryID) WHERE CategoryID IS NOT NULL;
 CREATE INDEX IX_SystemGuideRoleGrants_Guide ON dbo.SystemGuideRoleGrants(GuideID) WHERE GuideID IS NOT NULL;
 CREATE INDEX IX_SystemGuideRoleGrants_Section ON dbo.SystemGuideRoleGrants(SectionID) WHERE SectionID IS NOT NULL;
 CREATE INDEX IX_SystemGuideRoleGrants_Media ON dbo.SystemGuideRoleGrants(MediaID) WHERE MediaID IS NOT NULL;
END;
GO
CREATE OR ALTER VIEW dbo.SystemGuideRoleCatalog AS
 SELECT 'category' Kind,ID,CASE WHEN ParentID IS NOT NULL THEN 'category' END ParentKind,ParentID,NameAr,NameEn,SortOrder
 FROM dbo.SystemGuideCategories
 UNION ALL
 SELECT 'guide',ID,'category',CategoryID,NameAr,NameEn,SortOrder FROM dbo.SystemGuides
 UNION ALL
 SELECT 'section',ID,'guide',GuideID,TitleAr,TitleEn,SortOrder FROM dbo.SystemGuideSections
 UNION ALL
 SELECT 'media',ID,CASE WHEN SectionID IS NULL THEN 'guide' ELSE 'section' END,COALESCE(SectionID,GuideID),
        FileName,N'',SortOrder FROM dbo.SystemGuideMedia;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_Roles @Actor int,@RoleID int=NULL
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51604,N'هذه الإدارة لمدير النظام فقط.',1;
 IF @RoleID IS NULL
 BEGIN
  SELECT ID,Name,Revision FROM dbo.SystemGuideRoles ORDER BY Name,ID;
  RETURN;
 END;
 SELECT n.*,CONVERT(bit,CASE WHEN a.ID IS NULL THEN 0 ELSE 1 END) Allowed
 FROM dbo.SystemGuideRoleCatalog n
 LEFT JOIN dbo.SystemGuideRoleGrants a ON a.RoleID=@RoleID AND
  ((n.Kind='category' AND a.CategoryID=n.ID) OR (n.Kind='guide' AND a.GuideID=n.ID)
   OR (n.Kind='section' AND a.SectionID=n.ID) OR (n.Kind='media' AND a.MediaID=n.ID))
 ORDER BY n.SortOrder,n.ID;
END;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_SaveRole
 @Actor int,@RoleID int,@Revision int,@Name nvarchar(150),@Grants xml
AS
BEGIN
 SET NOCOUNT ON;
 SET XACT_ABORT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51604,N'هذه الإدارة لمدير النظام فقط.',1;
 SET @Name=LTRIM(RTRIM(@Name));
 IF ISNULL(@Name,N'')=N'' THROW 51600,N'أدخل اسم الدور.',1;
 IF @RoleID IS NULL OR @RoleID<0 OR @Revision IS NULL OR @Revision<0 OR ISNULL(@Grants.exist('/grants'),0)<>1
  THROW 51600,N'بيانات الدور غير صالحة.',1;
 DECLARE @Nodes table(Kind varchar(20),ID int,PRIMARY KEY(Kind,ID));
 IF EXISTS(SELECT 1 FROM @Grants.nodes('/grants/node') x(n)
  WHERE ISNULL(TRY_CONVERT(int,n.value('(@id)[1]','varchar(30)')),0)<=0
   OR ISNULL(n.value('(@kind)[1]','varchar(20)'),'') NOT IN ('category','guide','section','media'))
  THROW 51600,N'اختيار غير صالح في شجرة الصلاحيات.',1;
 INSERT @Nodes SELECT DISTINCT n.value('(@kind)[1]','varchar(20)'),n.value('(@id)[1]','int')
 FROM @Grants.nodes('/grants/node') x(n);

 BEGIN TRY
  BEGIN TRANSACTION;
  IF EXISTS(SELECT 1 FROM @Nodes x LEFT JOIN dbo.SystemGuideRoleCatalog n ON n.Kind=x.Kind AND n.ID=x.ID
   WHERE n.ID IS NULL OR (n.ParentID IS NOT NULL AND NOT EXISTS
    (SELECT 1 FROM @Nodes p WHERE p.Kind=n.ParentKind AND p.ID=n.ParentID)))
   THROW 51600,N'تغيّرت عناصر دليل العمل أو لم يكتمل مسار أحد العناصر. أعد فتح الدور ثم حاول مجددًا.',1;
  IF @RoleID=0
  BEGIN
   INSERT dbo.SystemGuideRoles(Name,Revision) VALUES(@Name,1);
   SET @RoleID=CONVERT(int,SCOPE_IDENTITY());
  END
  ELSE
  BEGIN
   UPDATE dbo.SystemGuideRoles SET Name=@Name,Revision=Revision+1 WHERE ID=@RoleID AND Revision=@Revision;
   IF @@ROWCOUNT=0 THROW 51600,N'تغيّر هذا الدور أثناء التعديل. أعد فتحه ثم حاول مجددًا.',1;
   DELETE FROM dbo.SystemGuideRoleGrants WHERE RoleID=@RoleID;
  END;
  INSERT dbo.SystemGuideRoleGrants(RoleID,CategoryID,GuideID,SectionID,MediaID)
  SELECT @RoleID,CASE WHEN Kind='category' THEN ID END,CASE WHEN Kind='guide' THEN ID END,
   CASE WHEN Kind='section' THEN ID END,CASE WHEN Kind='media' THEN ID END FROM @Nodes;
  COMMIT;
  SELECT @RoleID ID;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK;
  IF ERROR_NUMBER() IN (2601,2627) THROW 51600,N'يوجد دور بهذا الاسم بالفعل.',1;
  THROW;
 END CATCH;
END;
GO
