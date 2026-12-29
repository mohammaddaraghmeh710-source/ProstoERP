-- Operational requirements and staff records. Each save appends a snapshot.
SET XACT_ABORT ON;
BEGIN TRAN;
IF OBJECT_ID('dbo.AcademyRoleVersion','U') IS NULL
BEGIN
 CREATE TABLE dbo.AcademyRoleVersion(
 ID int IDENTITY PRIMARY KEY,BrandID int NOT NULL REFERENCES dbo.Brands(ID),
 Mode varchar(10) NOT NULL CHECK(Mode='profile'),
 SubjectID int NOT NULL,RoleID int NULL REFERENCES dbo.AcademyStructure(ID),
 EmployeeID int NULL REFERENCES dbo.UsersMembers(ID),BranchID int NULL REFERENCES dbo.Branches(ID),
 DepartmentID int NULL REFERENCES dbo.Departments(ID),CurrentStationID int NULL REFERENCES dbo.JobTitles(ID),
 CurrentVersion bit NOT NULL DEFAULT 1,Actor int NOT NULL REFERENCES dbo.UsersMembers(ID),
 ChangedUtc datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
 CHECK(EmployeeID IS NOT NULL AND EmployeeID=SubjectID));
 CREATE UNIQUE INDEX UX_AcademyRoleCurrent ON dbo.AcademyRoleVersion(BrandID,Mode,SubjectID) WHERE CurrentVersion=1;
 CREATE TABLE dbo.AcademyRoleScope(
 VersionID int NOT NULL REFERENCES dbo.AcademyRoleVersion(ID),
 DepartmentID int NOT NULL REFERENCES dbo.Departments(ID),
 StationID int NULL REFERENCES dbo.JobTitles(ID),
 UNIQUE(VersionID,DepartmentID,StationID));
 CREATE INDEX IX_RoleStation ON dbo.AcademyRoleScope(StationID,DepartmentID);
END;
COMMIT;
GO
IF OBJECT_ID('dbo.AcademyRoleSave','P') IS NULL EXEC('CREATE PROCEDURE dbo.AcademyRoleSave AS RETURN');
GO
ALTER PROCEDURE dbo.AcademyRoleSave
 @Actor int,@Brand int,@Mode varchar(10),@Subject int,@Role int,@Previous int,
 @Branch int,@Department int,@CurrentStation int,@Scope xml
AS
BEGIN
 SET NOCOUNT ON;
 SET XACT_ABORT ON;
 SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
 BEGIN TRAN;
 BEGIN TRY
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
    THROW 52201,N'الإجراء غير متاح.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.Brands WITH(UPDLOCK) WHERE ID=@Brand AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
    THROW 52202,N'العلامة غير متاحة.',1;
 IF @Mode<>'profile' OR @Subject<=0
    THROW 52203,N'راجع نوع السجل.',1;
 DECLARE @old int,@job int,@oldRole int,@id int;
 SELECT @old=ID,@oldRole=RoleID FROM dbo.AcademyRoleVersion WITH(UPDLOCK)
 WHERE CurrentVersion=1 AND BrandID=@Brand AND Mode=@Mode AND SubjectID=@Subject;
 IF ISNULL(@old,0)<>@Previous THROW 52204,N'تغيّرت البيانات. حدّث الصفحة قبل الحفظ.',1;
 DECLARE @items TABLE(d int NOT NULL,s int NULL);
 INSERT @items SELECT x.value('@d','int'),NULLIF(x.value('@s','int'),0) FROM @Scope.nodes('/items/i') n(x);
 IF EXISTS(SELECT 1 FROM @items GROUP BY d,s HAVING COUNT(*)>1) THROW 52205,N'تكرار في الاختيار.',1;
 IF EXISTS(SELECT 1 FROM @items i LEFT JOIN dbo.Departments d ON d.ID=i.d AND d.IsActive=1 AND ISNULL(d.IsDeleted,0)=0
 LEFT JOIN dbo.Branches b ON b.ID=d.BranchID AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0 AND b.BrandID=@Brand
 LEFT JOIN dbo.JobTitles s ON s.ID=i.s AND s.DepartmentID=d.ID AND s.IsActive=1 AND ISNULL(s.IsDeleted,0)=0
 WHERE b.ID IS NULL OR (i.s IS NOT NULL AND s.ID IS NULL) OR (@Mode='profile' AND i.s IS NULL))
    THROW 52206,N'راجع تبعية الأقسام والمحطات وحالتها.',1;
 SELECT @job=CASE WHEN Kind='job' THEN ID ELSE ParentID END FROM dbo.AcademyStructure WHERE ID=@Role AND BrandID=@Brand AND Kind IN ('job','grade') AND Active=1 AND Archived=0;
 IF @Role<>0 AND NOT EXISTS(SELECT 1 FROM dbo.AcademyStructure j JOIN dbo.AcademyStructure f ON f.ID=j.ParentID WHERE j.ID=@job AND j.Kind='job' AND j.Active=1 AND j.Archived=0 AND f.Active=1 AND f.Archived=0)
    THROW 52207,N'المسمى أو الدرجة غير متاحة.',1;
   IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Subject AND Brand_ID=@Brand AND Type<>1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0
     AND ISNULL(Branch_ID,0)=@Branch AND ISNULL(Department_ID,0)=@Department AND ISNULL(JobTitle_ID,0)=@CurrentStation)
     THROW 52209,N'تغيّر موقع الموظف أو حسابه. حدّث الصفحة.',1;
 UPDATE dbo.AcademyRoleVersion SET CurrentVersion=0 WHERE ID=@old;
 INSERT dbo.AcademyRoleVersion(BrandID,Mode,SubjectID,RoleID,EmployeeID,BranchID,DepartmentID,CurrentStationID,Actor)
 VALUES(@Brand,@Mode,@Subject,NULLIF(@Role,0),CASE WHEN @Mode='profile' THEN @Subject END,NULLIF(@Branch,0),NULLIF(@Department,0),NULLIF(@CurrentStation,0),@Actor);
 SET @id=SCOPE_IDENTITY();
 INSERT dbo.AcademyRoleScope SELECT @id,d,s FROM @items;
 COMMIT;
 END TRY
 BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK;
 THROW;
 END CATCH
END;
GO
-- Keep existing structure procedures intact.
IF OBJECT_ID('dbo.AcademyRoleGuard','TR') IS NULL EXEC('CREATE TRIGGER dbo.AcademyRoleGuard ON dbo.AcademyStructure AFTER UPDATE AS RETURN');
GO
ALTER TRIGGER dbo.AcademyRoleGuard ON dbo.AcademyStructure AFTER UPDATE AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS(SELECT 1 FROM inserted i JOIN deleted old ON old.ID=i.ID
 JOIN dbo.AcademyRoleVersion v WITH(HOLDLOCK) ON v.RoleID=i.ID AND v.CurrentVersion=1
 WHERE (i.Archived=1 OR i.Active=0 OR ISNULL(i.ParentID,0)<>ISNULL(old.ParentID,0))
 AND v.Mode='profile')
 THROW 52005,N'الوظيفة مرتبطة بملف موظف. راجع الارتباطات أولًا.',1;
END;
GO
