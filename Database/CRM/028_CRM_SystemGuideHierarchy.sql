IF @@TRANCOUNT=0 THROW 51605,N'Run through the transactional deployment script.',1;
IF COL_LENGTH('dbo.SystemGuideCategories','ParentID') IS NULL
BEGIN
 ALTER TABLE dbo.SystemGuideCategories ADD ParentID int NULL REFERENCES dbo.SystemGuideCategories(ID);
 CREATE INDEX IX_SystemGuideCategories_ParentOrder ON dbo.SystemGuideCategories(ParentID,SortOrder,ID);
END;
IF EXISTS(SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID('dbo.SystemGuides') AND name='BrandID' AND is_nullable=0)
 ALTER TABLE dbo.SystemGuides ALTER COLUMN BrandID int NULL;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_Categories @ID int=NULL,@ParentID int=NULL AS
 SELECT c.ID,c.ParentID,c.NameAr,c.NameEn,c.SortOrder,
        (SELECT COUNT(*) FROM dbo.SystemGuideCategories child WHERE child.ParentID=c.ID) ChildCount,
        (SELECT COUNT(*) FROM dbo.SystemGuides g WHERE g.CategoryID=c.ID) GuideCount
 FROM dbo.SystemGuideCategories c
 WHERE (@ID IS NOT NULL AND c.ID=@ID)
    OR (@ID IS NULL AND (c.ParentID=@ParentID OR (c.ParentID IS NULL AND @ParentID IS NULL)))
 ORDER BY c.SortOrder,c.ID;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_CreateBasic
 @Actor int,@CategoryID int,@NameAr nvarchar(200),@NameEn nvarchar(200),@SortOrder int
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51604,N'هذه الإدارة لمدير النظام فقط.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.SystemGuideCategories WHERE ID=@CategoryID)
  THROW 51600,N'التصنيف غير موجود.',1;
 IF NULLIF(TRIM(@NameAr),N'') IS NULL OR NULLIF(TRIM(@NameEn),N'') IS NULL OR @SortOrder IS NULL OR @SortOrder<0
  THROW 51600,N'أدخل الاسمين والترتيب.',1;
 INSERT dbo.SystemGuides(CategoryID,SortOrder,NameAr,NameEn,SummaryAr,SummaryEn,DetailsAr,DetailsEn,AddedBy)
 VALUES(@CategoryID,@SortOrder,@NameAr,@NameEn,N'',N'',N'',N'',@Actor);
END;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_List @CategoryID int AS
 SELECT g.ID,g.SortOrder,g.NameAr,g.NameEn,g.SummaryAr,g.SummaryEn,g.DetailsAr,g.DetailsEn,b.Title_Ar Brand
 FROM dbo.SystemGuides g LEFT JOIN dbo.Brands b ON b.ID=g.BrandID WHERE g.CategoryID=@CategoryID ORDER BY g.SortOrder,g.ID;
GO
CREATE OR ALTER PROCEDURE dbo.SystemGuide_SaveCategory
 @Actor int,@ID int,@NameAr nvarchar(200),@NameEn nvarchar(200),@SortOrder int,@ParentID int=NULL
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
  THROW 51604,N'هذه الإدارة لمدير النظام فقط.',1;
 IF NULLIF(TRIM(@NameAr),N'') IS NULL OR NULLIF(TRIM(@NameEn),N'') IS NULL OR @SortOrder IS NULL OR @SortOrder<0
  THROW 51600,N'أدخل الاسمين والترتيب.',1;
 IF @ID=0
 BEGIN
  IF @ParentID IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.SystemGuideCategories WHERE ID=@ParentID) THROW 51600,N'التصنيف الرئيسي غير موجود.',1;
  INSERT dbo.SystemGuideCategories(NameAr,NameEn,SortOrder,ParentID) OUTPUT inserted.ID VALUES(@NameAr,@NameEn,@SortOrder,@ParentID);
  RETURN;
 END;
 UPDATE dbo.SystemGuideCategories SET NameAr=@NameAr,NameEn=@NameEn,SortOrder=@SortOrder WHERE ID=@ID AND (ParentID=@ParentID OR (ParentID IS NULL AND @ParentID IS NULL));
 IF @@ROWCOUNT=0 THROW 51600,N'التصنيف غير موجود.',1;
END;
GO
