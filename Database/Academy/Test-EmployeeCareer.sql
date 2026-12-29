SET XACT_ABORT ON;
IF DB_NAME()<>'Prosto_Live' OR SERVERPROPERTY('MachineName')<>HOST_NAME() THROW 52110,'Local development only',1;
BEGIN TRAN;
DECLARE @actor int=(SELECT TOP 1 ID FROM dbo.UsersMembers WHERE Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0 ORDER BY CASE WHEN UserName='admin' THEN 0 ELSE 1 END,ID);
IF @actor IS NULL THROW 52111,'No active admin',1;

DECLARE @emp int=117,@b int,@d int,@f int,@j int,@g int,@g2 int,@v int,@date date=CONVERT(date,GETDATE());
SELECT @b=Branch_ID,@d=Department_ID FROM dbo.UsersMembers WHERE ID=@emp AND Employee_Number=100 AND Brand_ID=29;
SELECT @f=j.ParentID,@j=j.ID,@g=g.ID FROM dbo.AcademyStructure g JOIN dbo.AcademyStructure j ON j.ID=g.ParentID WHERE g.Archived=0 AND j.Archived=0 AND j.NameEn=N'Cook' AND g.NameEn=N'Junior' AND j.BrandID=29;
SELECT @g2=ID FROM dbo.AcademyStructure WHERE ParentID=@j AND NameEn=N'Senior' AND Archived=0;
IF @g2 IS NULL OR @d IS NULL THROW 52999,'Fixture missing',1;
EXEC dbo.AssignEmployeeCareer @actor,@emp,29,@f,@j,@g,@date,0,1,@b,@d;
EXEC dbo.AssignEmployeeCareer @actor,131,29,@f,@j,@g,@date,0,1,@b,@d;
SELECT @v=ID FROM dbo.EmployeeCareer WHERE EmployeeID=@emp AND IsCurrent=1;
EXEC dbo.AssignEmployeeCareer @actor,@emp,29,@f,@j,@g,@date,@v;
EXEC dbo.AssignEmployeeCareer @actor,@emp,29,@f,@j,@g2,@date,@v;
IF (SELECT COUNT(*) FROM dbo.EmployeeCareer WHERE EmployeeID=@emp)<>2 THROW 52999,'history failed',1;
IF (SELECT COUNT(*) FROM dbo.EmployeeCareer WHERE IsCurrent=1 AND EmployeeID IN(117,131))<>2 THROW 52999,'current failed',1;
SELECT @v=ID FROM dbo.EmployeeCareer WHERE EmployeeID=@emp AND IsCurrent=1;
SELECT @j=j.ID,@f=j.ParentID,@g=g.ID FROM dbo.AcademyStructure j JOIN dbo.AcademyStructure g ON g.ParentID=j.ID WHERE j.NameEn='Cashier' AND j.BrandID=29 AND g.NameEn='Junior' AND j.Archived=0 AND g.Archived=0;
EXEC dbo.AssignEmployeeCareer @actor,@emp,29,@f,@j,@g,@date,@v;
BEGIN TRY
 EXEC dbo.AssignEmployeeCareer @actor,@emp,29,@f,@j,@g,@date,@v;
 THROW 52999,'Stale accepted',1;
END TRY BEGIN CATCH IF ERROR_NUMBER()<>52404 THROW; END CATCH;
SELECT @v=ID FROM dbo.EmployeeCareer WHERE EmployeeID=@emp AND IsCurrent=1;
BEGIN TRY
 EXEC dbo.AssignEmployeeCareer @actor,@emp,29,@f,@j,0,@date,@v;
 THROW 52999,'Missing grade accepted',1;
END TRY BEGIN CATCH IF ERROR_NUMBER()<>52405 THROW; END CATCH;
ROLLBACK;
