-- Run after 011_Permissions.sql. No changes to existing policy rows.
SET XACT_ABORT ON;
BEGIN TRANSACTION;
GO
-- Existing narrow grants must be reviewed before changing administrator scope to global.
IF CHARINDEX('b.Type=1 AND scopeRule.ScopeID=1)',OBJECT_DEFINITION(OBJECT_ID('dbo.Correspondence_RecipientsFor')))=0 AND EXISTS(
 SELECT 1 FROM dbo.Correspondence_Policy p CROSS APPLY OPENJSON(p.Config,'$.roles') r
 WHERE JSON_VALUE(r.value,'$.scopes[0]')<>'0')
 THROW 51400,N'راجع صلاحيات مدير النظام السابقة وأوقفها قبل تفعيل النطاق العام.',1;
GO
CREATE OR ALTER FUNCTION dbo.Correspondence_RecipientsFor(@Actor int,@Brand int,@Draft nvarchar(max))
RETURNS TABLE AS RETURN
SELECT b.ID,b.FullName_Ar,b.User_Image,b.Type,b.Brand_ID,b.Branch_ID,b.Shif_ID
FROM dbo.UsersMembers a JOIN dbo.UsersMembers b ON a.ID<>b.ID
LEFT JOIN dbo.Brands br ON br.ID=b.Brand_ID AND ISNULL(br.IsDeleted,0)=0 AND ISNULL(br.IsActive,1)=1
LEFT JOIN dbo.Correspondence_Policy p ON p.BrandID=a.Brand_ID
OUTER APPLY (
 SELECT r.* FROM OPENJSON(COALESCE(@Draft,p.Config,dbo.Correspondence_DefaultPolicy()),'$.roles')
 WITH(id int,flags int,AdminScope int '$.scopes[0]',BranchScope int '$.scopes[1]',
      ShiftScope int '$.scopes[2]',EmployeeScope int '$.scopes[3]',
      QualityScope int '$.scopes[4]',DepartmentScope int '$.scopes[5]') r
 WHERE r.id=a.Type AND r.flags&1=1
) grantRow
CROSS APPLY (VALUES(CASE b.Type WHEN 1 THEN grantRow.AdminScope WHEN 2 THEN grantRow.BranchScope
 WHEN 3 THEN grantRow.ShiftScope WHEN 4 THEN grantRow.EmployeeScope WHEN 5 THEN grantRow.QualityScope
 WHEN 6 THEN grantRow.DepartmentScope END)) scopeRule(ScopeID)
WHERE a.ID=@Actor AND a.IsActive=1 AND ISNULL(a.IsDeleted,0)=0 AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0
AND ((a.Type<>1 AND EXISTS(SELECT 1 FROM dbo.Brands own WHERE own.ID=a.Brand_ID AND ISNULL(own.IsDeleted,0)=0 AND ISNULL(own.IsActive,1)=1)
      AND b.Type=1 AND scopeRule.ScopeID=1)
 OR (a.Type=1 AND br.ID=@Brand AND b.Type<>1)
 OR (a.Type<>1 AND b.Type<>1 AND a.Brand_ID=br.ID
 AND (b.Type=4 OR (b.Type IN(2,5) AND scopeRule.ScopeID IN(1,2))
   OR (b.Type=3 AND scopeRule.ScopeID IN(1,2,4)) OR (b.Type=6 AND scopeRule.ScopeID IN(1,2,3,4)))
 AND (scopeRule.ScopeID=1 OR
 (a.Branch_ID=b.Branch_ID AND (scopeRule.ScopeID=2 OR
 (scopeRule.ScopeID IN(3,5) AND a.Department_ID=b.Department_ID AND (scopeRule.ScopeID=3 OR a.Shif_ID=b.Shif_ID))
 OR (scopeRule.ScopeID=4 AND a.Shif_ID=b.Shif_ID))))));
GO
CREATE OR ALTER PROCEDURE dbo.Correspondence_Policies @Actor int,@Operation varchar(12)='load',@Brand int=0,@Revision int=0,@Source int=0,@Config nvarchar(max)=NULL AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0) THROW 51400,N'غير مسموح.',1;
 IF @Operation='brands' BEGIN SELECT ID,Title_Ar FROM dbo.Brands WHERE ISNULL(IsDeleted,0)=0 AND ISNULL(IsActive,1)=1 ORDER BY Title_Ar; RETURN; END;
 IF NOT EXISTS(SELECT 1 FROM dbo.Brands WHERE ID=@Brand AND ISNULL(IsDeleted,0)=0 AND ISNULL(IsActive,1)=1) THROW 51400,N'اختر علامة تجارية فعالة.',1;
 IF @Operation='defaults' BEGIN SELECT dbo.Correspondence_DefaultPolicy() Config; RETURN; END;
 IF @Operation='people' BEGIN
 SELECT u.ID,u.FullName_Ar,u.Type,b.Title_Ar Branch,d.Title_Ar Dept,s.Title_Ar ShiftName FROM dbo.UsersMembers u
 LEFT JOIN dbo.Branches b ON b.ID=u.Branch_ID LEFT JOIN dbo.Departments d ON d.ID=u.Department_ID LEFT JOIN dbo.Shift s ON s.ID=u.Shif_ID
 WHERE u.Brand_ID=@Brand AND u.IsActive=1 AND ISNULL(u.IsDeleted,0)=0 AND u.Type BETWEEN 2 AND 6 ORDER BY u.FullName_Ar; RETURN; END;
 IF @Operation='preview' BEGIN
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Source AND Type BETWEEN 2 AND 6 AND Brand_ID=@Brand) THROW 51400,N'اختر حسابًا من العلامة المحددة.',1;
 SELECT r.FullName_Ar,r.Type,b.Title_Ar Branch FROM dbo.Correspondence_RecipientsFor(@Source,@Brand,@Config) r LEFT JOIN dbo.Branches b ON b.ID=r.Branch_ID ORDER BY r.Type,r.FullName_Ar OPTION (MAX_GRANT_PERCENT=1,RECOMPILE); RETURN; END;
 IF @Operation='audit' BEGIN SELECT TOP(100) h.ID,h.Operation,h.SourceBrand,h.BeforeJson,h.AfterJson,CONVERT(varchar(19),h.ChangedUtc,120) AS Stamp,u.FullName_Ar FROM dbo.Correspondence_PolicyAudit h LEFT JOIN dbo.UsersMembers u ON u.ID=h.ActorID WHERE h.BrandID=@Brand ORDER BY h.ID DESC; RETURN; END;
 IF @Operation IN('save','copy','reset') BEGIN
 BEGIN TRAN;
 DECLARE @before nvarchar(max),@rev int;
 SELECT @before=Config,@rev=Revision FROM dbo.Correspondence_Policy WITH(UPDLOCK,HOLDLOCK) WHERE BrandID=@Brand;
 IF ISNULL(@rev,0)<>@Revision THROW 51400,N'عدّل مدير آخر الإعدادات. حدّث الصفحة قبل الحفظ.',1;
 IF @Operation='reset' SET @Config=dbo.Correspondence_DefaultPolicy();
 IF @Operation='copy' BEGIN
 IF @Source=@Brand OR NOT EXISTS(SELECT 1 FROM dbo.Brands WHERE ID=@Source AND IsActive=1 AND ISNULL(IsDeleted,0)=0) THROW 51400,N'اختر علامة أخرى للنسخ.',1;
 IF ISNULL(@Config,'')<>ISNULL((SELECT Config FROM dbo.Correspondence_Policy WHERE BrandID=@Source),dbo.Correspondence_DefaultPolicy()) THROW 51400,N'تغيّرت صلاحيات المصدر. أعد تحميل المعاينة.',1; END;
 IF ISNULL(ISJSON(@Config),0)=0 OR ISNULL(TRY_CONVERT(int,JSON_VALUE(@Config,'$.notices')),-1) NOT BETWEEN 0 AND 1023 THROW 51400,N'إعدادات التنبيه غير صحيحة.',1;
 IF (SELECT COUNT(*) FROM OPENJSON(@Config,'$.roles'))<>5 OR
 (SELECT COUNT(DISTINCT id) FROM OPENJSON(@Config,'$.roles') WITH(id int,flags int,scopes nvarchar(max) AS JSON) r
 WHERE id BETWEEN 2 AND 6 AND flags BETWEEN 0 AND 255 AND (SELECT COUNT(*) FROM OPENJSON(scopes) WHERE TRY_CONVERT(int,[key]) BETWEEN 0 AND 5 AND TRY_CONVERT(int,value) BETWEEN 0 AND 5)=6 AND (SELECT COUNT(*) FROM OPENJSON(scopes))=6)<>5 THROW 51400,N'راجع صلاحيات الأدوار.',1;
 IF EXISTS(SELECT 1 FROM OPENJSON(@Config,'$.roles') WITH(scopes nvarchar(max) AS JSON) r
   CROSS APPLY OPENJSON(r.scopes) s
   WHERE (s.[key]='0' AND s.value NOT IN ('0','1'))
      OR (s.[key] IN('1','4') AND s.value NOT IN ('0','1','2'))
      OR (s.[key]='2' AND s.value NOT IN ('0','1','2','4'))
      OR (s.[key]='5' AND s.value='5'))
 THROW 51400,N'نطاق المراسلة غير متاح لهذا الدور.',1;
 IF @rev IS NULL INSERT dbo.Correspondence_Policy(BrandID,Config) VALUES(@Brand,@Config);
 ELSE UPDATE dbo.Correspondence_Policy SET Config=@Config,Revision=Revision+1 WHERE BrandID=@Brand;
 INSERT dbo.Correspondence_PolicyAudit(BrandID,ActorID,Operation,SourceBrand,BeforeJson,AfterJson) VALUES(@Brand,@Actor,@Operation,NULLIF(@Source,0),ISNULL(@before,dbo.Correspondence_DefaultPolicy()),@Config);
 COMMIT;
 END;
 SELECT ISNULL(p.Config,dbo.Correspondence_DefaultPolicy()) Config,ISNULL(p.Revision,0) Revision FROM (SELECT @Brand id) b LEFT JOIN dbo.Correspondence_Policy p ON p.BrandID=b.id;
END;
GO
COMMIT;
