IF @@TRANCOUNT=0 THROW 51605,N'Run through the transactional deployment script.',1;

IF COL_LENGTH('dbo.SystemGuideCategories','BrandID') IS NULL
 ALTER TABLE dbo.SystemGuideCategories ADD BrandID int NULL REFERENCES dbo.Brands(ID);
GO
IF OBJECT_ID('dbo.CK_SystemGuideCategories_RootBrand','C') IS NULL
 ALTER TABLE dbo.SystemGuideCategories ADD CONSTRAINT CK_SystemGuideCategories_RootBrand CHECK (ParentID IS NULL OR BrandID IS NULL);
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_Categories @ID int=NULL,@ParentID int=NULL AS
 SELECT c.ID,c.ParentID,c.NameAr,c.NameEn,c.SortOrder,c.BrandID,b.Title_Ar BrandName,
        (SELECT COUNT(*) FROM dbo.SystemGuideCategories child WHERE child.ParentID=c.ID) ChildCount,
        (SELECT COUNT(*) FROM dbo.SystemGuides g WHERE g.CategoryID=c.ID) GuideCount
 FROM dbo.SystemGuideCategories c LEFT JOIN dbo.Brands b ON b.ID=c.BrandID
 WHERE (@ID IS NOT NULL AND c.ID=@ID)
    OR (@ID IS NULL AND (c.ParentID=@ParentID OR (c.ParentID IS NULL AND @ParentID IS NULL)))
 ORDER BY c.SortOrder,c.ID;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_SaveCategory
 @Actor int,@ID int,@NameAr nvarchar(200),@NameEn nvarchar(200),@SortOrder int,@ParentID int=NULL,@BrandID int=NULL
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51604,N'هذه الإدارة لمدير النظام فقط.',1;
 IF NULLIF(TRIM(@NameAr),N'') IS NULL OR NULLIF(TRIM(@NameEn),N'') IS NULL OR @SortOrder IS NULL OR @SortOrder<0
  THROW 51600,N'أدخل الاسمين والترتيب.',1;
 IF @ParentID IS NULL AND NOT EXISTS(SELECT 1 FROM dbo.Brands WHERE ID=@BrandID AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51600,N'اختر علامة تجارية فعالة للتصنيف الرئيسي.',1;
 IF @ParentID IS NOT NULL AND @BrandID IS NOT NULL
  THROW 51600,N'يتبع التصنيف الفرعي العلامة التجارية للتصنيف الرئيسي.',1;
 IF @ID=0
 BEGIN
  IF @ParentID IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.SystemGuideCategories WHERE ID=@ParentID) THROW 51600,N'التصنيف الرئيسي غير موجود.',1;
  INSERT dbo.SystemGuideCategories(NameAr,NameEn,SortOrder,ParentID,BrandID) OUTPUT inserted.ID VALUES(@NameAr,@NameEn,@SortOrder,@ParentID,@BrandID);
  RETURN;
 END;
 UPDATE dbo.SystemGuideCategories SET NameAr=@NameAr,NameEn=@NameEn,SortOrder=@SortOrder,BrandID=@BrandID WHERE ID=@ID AND (ParentID=@ParentID OR (ParentID IS NULL AND @ParentID IS NULL));
 IF @@ROWCOUNT=0 THROW 51600,N'التصنيف غير موجود.',1;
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

  DECLARE @CategoryScope table(ID int PRIMARY KEY);
  ;WITH AvailableCategories AS (
   SELECT c.ID FROM dbo.SystemGuideCategories c WITH(HOLDLOCK)
   WHERE c.ParentID IS NULL AND (c.BrandID IS NULL OR EXISTS(SELECT 1 FROM @Brands b WHERE b.ID=c.BrandID))
   UNION ALL
   SELECT c.ID FROM dbo.SystemGuideCategories c WITH(HOLDLOCK)
   JOIN AvailableCategories parent ON parent.ID=c.ParentID
  )
  INSERT @CategoryScope SELECT ID FROM AvailableCategories OPTION (MAXRECURSION 0);

  DECLARE @Readable table(ID int PRIMARY KEY,CategoryID int NOT NULL);
  INSERT @Readable
   SELECT g.ID,g.CategoryID FROM dbo.SystemGuides g WITH(HOLDLOCK) JOIN @CategoryScope scope ON scope.ID=g.CategoryID
   WHERE (g.BrandID IS NULL OR EXISTS(SELECT 1 FROM @Brands b WHERE b.ID=g.BrandID))
     AND (@GuideID IS NULL OR g.ID=@GuideID)
     AND (@MediaID IS NULL OR EXISTS(SELECT 1 FROM dbo.SystemGuideMedia m WHERE m.ID=@MediaID AND m.GuideID=g.ID AND m.SectionID IS NOT NULL));

  IF @MediaID IS NOT NULL
  BEGIN
   SELECT m.FileName,m.MediaType,m.Payload FROM dbo.SystemGuideMedia m JOIN @Readable r ON r.ID=m.GuideID
   WHERE m.ID=@MediaID AND m.SectionID IS NOT NULL;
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
    UNION ALL
    SELECT 'media',m.ID,m.SectionID,m.FileName,NULL,m.SortOrder,NULL,NULL,m.MediaType
    FROM dbo.SystemGuideMedia m JOIN @Readable r ON r.ID=m.GuideID WHERE m.SectionID IS NOT NULL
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
