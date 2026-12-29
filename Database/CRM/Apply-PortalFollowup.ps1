param([switch]$Test)
$ErrorActionPreference='Stop'
$config=[xml](Get-Content (Join-Path $PSScriptRoot '../../Portal/Web.config'))
$builder=[Data.SqlClient.SqlConnectionStringBuilder]::new(($config.configuration.connectionStrings.add|Where-Object name -eq 'Prosto_ERP_ConnectionConnection').connectionString)
if($builder.DataSource -notin @('localhost','.','(local)')){throw 'Local SQL Server only.'}
$cn=[Data.SqlClient.SqlConnection]::new($builder.ConnectionString);$transaction=$null
function Run([string]$sql){$cmd=$cn.CreateCommand();try{$cmd.CommandTimeout=120;$cmd.Transaction=$transaction;$cmd.CommandText=$sql;[void]$cmd.ExecuteNonQuery()}finally{$cmd.Dispose()}}
try{
 $cn.Open()
 if(-not $Test){
  . (Join-Path $PSScriptRoot 'FileLogoMigration.ps1')
  Backup-CrmLogoDatabase $cn
 }
 $transaction=$cn.BeginTransaction()
 Run "DECLARE @Lock int;EXEC @Lock=sys.sp_getapplock @Resource=N'CRM_Write',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=15000;IF @Lock<0 THROW 51201,'CRM is busy.',1;"
 foreach($file in @('023_CRM_Maintenance_Accounts.sql','024_CRM_Activity_Paging.sql','025_CRM_SystemGuides.sql','026_CRM_SystemGuideCategories.sql','027_CRM_SystemGuideCategoryEditing.sql','028_CRM_SystemGuideHierarchy.sql','029_CRM_SystemGuideCategoryDeletion.sql','030_CRM_SystemGuideSections.sql','031_CRM_SystemGuideSectionActions.sql','032_CRM_SystemGuideSectionOrdering.sql','033_CRM_SystemGuideReaders.sql','034_CRM_SystemGuideReaderCounts.sql','035_CRM_SystemGuideReaderStatistics.sql','039_CRM_RetireSystemGuidePermissions.sql','040_CRM_SystemGuideCategoryBrand.sql','041_CRM_SystemGuideLevels.sql','042_CRM_SystemGuideBatchLevels.sql','043_CRM_SystemGuideStandaloneReader.sql','044_CRM_SystemGuideSearch.sql','045_CRM_SystemGuideSectionReads.sql','046_CRM_SystemGuideConcurrentReads.sql','047_CRM_SystemGuideMediaRanges.sql','048_CRM_SystemGuideSearchCandidates.sql','049_CRM_SystemGuideIndexedReads.sql','050_CRM_SystemGuideMediaFiles.sql','051_CRM_SystemGuideCreateWithLevels.sql','052_CRM_SystemGuideNotes.sql','053_CRM_SystemGuideFileManager.sql','../Circulars/005_ReadState.sql','../Circulars/008_FileManagerStorage.sql')){
  foreach($batch in [regex]::Split([IO.File]::ReadAllText((Join-Path $PSScriptRoot $file)),'(?im)^\s*GO\s*$')){if($batch.Trim()){Run $batch}}
  "$file verified"
 }
 Run @'
IF OBJECT_ID('dbo.Maintenance_Companies','U') IS NOT NULL THROW 51201,'Legacy maintenance catalog remains.',1;
IF EXISTS(SELECT 1 FROM dbo.JobTitle_Items i LEFT JOIN dbo.CRM_Accounts a ON a.ID=i.MaintenanceCompanyID WHERE i.MaintenanceCompanyID IS NOT NULL AND a.ID IS NULL) THROW 51201,'Maintenance account link missing.',1;
DECLARE @Actor int=(SELECT TOP(1) ID FROM dbo.UsersMembers WHERE Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0 ORDER BY ID);
EXEC dbo.CRM_Maintenance_Options @Actor,1;
EXEC dbo.CRM_Select_Logs @Actor_ID=@Actor,@Page=1,@PageSize=100;
EXEC dbo.CRM_Log_FilterOptions @Actor_ID=@Actor;
EXEC dbo.Circular_List @Actor=@Actor,@Admin=1,@ReadState=1;
EXEC dbo.Circular_List @Actor=@Actor,@Admin=1,@ReadState=0;
EXEC dbo.Select_JobTitle_Items_All;
'@
 if($Test){
  Run @"
DECLARE @Actor int=(SELECT TOP(1) ID FROM dbo.UsersMembers WHERE Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0 ORDER BY ID),
 @Brand int=(SELECT TOP(1) ID FROM dbo.Brands WHERE IsActive=1 AND ISNULL(IsDeleted,0)=0 ORDER BY ID);
IF @Actor IS NULL OR @Brand IS NULL THROW 51605,'An active administrator and brand are required for the guide check.',1;
DECLARE @PreviousBrand int=(SELECT Brand_ID FROM dbo.UsersMembers WHERE ID=@Actor);
UPDATE dbo.UsersMembers SET Brand_ID=@Brand WHERE ID=@Actor;
DECLARE @Categories table(ID int);
INSERT @Categories EXEC dbo.SystemGuide_SaveCategory @Actor,0,N'تصنيف تجريبي',N'Test category',7,@BrandID=@Brand;
DECLARE @Category int=(SELECT ID FROM @Categories);
EXEC dbo.SystemGuide_SaveCategory @Actor,@Category,N'تصنيف محدّث',N'Updated category',8,@BrandID=@Brand;
IF NOT EXISTS(SELECT 1 FROM dbo.SystemGuideCategories WHERE ID=@Category AND NameAr=N'تصنيف محدّث' AND NameEn=N'Updated category' AND SortOrder=8 AND BrandID=@Brand)
 THROW 51605,N'Category update did not persist.',1;
DECLARE @Children table(ID int);
INSERT @Children EXEC dbo.SystemGuide_SaveCategory @Actor,0,N'فرعي',N'Child',0,@Category;
DECLARE @Child int=(SELECT ID FROM @Children);
EXEC dbo.SystemGuide_CreateBasic @Actor,@Child,N'دليل فرعي',N'Basic child guide',3;
IF NOT EXISTS(SELECT 1 FROM dbo.SystemGuideCategories WHERE ID=@Child AND ParentID=@Category AND BrandID IS NULL)
 OR NOT EXISTS(SELECT 1 FROM dbo.SystemGuides WHERE CategoryID=@Child AND BrandID IS NULL AND SortOrder=3)
 THROW 51605,N'Subcategory or basic guide save failed.',1;
DELETE FROM @Children;
INSERT @Children EXEC dbo.SystemGuide_SaveCategory @Actor,0,N'تصنيف فارغ',N'Empty child',1,@Category;
DECLARE @EmptyChild int=(SELECT ID FROM @Children);
EXEC dbo.SystemGuide_DeleteCategory @Actor,@EmptyChild,@Category;
IF EXISTS(SELECT 1 FROM dbo.SystemGuideCategories WHERE ID=@EmptyChild)
 THROW 51605,N'Empty category deletion failed.',1;
DECLARE @ReaderRows table(Kind varchar(8),ID int,ParentID int,NameAr nvarchar(200),NameEn nvarchar(200),SortOrder int,ChildCount int,GuideCount int,RootCount int);
INSERT @ReaderRows EXEC dbo.SystemGuide_Read @Actor=@Actor,@CategoryID=@Child;
IF NOT EXISTS(SELECT 1 FROM @ReaderRows WHERE Kind='stats' AND RootCount>=1 AND ChildCount>=1 AND GuideCount>=1)
 THROW 51605,N'Reader library statistics missing.',1;
IF NOT EXISTS(SELECT 1 FROM @ReaderRows WHERE Kind='guide' AND NameEn=N'Basic child guide')
 OR NOT EXISTS(SELECT 1 FROM @ReaderRows WHERE Kind='current' AND ID=@Child)
 THROW 51605,N'Employee reader did not show the brand guide and its category.',1;
DELETE FROM @ReaderRows;
INSERT @ReaderRows EXEC dbo.SystemGuide_Read @Actor=@Actor,@CategoryID=@Category;
IF NOT EXISTS(SELECT 1 FROM @ReaderRows WHERE Kind='category' AND ID=@Child AND ChildCount=0 AND GuideCount=1)
 THROW 51605,N'Reader category counts did not match the visible guides.',1;
DECLARE @Created table(ID int);
INSERT @Created EXEC dbo.SystemGuide_Create @Actor,@Category,@Brand,7,N'دليل تجريبي',N'Test guide',N'ملخص',N'Summary',N'تفاصيل',N'Details';
DECLARE @Guide int=(SELECT ID FROM @Created);
EXEC dbo.SystemGuide_AddMedia @Guide,N'image.png','image/png',0x89504E470D0A1A0A;
EXEC dbo.SystemGuide_AddMedia @Guide,N'video.mp4','video/mp4',0x00000018667479706D703432;
IF NOT EXISTS(SELECT 1 FROM dbo.SystemGuides WHERE ID=@Guide AND CategoryID=@Category AND BrandID=@Brand AND SortOrder=7 AND NameEn=N'Test guide' AND DetailsAr=N'تفاصيل')
 OR (SELECT COUNT(*) FROM dbo.SystemGuideMedia WHERE GuideID=@Guide)<>2
 THROW 51605,'Guide and media did not persist together.',1;
IF OBJECT_ID('dbo.CRM_WorkGuide_Items','U') IS NOT NULL THROW 51605,'Retired guide tables remain.',1;
EXEC dbo.SystemGuide_UpdateBasic @Actor,@Category,@Guide,N'دليل محدّث',N'Updated guide',8;
DECLARE @Sections table(ID int);
INSERT @Sections EXEC dbo.SystemGuide_CreateSection @Actor,@Guide,N'قسم',N'Section',N'تفاصيل',N'Details';
DECLARE @Section int=(SELECT ID FROM @Sections);
EXEC dbo.SystemGuide_AddSectionMedia @Guide,@Section,N'photo.png','image/png',0x89504E470D0A1A0A;
EXEC dbo.SystemGuide_AddSectionMedia @Guide,@Section,N'video.mp4','video/mp4',0x00000018667479706D703432;
IF (SELECT COUNT(*) FROM dbo.SystemGuideMedia WHERE GuideID=@Guide AND SectionID=@Section)<>2
 OR NOT EXISTS(SELECT 1 FROM dbo.SystemGuides WHERE ID=@Guide AND NameEn=N'Updated guide' AND SortOrder=8)
 THROW 51605,N'Guide update or section attachments failed.',1;
EXEC dbo.SystemGuide_UpdateSection @Actor,@Guide,@Section,N'قسم محدّث',N'Updated section',N'تفاصيل',N'Details';
IF NOT EXISTS(SELECT 1 FROM dbo.SystemGuideSections WHERE ID=@Section AND TitleEn=N'Updated section')
 OR (SELECT COUNT(*) FROM dbo.SystemGuideMedia WHERE GuideID=@Guide AND SectionID=@Section)<>2
 THROW 51605,N'Section update or media preservation failed.',1;
EXEC dbo.SystemGuide_UpdateSection @Actor,@Guide,@Section,N'قسم مرتب',N'Ordered section',N'تفاصيل',N'Details',12;
DECLARE @Photo int=(SELECT ID FROM dbo.SystemGuideMedia WHERE GuideID=@Guide AND SectionID=@Section AND MediaType='image/png'),
        @Clip int=(SELECT ID FROM dbo.SystemGuideMedia WHERE GuideID=@Guide AND SectionID=@Section AND MediaType='video/mp4');
DECLARE @Changes xml=CONCAT(N'<media><file id="',@Photo,N'" sort="0" remove="1"/><file id="',@Clip,N'" sort="4" remove="0"/></media>');
EXEC dbo.SystemGuide_UpdateSectionMedia @Actor,@Guide,@Section,@Changes;
IF EXISTS(SELECT 1 FROM dbo.SystemGuideMedia WHERE ID=@Photo)
 OR NOT EXISTS(SELECT 1 FROM dbo.SystemGuideMedia WHERE ID=@Clip AND SortOrder=4)
 OR NOT EXISTS(SELECT 1 FROM dbo.SystemGuideSections WHERE ID=@Section AND SortOrder=12)
 THROW 51605,N'Section ordering or individual media update failed.',1;
EXEC dbo.SystemGuide_DeleteSection @Actor,@Guide,@Section;
IF EXISTS(SELECT 1 FROM dbo.SystemGuideSections WHERE ID=@Section)
 OR EXISTS(SELECT 1 FROM dbo.SystemGuideMedia WHERE SectionID=@Section)
 OR NOT EXISTS(SELECT 1 FROM dbo.SystemGuides WHERE ID=@Guide)
 THROW 51605,N'Section delete scope failed.',1;
DECLARE @BasicGuide int=(SELECT ID FROM dbo.SystemGuides WHERE CategoryID=@Child AND NameEn=N'Basic child guide');
DECLARE @AccessSections table(ID int);
INSERT @AccessSections EXEC dbo.SystemGuide_CreateSection @Actor,@BasicGuide,N'ظاهر',N'Visible section',N'<p>ظاهر</p>',N'<p>Visible</p>',1;
DECLARE @VisibleSection int=(SELECT ID FROM @AccessSections);
DELETE FROM @AccessSections;
INSERT @AccessSections EXEC dbo.SystemGuide_CreateSection @Actor,@BasicGuide,N'مخفي',N'Hidden section',N'<p>مخفي</p>',N'<p>Hidden</p>',2;
DECLARE @HiddenSection int=(SELECT ID FROM @AccessSections);
EXEC dbo.SystemGuide_AddSectionMedia @BasicGuide,@VisibleSection,N'visible.png','image/png',0x89504E470D0A1A0A;
EXEC dbo.SystemGuide_AddSectionMedia @BasicGuide,@HiddenSection,N'hidden.png','image/png',0x89504E470D0A1A0A;
DECLARE @HiddenMedia int=(SELECT ID FROM dbo.SystemGuideMedia WHERE SectionID=@HiddenSection);
DECLARE @DetailRows table(Kind varchar(10),ID int,ParentID int,NameAr nvarchar(255),NameEn nvarchar(255),SortOrder int,DetailsAr nvarchar(max),DetailsEn nvarchar(max),MediaType varchar(30));
INSERT @DetailRows EXEC dbo.SystemGuide_Read @Actor=@Actor,@GuideID=@BasicGuide;
IF NOT EXISTS(SELECT 1 FROM @DetailRows WHERE Kind='section' AND ID=@VisibleSection)
 OR NOT EXISTS(SELECT 1 FROM @DetailRows WHERE Kind='section' AND ID=@HiddenSection)
 THROW 51605,N'Employee reader did not show both sections in its brand.',1;
DECLARE @MediaRows table(FileName nvarchar(255),MediaType varchar(30),Payload varbinary(max),StorageKey char(32));
INSERT @MediaRows EXEC dbo.SystemGuide_Read @Actor=@Actor,@MediaID=@HiddenMedia;
IF NOT EXISTS(SELECT 1 FROM @MediaRows WHERE FileName=N'hidden.png')
 THROW 51605,N'Employee reader could not open media within its brand.',1;
DECLARE @ReadAccount int,@ReadStamp uniqueidentifier;
SELECT TOP(1) @ReadAccount=l.AccountID,@ReadStamp=l.SecurityStamp FROM dbo.Customer_Logins l JOIN dbo.CRM_Accounts a ON a.ID=l.AccountID
 WHERE l.IsActive=1 AND a.Is_Active=1 AND a.Is_Deleted=0 ORDER BY l.AccountID;
IF @ReadAccount IS NOT NULL
BEGIN
 DELETE FROM @MediaRows;
 INSERT @MediaRows EXEC dbo.SystemGuide_Read @AccountID=@ReadAccount,@Stamp=@ReadStamp,@MediaID=@HiddenMedia;
 IF EXISTS(SELECT 1 FROM dbo.CRM_Account_Brands WHERE Account_ID=@ReadAccount AND Brand_ID=@Brand)
 BEGIN
  IF NOT EXISTS(SELECT 1 FROM @MediaRows WHERE FileName=N'hidden.png')
   THROW 51605,N'Customer reader could not open media within its brand.',1;
 END
 ELSE IF EXISTS(SELECT 1 FROM @MediaRows)
  THROW 51605,N'Customer reader opened media outside its brand.',1;
END;
DECLARE @LevelPrefix nvarchar(80)=N'Guide level check '+CONVERT(nvarchar(36),NEWID());
DECLARE @LevelName nvarchar(200)=@LevelPrefix+N' A';
EXEC dbo.SystemGuide_SaveLevel @Actor,0,@LevelName,@LevelName,1;
DECLARE @LevelA int=(SELECT ID FROM dbo.SystemGuideLevels WHERE NameEn=@LevelName);
SET @LevelName=@LevelPrefix+N' B';
EXEC dbo.SystemGuide_SaveLevel @Actor,0,@LevelName,@LevelName,2;
DECLARE @LevelB int=(SELECT ID FROM dbo.SystemGuideLevels WHERE NameEn=@LevelName);
SET @LevelName=@LevelPrefix+N' C';
EXEC dbo.SystemGuide_SaveLevel @Actor,0,@LevelName,@LevelName,3;
DECLARE @LevelC int=(SELECT ID FROM dbo.SystemGuideLevels WHERE NameEn=@LevelName);
SET @LevelName=@LevelPrefix+N' temporary';
EXEC dbo.SystemGuide_SaveLevel @Actor,0,@LevelName,@LevelName,4;
DECLARE @SpareLevel int=(SELECT ID FROM dbo.SystemGuideLevels WHERE NameEn=@LevelName);
EXEC dbo.SystemGuide_SaveLevel @Actor,@SpareLevel,@LevelName,@LevelName,5;
IF NOT EXISTS(SELECT 1 FROM dbo.SystemGuideLevels WHERE ID=@SpareLevel AND SortOrder=5)
 THROW 51605,N'Level update did not persist.',1;
EXEC dbo.SystemGuide_SaveLevel @Actor,@SpareLevel,@Delete=1;
IF EXISTS(SELECT 1 FROM dbo.SystemGuideLevels WHERE ID=@SpareLevel) THROW 51605,N'Level deletion failed.',1;
DECLARE @OnlyA xml=CONCAT(N'<levels><level id="',@LevelA,N'"/></levels>'),
 @OnlyB xml=CONCAT(N'<levels><level id="',@LevelB,N'"/></levels>'),
 @OnlyC xml=CONCAT(N'<levels><level id="',@LevelC,N'"/></levels>'),
 @AorB xml=CONCAT(N'<levels><level id="',@LevelA,N'"/><level id="',@LevelB,N'"/></levels>'),
 @AllLevels xml=CONCAT(N'<levels><level id="',@LevelA,N'"/><level id="',@LevelB,N'"/><level id="',@LevelC,N'"/></levels>');
EXEC dbo.SystemGuide_SetLevels @Actor,'category',@Category,@OnlyA;
EXEC dbo.SystemGuide_SetLevels @Actor,'category',@Child,@OnlyB;
EXEC dbo.SystemGuide_SetLevels @Actor,'employee',@Actor,@AorB;
DELETE FROM @ReaderRows;
INSERT @ReaderRows EXEC dbo.SystemGuide_Read @Actor=@Actor,@CategoryID=@Category,@RequireLevels=1;
IF NOT EXISTS(SELECT 1 FROM @ReaderRows WHERE Kind='category' AND ID=@Child AND GuideCount=0)
 THROW 51605,N'A matching standalone category was hidden because its guides had no levels.',1;
EXEC dbo.SystemGuide_SetLevels @Actor,'guide',@BasicGuide,@AorB;
EXEC dbo.SystemGuide_SetLevels @Actor,'section',@HiddenSection,@OnlyC;
EXEC dbo.SystemGuide_SetLevels @Actor,'employee',@Actor,@OnlyB;
DELETE FROM @ReaderRows;
INSERT @ReaderRows EXEC dbo.SystemGuide_Read @Actor=@Actor,@CategoryID=@Child;
IF EXISTS(SELECT 1 FROM @ReaderRows WHERE Kind IN('category','current','guide'))
 THROW 51605,N'A reader without the root level opened a child category.',1;
EXEC dbo.SystemGuide_SetLevels @Actor,'employee',@Actor,@OnlyA;
DELETE FROM @DetailRows;
INSERT @DetailRows EXEC dbo.SystemGuide_Read @Actor=@Actor,@GuideID=@BasicGuide;
IF EXISTS(SELECT 1 FROM @DetailRows) THROW 51605,N'A reader without the child level opened the guide.',1;
EXEC dbo.SystemGuide_SetLevels @Actor,'employee',@Actor,@AorB;
DELETE FROM @DetailRows;
INSERT @DetailRows EXEC dbo.SystemGuide_Read @Actor=@Actor,@GuideID=@BasicGuide;
DELETE FROM @MediaRows;
INSERT @MediaRows EXEC dbo.SystemGuide_Read @Actor=@Actor,@MediaID=@HiddenMedia;
IF NOT EXISTS(SELECT 1 FROM @DetailRows WHERE Kind='section' AND ID=@VisibleSection)
 OR EXISTS(SELECT 1 FROM @DetailRows WHERE Kind='section' AND ID=@HiddenSection)
 OR EXISTS(SELECT 1 FROM @DetailRows WHERE Kind='media' AND ID=@HiddenMedia)
 OR EXISTS(SELECT 1 FROM @MediaRows)
 THROW 51605,N'Section levels did not consistently filter details and direct media.',1;
EXEC dbo.SystemGuide_SetLevels @Actor,'guide',@BasicGuide,@OnlyC;
DELETE FROM @DetailRows;
INSERT @DetailRows EXEC dbo.SystemGuide_Read @Actor=@Actor,@GuideID=@BasicGuide;
IF EXISTS(SELECT 1 FROM @DetailRows) THROW 51605,N'A reader without the guide level opened the guide.',1;
EXEC dbo.SystemGuide_SetLevels @Actor,'guide',@BasicGuide,@AorB;
EXEC dbo.SystemGuide_SetLevels @Actor,'employee',@Actor,@AllLevels;
DELETE FROM @MediaRows;
INSERT @MediaRows EXEC dbo.SystemGuide_Read @Actor=@Actor,@MediaID=@HiddenMedia;
IF NOT EXISTS(SELECT 1 FROM @MediaRows WHERE FileName=N'hidden.png')
 THROW 51605,N'A matching employee could not open section media.',1;
IF @ReadAccount IS NOT NULL
BEGIN
 EXEC dbo.SystemGuide_SetLevels @Actor,'customer',@ReadAccount,@AorB;
 DELETE FROM @MediaRows;
 INSERT @MediaRows EXEC dbo.SystemGuide_Read @AccountID=@ReadAccount,@Stamp=@ReadStamp,@MediaID=@HiddenMedia;
 IF EXISTS(SELECT 1 FROM @MediaRows) THROW 51605,N'A customer without the section level opened media.',1;
 EXEC dbo.SystemGuide_SetLevels @Actor,'customer',@ReadAccount,@AllLevels;
 DELETE FROM @MediaRows;
 INSERT @MediaRows EXEC dbo.SystemGuide_Read @AccountID=@ReadAccount,@Stamp=@ReadStamp,@MediaID=@HiddenMedia;
 IF EXISTS(SELECT 1 FROM dbo.CRM_Account_Brands WHERE Account_ID=@ReadAccount AND Brand_ID=@Brand)
 BEGIN
  IF NOT EXISTS(SELECT 1 FROM @MediaRows WHERE FileName=N'hidden.png')
   THROW 51605,N'A matching customer could not open section media.',1;
 END
 ELSE IF EXISTS(SELECT 1 FROM @MediaRows) THROW 51605,N'Customer level assignment bypassed the brand.',1;
END;
DELETE FROM @DetailRows;
INSERT @DetailRows EXEC dbo.SystemGuide_Read @Actor=@Actor,@GuideID=@BasicGuide,@RequireLevels=1;
IF NOT EXISTS(SELECT 1 FROM @DetailRows WHERE Kind='section' AND ID=@HiddenSection)
 OR EXISTS(SELECT 1 FROM @DetailRows WHERE Kind='section' AND ID=@VisibleSection)
 THROW 51605,N'Standalone library did not require explicit section levels.',1;
DELETE FROM @MediaRows;
INSERT @MediaRows EXEC dbo.SystemGuide_Read @Actor=@Actor,@MediaID=@HiddenMedia,@RequireLevels=1;
IF NOT EXISTS(SELECT 1 FROM @MediaRows WHERE FileName=N'hidden.png')
 THROW 51605,N'Standalone library blocked authorized media.',1;
DECLARE @SearchRows table(Kind varchar(10),ID int,ParentID int,NameAr nvarchar(255),NameEn nvarchar(255),DetailsAr nvarchar(max),DetailsEn nvarchar(max));
INSERT @SearchRows EXEC dbo.SystemGuide_Read @Actor=@Actor,@RequireLevels=1,@SearchLibrary=1;
IF NOT EXISTS(SELECT 1 FROM @SearchRows WHERE Kind='section' AND ID=@HiddenSection)
 OR EXISTS(SELECT 1 FROM @SearchRows WHERE Kind='section' AND ID=@VisibleSection)
 OR NOT EXISTS(SELECT 1 FROM @SearchRows WHERE Kind='category' AND ID=@Child AND ParentID=@Category)
 THROW 51605,N'Library search returned an invalid scope or hierarchy.',1;
IF @ReadAccount IS NOT NULL AND EXISTS(SELECT 1 FROM dbo.CRM_Account_Brands WHERE Account_ID=@ReadAccount AND Brand_ID=@Brand)
BEGIN
 DELETE FROM @SearchRows;
 INSERT @SearchRows EXEC dbo.SystemGuide_Read @AccountID=@ReadAccount,@Stamp=@ReadStamp,@RequireLevels=1,@SearchLibrary=1;
 IF NOT EXISTS(SELECT 1 FROM @SearchRows WHERE Kind='section' AND ID=@HiddenSection)
  OR EXISTS(SELECT 1 FROM @SearchRows WHERE Kind='section' AND ID=@VisibleSection)
  THROW 51605,N'Customer library search returned an invalid scope.',1;
END;
DECLARE @BatchKind varchar(8),@BatchTargets xml;
DECLARE @BatchKinds table(Kind varchar(8) PRIMARY KEY);
INSERT @BatchKinds VALUES('employee'),('customer');
WHILE EXISTS(SELECT 1 FROM @BatchKinds)
BEGIN
 SELECT TOP(1) @BatchKind=Kind FROM @BatchKinds;
 DELETE FROM @BatchKinds WHERE Kind=@BatchKind;
 SET @BatchTargets=(SELECT TOP(2) ID [@id] FROM dbo.SystemGuideLevelTargets
  WHERE Kind=@BatchKind ORDER BY ID FOR XML PATH('account'),ROOT('targets'),TYPE);
 IF @BatchTargets.value('count(/targets/account)','int')<>2 CONTINUE;
 EXEC dbo.SystemGuide_SetAccountLevelsBatch @Actor,@BatchKind,@BatchTargets,@AorB;
 IF EXISTS(SELECT 1 FROM @BatchTargets.nodes('/targets/account') x(n)
  WHERE (SELECT COUNT(*) FROM dbo.SystemGuideLevelLinks l
    WHERE l.TargetKind=@BatchKind AND l.TargetID=n.value('(@id)[1]','int'))<>2
   OR NOT EXISTS(SELECT 1 FROM dbo.SystemGuideLevelLinks l WHERE l.TargetKind=@BatchKind
    AND l.TargetID=n.value('(@id)[1]','int') AND l.LevelID=@LevelA)
   OR NOT EXISTS(SELECT 1 FROM dbo.SystemGuideLevelLinks l WHERE l.TargetKind=@BatchKind
    AND l.TargetID=n.value('(@id)[1]','int') AND l.LevelID=@LevelB))
  THROW 51605,N'Batch levels did not replace all selected account assignments.',1;
END;
UPDATE dbo.UsersMembers SET Brand_ID=NULL WHERE ID=@Actor;
DELETE FROM @MediaRows;
INSERT @MediaRows EXEC dbo.SystemGuide_Read @Actor=@Actor,@MediaID=@HiddenMedia;
DELETE FROM @DetailRows;
INSERT @DetailRows EXEC dbo.SystemGuide_Read @Actor=@Actor,@GuideID=@BasicGuide;
DELETE FROM @ReaderRows;
INSERT @ReaderRows EXEC dbo.SystemGuide_Read @Actor=@Actor,@CategoryID=@Category;
IF EXISTS(SELECT 1 FROM @MediaRows) OR EXISTS(SELECT 1 FROM @DetailRows)
 OR EXISTS(SELECT 1 FROM @ReaderRows WHERE Kind IN('category','current','guide'))
 THROW 51605,N'Reader without the root brand opened guide content.',1;
UPDATE dbo.UsersMembers SET Brand_ID=@PreviousBrand WHERE ID=@Actor;
IF OBJECT_ID('dbo.SystemGuideRoles') IS NOT NULL OR OBJECT_ID('dbo.SystemGuideAccess') IS NOT NULL
 OR OBJECT_ID('dbo.SystemGuide_SaveRole') IS NOT NULL OR OBJECT_ID('dbo.SystemGuide_SaveAccessBatch') IS NOT NULL
 THROW 51605,N'Retired system guide permissions remain.',1;
EXEC dbo.SystemGuide_Delete @Actor,@Category,@Guide;
IF EXISTS(SELECT 1 FROM dbo.SystemGuides WHERE ID=@Guide)
 OR EXISTS(SELECT 1 FROM dbo.SystemGuideSections WHERE GuideID=@Guide)
 OR EXISTS(SELECT 1 FROM dbo.SystemGuideMedia WHERE GuideID=@Guide)
 THROW 51605,N'Guide deletion did not remove related records.',1;
EXEC dbo.CRM_Overview_Extensions @Actor;
"@
 }
 if($Test){$transaction.Rollback();'PASS: migrations, guide levels and assignments, scoped catalog, details and media, and existing readers; all changes rolled back.'}else{$transaction.Commit();'Maintenance account migration, bounded activity reader, circular read-state filter, and system guides committed.'}
 $transaction=$null
}catch{if($transaction -and $transaction.Connection){$transaction.Rollback()};throw}finally{$cn.Dispose()}
