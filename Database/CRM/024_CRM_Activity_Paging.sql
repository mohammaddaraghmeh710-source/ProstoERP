IF OBJECT_ID('dbo.Customer_Activity_LocalDate','TR') IS NOT NULL DROP TRIGGER dbo.Customer_Activity_LocalDate;
GO
CREATE OR ALTER VIEW dbo.CRM_v_Activity AS
SELECT l.ID,l.Actor_ID,l.Account_ID,l.Entity,l.Record_ID,l.Action,l.Before_Data,l.After_Data,l.Note,l.AddedDate,
 u.FullName_Ar User_Name,a.Name_AR Account_Name,CONVERT(nvarchar(40),N'إدارة النظام') Source_Name
FROM dbo.CRM_Activity_Logs l LEFT JOIN dbo.UsersMembers u ON u.ID=l.Actor_ID LEFT JOIN dbo.CRM_Accounts a ON a.ID=l.Account_ID
UNION ALL
SELECT -x.ID,x.ActorID,x.AccountID,COALESCE(x.Entity,CASE WHEN x.Action IN('login','logout','credentials','login-failed') THEN N'Customer_Session' ELSE N'Accounts' END),COALESCE(x.RecordID,x.AccountID),
CASE x.Action WHEN 'credentials' THEN N'تحديث بيانات الدخول' WHEN 'login' THEN N'تسجيل الدخول كعميل' WHEN 'logout' THEN N'تسجيل الخروج' WHEN 'login-failed' THEN N'محاولة دخول فاشلة' WHEN 'dashboard-view' THEN N'عرض لوحة العميل' WHEN 'contact-view' THEN N'عرض جهة اتصال' WHEN 'profile-update' THEN N'تعديل بيانات العميل' WHEN 'contact-create' THEN N'إضافة جهة اتصال' WHEN 'contact-update' THEN N'تعديل جهة اتصال / الحالة' WHEN 'contact-delete' THEN N'حذف جهة اتصال' WHEN 'feedback' THEN CONCAT(N'تقديم ',COALESCE(x.FeedbackTypeTitle,N'طلب')) ELSE x.Action END,x.Before_Data,x.After_Data,x.Note,
 CONVERT(datetime2,x.CreatedUtc AT TIME ZONE 'UTC' AT TIME ZONE 'Jordan Standard Time'),
 CASE WHEN x.ActorID IS NULL THEN COALESCE(a.Name_AR,N'زائر غير مصادق') ELSE u.FullName_Ar END,a.Name_AR,
 CASE WHEN x.ActorID IS NULL THEN N'بوابة العميل' ELSE N'إدارة النظام' END
FROM dbo.Customer_Portal_Activity x LEFT JOIN dbo.CRM_Accounts a ON a.ID=x.AccountID LEFT JOIN dbo.UsersMembers u ON u.ID=x.ActorID;
GO
IF COL_LENGTH('dbo.Customer_Portal_Activity','LocalAddedDate') IS NOT NULL ALTER TABLE dbo.Customer_Portal_Activity DROP COLUMN LocalAddedDate;
GO
-- Authenticate once, keep account ownership in the relational predicate, and page before rendering XML.
CREATE OR ALTER PROCEDURE dbo.CRM_Select_Logs @Actor_ID int,@User_ID int=NULL,@From date=NULL,@To date=NULL,@Entity nvarchar(80)=NULL,@Account_ID int=NULL,
 @Page int=1,@PageSize int=NULL,@ActorKey nvarchar(50)=NULL,@Source nvarchar(40)=NULL AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @Admin bit;
 SELECT @Admin=CASE WHEN Type=1 THEN 1 ELSE 0 END FROM dbo.UsersMembers WHERE ID=@Actor_ID AND IsActive=1 AND ISNULL(IsDeleted,0)=0;
 IF @Admin IS NULL THROW 51200,N'يلزم تسجيل الدخول بحساب فعال.',1;
 IF @Page<1 OR @Page>100000 OR (@PageSize IS NOT NULL AND (@PageSize<1 OR @PageSize>500)) THROW 51201,N'رقم الصفحة غير صحيح.',1;
 DECLARE @Take int=ISNULL(@PageSize,2147483647),@Skip int=CASE WHEN @PageSize IS NULL THEN 0 ELSE (@Page-1)*@PageSize END;
 SELECT l.* FROM dbo.CRM_v_Activity l
 WHERE (@Admin=1 OR (l.Entity<>N'Customer_Session' AND EXISTS(SELECT 1 FROM dbo.CRM_Accounts a WHERE a.ID=l.Account_ID AND a.Owner_ID=@Actor_ID AND a.Is_Deleted=0)))
 AND (@User_ID IS NULL OR l.Actor_ID=@User_ID) AND (@From IS NULL OR l.AddedDate>=@From) AND (@To IS NULL OR l.AddedDate<DATEADD(day,1,CONVERT(datetime2,@To)))
 AND (@Entity IS NULL OR l.Entity=@Entity) AND (@Account_ID IS NULL OR l.Account_ID=@Account_ID) AND (@Source IS NULL OR l.Source_Name=@Source)
 AND (@ActorKey IS NULL OR @ActorKey=CASE WHEN l.Actor_ID IS NULL THEN 'customer:'+CONVERT(varchar(20),l.Account_ID) ELSE 'staff:'+CONVERT(varchar(20),l.Actor_ID) END)
 ORDER BY l.AddedDate DESC,l.ID DESC OFFSET @Skip ROWS FETCH NEXT @Take ROWS ONLY OPTION(RECOMPILE, MAX_GRANT_PERCENT=1);
END;
GO
CREATE OR ALTER PROCEDURE dbo.CRM_Log_FilterOptions @Actor_ID int AS
BEGIN
 SET NOCOUNT ON;
 DECLARE @Admin bit;
 SELECT @Admin=CASE WHEN Type=1 THEN 1 ELSE 0 END FROM dbo.UsersMembers WHERE ID=@Actor_ID AND IsActive=1 AND ISNULL(IsDeleted,0)=0;
 IF @Admin IS NULL THROW 51200,N'يلزم تسجيل الدخول بحساب فعال.',1;
 SELECT DISTINCT l.Actor_ID,l.Account_ID,l.User_Name,l.Account_Name,l.Source_Name,
 CASE WHEN l.Actor_ID IS NULL THEN 'customer:'+CONVERT(varchar(20),l.Account_ID) ELSE 'staff:'+CONVERT(varchar(20),l.Actor_ID) END Actor_Key
 FROM dbo.CRM_v_Activity l WHERE @Admin=1 OR (l.Entity<>N'Customer_Session' AND EXISTS(SELECT 1 FROM dbo.CRM_Accounts a WHERE a.ID=l.Account_ID AND a.Owner_ID=@Actor_ID AND a.Is_Deleted=0)) OPTION(RECOMPILE, MAX_GRANT_PERCENT=1);
END;
GO
