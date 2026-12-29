-- Apply in a transaction after the existing guide migrations.
SET XACT_ABORT ON;
IF COL_LENGTH('dbo.SystemGuideMedia','StoragePath') IS NULL
 ALTER TABLE dbo.SystemGuideMedia ADD StoragePath nvarchar(260) NULL;
IF COL_LENGTH('dbo.SystemGuideMedia','IsInline') IS NULL
 ALTER TABLE dbo.SystemGuideMedia ADD IsInline bit NOT NULL CONSTRAINT DF_SystemGuideMedia_IsInline DEFAULT(0);
GO
IF NOT EXISTS(SELECT 1 FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID('dbo.SystemGuideMedia') AND name='CK_SystemGuideMedia_Type')
BEGIN
 DECLARE @legacyMediaType sysname;
 SELECT TOP(1) @legacyMediaType=name FROM sys.check_constraints
 WHERE parent_object_id=OBJECT_ID('dbo.SystemGuideMedia')
   AND definition LIKE '%image/jpeg%' AND definition LIKE '%video/webm%';
 IF @legacyMediaType IS NOT NULL
 BEGIN
  DECLARE @dropMediaType nvarchar(300)=N'ALTER TABLE dbo.SystemGuideMedia DROP CONSTRAINT '+QUOTENAME(@legacyMediaType);
  EXEC(@dropMediaType);
 END;
 ALTER TABLE dbo.SystemGuideMedia ADD CONSTRAINT CK_SystemGuideMedia_Type
 CHECK(MediaType IN ('image/jpeg','image/png','image/gif','image/webp','video/mp4','video/webm'));
END;
GO
ALTER PROCEDURE dbo.SystemGuide_GetMedia @ID int,
 @RangeStart bigint=NULL,@RangeEnd bigint=NULL,@RangeSuffix bigint=NULL
AS
 IF @RangeStart IS NULL AND @RangeEnd IS NULL AND @RangeSuffix IS NULL
  SELECT FileName,MediaType,Payload,StorageKey,StoragePath FROM dbo.SystemGuideMedia WHERE ID=@ID;
 ELSE
 SELECT m.FileName,m.MediaType,m.StorageKey,m.StoragePath,z.TotalBytes,b.FirstByte,b.LastByte,
        CASE WHEN b.FirstByte<=b.LastByte THEN SUBSTRING(m.Payload,b.FirstByte+1,b.LastByte-b.FirstByte+1) END Payload
 FROM dbo.SystemGuideMedia m
 CROSS APPLY (SELECT DATALENGTH(m.Payload) TotalBytes) z
 CROSS APPLY dbo.SystemGuide_MediaBounds(z.TotalBytes,
   CASE WHEN m.MediaType LIKE 'video/%' THEN @RangeStart END,
   CASE WHEN m.MediaType LIKE 'video/%' THEN @RangeEnd END,
   CASE WHEN m.MediaType LIKE 'video/%' THEN @RangeSuffix END) b
 WHERE m.ID=@ID;

GO
ALTER PROCEDURE dbo.SystemGuide_AddSectionMediaFile
 @GuideID int,@SectionID int,@FileName nvarchar(255),@MediaType varchar(30),@StorageKey char(32),@StoragePath nvarchar(260)=NULL,@IsInline bit=0
AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @Last int=ISNULL((SELECT MAX(SortOrder) FROM dbo.SystemGuideMedia WHERE GuideID=@GuideID AND SectionID=@SectionID AND IsInline=0),0);
 INSERT dbo.SystemGuideMedia(GuideID,SectionID,FileName,MediaType,StorageKey,StoragePath,IsInline,SortOrder)
 VALUES(@GuideID,@SectionID,@FileName,@MediaType,@StorageKey,@StoragePath,@IsInline,CASE WHEN @Last<2147483647 THEN @Last+1 ELSE @Last END);
 IF @IsInline=1 SELECT CONVERT(int,SCOPE_IDENTITY());
END;
GO
ALTER PROCEDURE dbo.SystemGuide_Read
 @Actor int=NULL,@AccountID int=NULL,@Stamp uniqueidentifier=NULL,
 @CategoryID int=NULL,@GuideID int=NULL,@MediaID int=NULL,@RequireLevels bit=0,@SearchLibrary bit=0,@SectionID int=NULL,@SectionList bit=0,
 @RangeStart bigint=NULL,@RangeEnd bigint=NULL,@RangeSuffix bigint=NULL,@SearchTerm nvarchar(150)=NULL
AS
BEGIN
 SET NOCOUNT ON;
 SET XACT_ABORT ON;
 BEGIN TRY
  BEGIN TRANSACTION;
  DECLARE @Brands table(ID int PRIMARY KEY);
  IF @AccountID IS NOT NULL AND @Actor IS NULL
  BEGIN
   -- Read authorization uses shared locks so simultaneous customer reads can proceed.
   IF NOT EXISTS(
    SELECT 1 FROM dbo.Customer_Logins l WITH(HOLDLOCK)
    JOIN dbo.CRM_Accounts a WITH(HOLDLOCK) ON a.ID=l.AccountID
    WHERE l.AccountID=@AccountID AND l.SecurityStamp=@Stamp
      AND l.IsActive=1 AND a.Is_Active=1 AND a.Is_Deleted=0)
    THROW 51911,N'انتهت صلاحية الدخول؛ سجل الدخول مجددًا.',1;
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

  DECLARE @MediaSectionID int;
  IF @MediaID IS NOT NULL
   SELECT @MediaSectionID=SectionID FROM dbo.SystemGuideMedia WITH(HOLDLOCK) WHERE ID=@MediaID;

  DECLARE @OwnedLevels table(ID int PRIMARY KEY);
  INSERT @OwnedLevels
   SELECT LevelID FROM dbo.SystemGuideLevelLinks WITH(HOLDLOCK)
   WHERE TargetKind=CASE WHEN @Actor IS NOT NULL THEN 'employee' ELSE 'customer' END
     AND TargetID=COALESCE(@Actor,@AccountID);

  IF @RequireLevels=1 AND @GuideID IS NOT NULL AND @SectionID IS NOT NULL AND @MediaID IS NULL AND @SearchLibrary=0
  BEGIN
   DECLARE @DirectCategory int,@DirectBrand int;
   SELECT @DirectCategory=CategoryID,@DirectBrand=BrandID FROM dbo.SystemGuides WITH(HOLDLOCK) WHERE ID=@GuideID;

   DECLARE @Ancestors table(ID int PRIMARY KEY,ParentID int,BrandID int);
   ;WITH Ancestors AS (
    SELECT ID,ParentID,BrandID FROM dbo.SystemGuideCategories WITH(HOLDLOCK) WHERE ID=@DirectCategory
    UNION ALL
    SELECT c.ID,c.ParentID,c.BrandID FROM dbo.SystemGuideCategories c WITH(HOLDLOCK) JOIN Ancestors a ON c.ID=a.ParentID
   )
   INSERT @Ancestors SELECT ID,ParentID,BrandID FROM Ancestors OPTION (MAXRECURSION 0);

   IF (@DirectBrand IS NULL OR EXISTS(SELECT 1 FROM @Brands WHERE ID=@DirectBrand))
    AND EXISTS(SELECT 1 FROM @Ancestors a WHERE a.ParentID IS NULL
      AND (a.BrandID IS NULL OR EXISTS(SELECT 1 FROM @Brands b WHERE b.ID=a.BrandID)))
    AND NOT EXISTS(SELECT 1 FROM @Ancestors a WHERE NOT EXISTS(
     SELECT 1 FROM dbo.SystemGuideLevelLinks l WITH(HOLDLOCK) JOIN @OwnedLevels o ON o.ID=l.LevelID
     WHERE l.TargetKind='category' AND l.TargetID=a.ID))
    AND EXISTS(SELECT 1 FROM dbo.SystemGuideLevelLinks l WITH(HOLDLOCK) JOIN @OwnedLevels o ON o.ID=l.LevelID
     WHERE l.TargetKind='guide' AND l.TargetID=@GuideID)
    AND EXISTS(SELECT 1 FROM dbo.SystemGuideLevelLinks l WITH(HOLDLOCK) JOIN @OwnedLevels o ON o.ID=l.LevelID
     WHERE l.TargetKind='section' AND l.TargetID=@SectionID)
    AND EXISTS(SELECT 1 FROM dbo.SystemGuideSections WITH(HOLDLOCK) WHERE GuideID=@GuideID AND ID=@SectionID)
   BEGIN
    SELECT 'guide' Kind,g.ID,g.CategoryID ParentID,g.NameAr,g.NameEn,0 SortOrder,
           CONVERT(nvarchar(max),NULL) DetailsAr,CONVERT(nvarchar(max),NULL) DetailsEn,CONVERT(varchar(30),NULL) MediaType
    FROM dbo.SystemGuides g WHERE g.ID=@GuideID
    UNION ALL
    SELECT 'section',s.ID,s.GuideID,s.TitleAr,s.TitleEn,s.SortOrder,s.DetailsAr,s.DetailsEn,NULL
    FROM dbo.SystemGuideSections s WHERE s.GuideID=@GuideID AND s.ID=@SectionID
    UNION ALL
    SELECT 'media',m.ID,m.SectionID,m.FileName,NULL,m.SortOrder,NULL,NULL,m.MediaType
    FROM dbo.SystemGuideMedia m WHERE m.GuideID=@GuideID AND m.SectionID=@SectionID AND m.IsInline=0
    ORDER BY SortOrder,ID;
   END;
   COMMIT;
   RETURN;
  END;

  DECLARE @Allowed table(Kind varchar(8),ID int,PRIMARY KEY(Kind,ID));
  INSERT @Allowed
   SELECT assigned.TargetKind,assigned.TargetID
   FROM @OwnedLevels owned JOIN dbo.SystemGuideLevelLinks assigned WITH(HOLDLOCK) ON assigned.LevelID=owned.ID
   WHERE assigned.TargetKind IN ('category','guide','section')
     AND (assigned.TargetKind<>'section'
       OR (@MediaID IS NOT NULL AND assigned.TargetID=@MediaSectionID)
       OR (@SectionID IS NOT NULL AND assigned.TargetID=@SectionID)
       OR (@GuideID IS NOT NULL AND @SectionID IS NULL AND EXISTS(
          SELECT 1 FROM dbo.SystemGuideSections s WHERE s.ID=assigned.TargetID AND s.GuideID=@GuideID))
       OR @SearchLibrary=1)
   GROUP BY assigned.TargetKind,assigned.TargetID;

  DECLARE @Blocked table(Kind varchar(8),ID int,PRIMARY KEY(Kind,ID));
  IF @RequireLevels=0
   INSERT @Blocked
    SELECT assigned.TargetKind,assigned.TargetID
    FROM dbo.SystemGuideLevelLinks assigned WITH(HOLDLOCK)
    WHERE assigned.TargetKind IN ('category','guide','section')
      AND NOT EXISTS(SELECT 1 FROM @Allowed a WHERE a.Kind=assigned.TargetKind AND a.ID=assigned.TargetID)
    GROUP BY assigned.TargetKind,assigned.TargetID;

  DECLARE @CategoryScope table(ID int PRIMARY KEY);
  DECLARE @Available table(ID int PRIMARY KEY,ParentID int,BrandID int,INDEX IX_Parent NONCLUSTERED (ParentID));
  INSERT @Available
   SELECT c.ID,c.ParentID,c.BrandID FROM dbo.SystemGuideCategories c WITH(HOLDLOCK)
   WHERE ((@RequireLevels=1 AND EXISTS(SELECT 1 FROM @Allowed a WHERE a.Kind='category' AND a.ID=c.ID)) OR (@RequireLevels=0 AND NOT EXISTS(SELECT 1 FROM @Blocked blocked WHERE blocked.Kind='category' AND blocked.ID=c.ID)));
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
     AND ((@RequireLevels=1 AND EXISTS(SELECT 1 FROM @Allowed a WHERE a.Kind='guide' AND a.ID=g.ID)) OR (@RequireLevels=0 AND NOT EXISTS(SELECT 1 FROM @Blocked blocked WHERE blocked.Kind='guide' AND blocked.ID=g.ID)))
     AND (@GuideID IS NULL OR g.ID=@GuideID)
     AND (@MediaID IS NULL OR EXISTS(SELECT 1 FROM dbo.SystemGuideMedia m WHERE m.ID=@MediaID AND m.GuideID=g.ID AND m.SectionID IS NOT NULL));

  IF @SearchLibrary=1 AND @RequireLevels=1
  BEGIN
   SELECT 'category' Kind,c.ID,c.ParentID,c.NameAr,c.NameEn,
          CONVERT(nvarchar(max),NULL) DetailsAr,CONVERT(nvarchar(max),NULL) DetailsEn
   FROM dbo.SystemGuideCategories c JOIN @CategoryScope scope ON scope.ID=c.ID
   UNION ALL
   SELECT 'guide',g.ID,g.CategoryID,g.NameAr,g.NameEn,CONCAT(g.SummaryAr,N' ',g.DetailsAr),CONCAT(g.SummaryEn,N' ',g.DetailsEn)
   FROM dbo.SystemGuides g JOIN @Readable r ON r.ID=g.ID
   UNION ALL
   SELECT 'section',s.ID,s.GuideID,s.TitleAr,s.TitleEn,s.DetailsAr,s.DetailsEn
   FROM dbo.SystemGuideSections s JOIN @Readable r ON r.ID=s.GuideID
   WHERE ((@RequireLevels=1 AND EXISTS(SELECT 1 FROM @Allowed a WHERE a.Kind='section' AND a.ID=s.ID)) OR (@RequireLevels=0 AND NOT EXISTS(SELECT 1 FROM @Blocked b WHERE b.Kind='section' AND b.ID=s.ID)))
    -- The application verifies all terms against decoded text. Entity-bearing bodies
    -- remain candidates because a literal SQL comparison cannot decode HTML entities.
    AND (@SearchTerm IS NULL
         OR CHARINDEX(@SearchTerm COLLATE Latin1_General_100_CI_AI,s.SearchText COLLATE Latin1_General_100_CI_AI)>0
         OR CHARINDEX(N'&',s.SearchText COLLATE Latin1_General_100_BIN2)>0)
   OPTION (MAX_GRANT_PERCENT = 2, MAXDOP 1, USE HINT('DISABLE_TSQL_SCALAR_UDF_INLINING'));
  END
  ELSE IF @MediaID IS NOT NULL AND @RangeStart IS NULL AND @RangeEnd IS NULL AND @RangeSuffix IS NULL
  BEGIN
   SELECT m.FileName,m.MediaType,m.Payload,m.StorageKey,m.StoragePath FROM dbo.SystemGuideMedia m JOIN @Readable r ON r.ID=m.GuideID
   WHERE m.ID=@MediaID AND m.SectionID IS NOT NULL
    AND ((@RequireLevels=1 AND EXISTS(SELECT 1 FROM @Allowed a WHERE a.Kind='section' AND a.ID=m.SectionID)) OR (@RequireLevels=0 AND NOT EXISTS(SELECT 1 FROM @Blocked blocked WHERE blocked.Kind='section' AND blocked.ID=m.SectionID)));
  END
  ELSE IF @MediaID IS NOT NULL
  BEGIN
   SELECT m.FileName,m.MediaType,m.StorageKey,m.StoragePath,z.TotalBytes,b.FirstByte,b.LastByte,
          CASE WHEN b.FirstByte<=b.LastByte THEN SUBSTRING(m.Payload,b.FirstByte+1,b.LastByte-b.FirstByte+1) END Payload
   FROM dbo.SystemGuideMedia m JOIN @Readable r ON r.ID=m.GuideID
   CROSS APPLY (SELECT DATALENGTH(m.Payload) TotalBytes) z
   CROSS APPLY dbo.SystemGuide_MediaBounds(z.TotalBytes,
     CASE WHEN m.MediaType LIKE 'video/%' THEN @RangeStart END,
     CASE WHEN m.MediaType LIKE 'video/%' THEN @RangeEnd END,
     CASE WHEN m.MediaType LIKE 'video/%' THEN @RangeSuffix END) b
   WHERE m.ID=@MediaID AND m.SectionID IS NOT NULL
    AND ((@RequireLevels=1 AND EXISTS(SELECT 1 FROM @Allowed a WHERE a.Kind='section' AND a.ID=m.SectionID)) OR (@RequireLevels=0 AND NOT EXISTS(SELECT 1 FROM @Blocked blocked WHERE blocked.Kind='section' AND blocked.ID=m.SectionID)));
  END
  ELSE IF @GuideID IS NOT NULL
  BEGIN
   SELECT v.* FROM (
    SELECT 'guide' Kind,g.ID,g.CategoryID ParentID,g.NameAr,g.NameEn,0 SortOrder,
           CONVERT(nvarchar(max),NULL) DetailsAr,CONVERT(nvarchar(max),NULL) DetailsEn,CONVERT(varchar(30),NULL) MediaType
    FROM dbo.SystemGuides g JOIN @Readable r ON r.ID=g.ID
    UNION ALL
    SELECT 'section',s.ID,s.GuideID,s.TitleAr,s.TitleEn,s.SortOrder,CASE WHEN @SectionList=0 THEN s.DetailsAr END,CASE WHEN @SectionList=0 THEN s.DetailsEn END,NULL
    FROM dbo.SystemGuideSections s JOIN @Readable r ON r.ID=s.GuideID
    WHERE (@SectionID IS NULL OR s.ID=@SectionID)
     AND ((@RequireLevels=1 AND EXISTS(SELECT 1 FROM @Allowed a WHERE a.Kind='section' AND a.ID=s.ID)) OR (@RequireLevels=0 AND NOT EXISTS(SELECT 1 FROM @Blocked blocked WHERE blocked.Kind='section' AND blocked.ID=s.ID)))
    UNION ALL
    SELECT 'media',m.ID,m.SectionID,m.FileName,NULL,m.SortOrder,NULL,NULL,m.MediaType
    FROM dbo.SystemGuideMedia m JOIN @Readable r ON r.ID=m.GuideID WHERE @SectionList=0 AND m.SectionID IS NOT NULL AND m.IsInline=0
     AND (@SectionID IS NULL OR m.SectionID=@SectionID)
     AND ((@RequireLevels=1 AND EXISTS(SELECT 1 FROM @Allowed a WHERE a.Kind='section' AND a.ID=m.SectionID)) OR (@RequireLevels=0 AND NOT EXISTS(SELECT 1 FROM @Blocked blocked WHERE blocked.Kind='section' AND blocked.ID=m.SectionID)))
   ) v ORDER BY SortOrder,ID;
  END
  ELSE
  BEGIN
   DECLARE @Categories table(ID int PRIMARY KEY);
   IF @RequireLevels=1
    INSERT @Categories SELECT ID FROM @CategoryScope;
   ELSE
   BEGIN
    INSERT @Categories SELECT DISTINCT CategoryID FROM @Readable;
    WHILE @@ROWCOUNT>0
    BEGIN
     INSERT @Categories
     SELECT DISTINCT c.ParentID FROM dbo.SystemGuideCategories c JOIN @Categories x ON x.ID=c.ID
     WHERE c.ParentID IS NOT NULL AND NOT EXISTS(SELECT 1 FROM @Categories p WHERE p.ID=c.ParentID);
    END;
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

ALTER PROCEDURE dbo.SystemGuide_SectionMedia @GuideID int,@SectionID int=NULL AS
 SELECT ID,SectionID,FileName,MediaType,SortOrder FROM dbo.SystemGuideMedia
 WHERE GuideID=@GuideID AND SectionID IS NOT NULL AND IsInline=0 AND (@SectionID IS NULL OR SectionID=@SectionID)
 ORDER BY SortOrder,ID;
GO
ALTER PROCEDURE dbo.SystemGuide_UpdateSectionMedia
 @Actor int,@GuideID int,@SectionID int,@Changes xml
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51604,N'هذه الإدارة لمدير النظام فقط.',1;
 DECLARE @Items table(ID int PRIMARY KEY, SortOrder int NOT NULL, Remove bit NOT NULL);
 INSERT @Items SELECT x.value('@id','int'),x.value('@sort','int'),x.value('@remove','bit')
 FROM @Changes.nodes('/media/file') AS items(x);
 IF EXISTS(SELECT 1 FROM @Items i WHERE i.SortOrder<0 OR NOT EXISTS(
  SELECT 1 FROM dbo.SystemGuideMedia m WHERE m.ID=i.ID AND m.GuideID=@GuideID AND m.SectionID=@SectionID AND m.IsInline=0))
  THROW 51600,N'تغيّرت مرفقات القسم. أعد فتح التعديل وحاول مجددًا.',1;
 DELETE m FROM dbo.SystemGuideMedia m JOIN @Items i ON i.ID=m.ID
 WHERE m.GuideID=@GuideID AND m.SectionID=@SectionID AND m.IsInline=0 AND i.Remove=1;
 UPDATE m SET SortOrder=i.SortOrder FROM dbo.SystemGuideMedia m JOIN @Items i ON i.ID=m.ID
 WHERE m.GuideID=@GuideID AND m.SectionID=@SectionID AND m.IsInline=0 AND i.Remove=0 AND m.SortOrder<>i.SortOrder;
END;
GO
