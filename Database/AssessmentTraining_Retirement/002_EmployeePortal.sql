CREATE OR ALTER PROCEDURE dbo.EmployeePortal_Profile @Actor int,@Employee int
AS BEGIN SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND IsActive=1 AND ISNULL(IsDeleted,0)=0 AND (@Actor=@Employee OR [Type]=1)) THROW 51912,'Employee access denied.',1;
 SELECT u.FullName_Ar,u.Employee_Number,u.User_Image,u.Gender,b.Title_Ar BrandName,br.Title_Ar BranchName,d.Title_Ar DepartmentName,j.Title_Ar JobTitleName
 FROM dbo.UsersMembers u LEFT JOIN dbo.Brands b ON b.ID=u.Brand_ID LEFT JOIN dbo.Branches br ON br.ID=u.Branch_ID LEFT JOIN dbo.Departments d ON d.ID=u.Department_ID LEFT JOIN dbo.JobTitles j ON j.ID=u.JobTitle_ID WHERE u.ID=@Employee AND ISNULL(u.IsDeleted,0)=0;
END;
GO
CREATE OR ALTER PROCEDURE dbo.EmployeePortal_News @Actor int,@ID int=NULL
AS BEGIN SET NOCOUNT ON;
 DECLARE @Brand int;
 SELECT @Brand=Brand_ID FROM dbo.UsersMembers WHERE ID=@Actor AND IsActive=1 AND ISNULL(IsDeleted,0)=0;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND IsActive=1 AND ISNULL(IsDeleted,0)=0) THROW 51912,'Employee access denied.',1;
 IF @ID IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.News n JOIN dbo.Brands b ON b.ID=n.Brand_ID AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0 WHERE n.PID=@ID AND n.Brand_ID=@Brand AND n.IsActive=1 AND ISNULL(n.IsDeleted,0)=0) THROW 51912,'News unavailable.',1;
 SELECT n.*,b.Title_Ar Brand_Name FROM dbo.News n JOIN dbo.Brands b ON b.ID=n.Brand_ID AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0 WHERE n.Brand_ID=@Brand AND n.IsActive=1 AND ISNULL(n.IsDeleted,0)=0 AND (@ID IS NULL OR n.PID=@ID) ORDER BY n.Item_Order,n.[Date] DESC,n.PID DESC;
END;
GO
