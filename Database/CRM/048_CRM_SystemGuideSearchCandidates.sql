IF @@TRANCOUNT=0 THROW 51605,N'Run through the transactional deployment script.',1;
GO
CREATE OR ALTER FUNCTION dbo.SystemGuide_SearchCandidate(@Text nvarchar(max),@Term nvarchar(150))
RETURNS bit
AS
BEGIN
 -- TRANSLATE and REPLACE use binary comparison so Arabic marks are stripped
 -- individually before the accent-insensitive candidate comparison.
 IF CHARINDEX(@Term COLLATE Latin1_General_100_CI_AI,@Text COLLATE Latin1_General_100_CI_AI)>0 RETURN 1;
 IF CHARINDEX(N'&',@Text COLLATE Latin1_General_100_BIN2)>0 RETURN 1;
 DECLARE @Marks nvarchar(32)=NCHAR(1600)+NCHAR(1648)+N'ًٌٍَُِّْٕٖٜٟٓٔٗ٘ٙٚٛٝٞ';
 IF PATINDEX(N'%['+N'أإآٱى'+@Marks+N']%',@Text COLLATE Latin1_General_100_BIN2)=0 RETURN 0;
 SET @Text=TRANSLATE(@Text COLLATE Latin1_General_100_BIN2,N'أإآٱى'+@Marks,N'ااااي'+REPLICATE(NCHAR(57344),LEN(@Marks)));
 SET @Text=REPLACE(@Text COLLATE Latin1_General_100_BIN2,NCHAR(57344),N'');
 RETURN CASE WHEN CHARINDEX(@Term COLLATE Latin1_General_100_CI_AI,@Text COLLATE Latin1_General_100_CI_AI)>0 THEN 1 ELSE 0 END;
END;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_Read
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
         OR dbo.SystemGuide_SearchCandidate(CONCAT(s.TitleAr,N' ',s.TitleEn,N' ',s.DetailsAr,N' ',s.DetailsEn),@SearchTerm)=1)
   ORDER BY Kind,ID OPTION (MAX_GRANT_PERCENT = 2, MAXDOP 1, USE HINT('DISABLE_TSQL_SCALAR_UDF_INLINING'));
  END
  ELSE IF @MediaID IS NOT NULL AND @RangeStart IS NULL AND @RangeEnd IS NULL AND @RangeSuffix IS NULL
  BEGIN
   SELECT m.FileName,m.MediaType,m.Payload FROM dbo.SystemGuideMedia m JOIN @Readable r ON r.ID=m.GuideID
   WHERE m.ID=@MediaID AND m.SectionID IS NOT NULL
    AND ((@RequireLevels=1 AND EXISTS(SELECT 1 FROM @Allowed a WHERE a.Kind='section' AND a.ID=m.SectionID)) OR (@RequireLevels=0 AND NOT EXISTS(SELECT 1 FROM @Blocked blocked WHERE blocked.Kind='section' AND blocked.ID=m.SectionID)));
  END
  ELSE IF @MediaID IS NOT NULL
  BEGIN
   SELECT m.FileName,m.MediaType,z.TotalBytes,b.FirstByte,b.LastByte,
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
    FROM dbo.SystemGuideMedia m JOIN @Readable r ON r.ID=m.GuideID WHERE @SectionList=0 AND m.SectionID IS NOT NULL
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
