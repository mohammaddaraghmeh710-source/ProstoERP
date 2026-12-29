-- Authoritative career placement, separate from station certifications.
SET XACT_ABORT ON;
BEGIN TRAN;
IF OBJECT_ID('dbo.EmployeeCareer','U') IS NULL
BEGIN
 CREATE TABLE dbo.EmployeeCareer(
 ID int IDENTITY PRIMARY KEY, EmployeeID int NOT NULL REFERENCES dbo.UsersMembers(ID),
 BrandID int NOT NULL REFERENCES dbo.Brands(ID),FamilyID int NOT NULL,JobID int NOT NULL,GradeID int NOT NULL,
 Started date NOT NULL,BranchID int NULL,DepartmentID int NULL,StationID int NULL,ShiftID int NULL,
 Actor int NOT NULL REFERENCES dbo.UsersMembers(ID), ChangedUtc datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
 IsCurrent bit NOT NULL DEFAULT 1,
 FOREIGN KEY(BrandID,FamilyID) REFERENCES dbo.AcademyStructure(BrandID,ID),
 FOREIGN KEY(BrandID,JobID) REFERENCES dbo.AcademyStructure(BrandID,ID),
 FOREIGN KEY(BrandID,GradeID) REFERENCES dbo.AcademyStructure(BrandID,ID));
 CREATE UNIQUE INDEX UX_EmployeeCareer ON dbo.EmployeeCareer(EmployeeID) WHERE IsCurrent=1;
 CREATE INDEX IX_EmployeeCareerHistory ON dbo.EmployeeCareer(EmployeeID,ID DESC);
END;
COMMIT;
GO
IF OBJECT_ID('dbo.AssignEmployeeCareer','P') IS NULL EXEC('CREATE PROCEDURE dbo.AssignEmployeeCareer AS RETURN');
GO
ALTER PROCEDURE dbo.AssignEmployeeCareer @Actor int,@Employee int,@Brand int,@Family int,@Job int,@Grade int,@Started date,@Previous int,@Batch bit=0,@ExpectedBranch int=0,@ExpectedDepartment int=0
AS
BEGIN
 SET NOCOUNT ON;
 IF @@TRANCOUNT=0 THROW 52400,N'يجب حفظ الوظيفة والدرجة ضمن معاملة.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WITH(HOLDLOCK) WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
 THROW 52401,N'لا تملك صلاحية الحفظ.',1;
 DECLARE @branch int,@department int,@station int,@shift int,@type int,@old int;
 SELECT @branch=NULLIF(Branch_ID,0),@department=NULLIF(Department_ID,0),@station=NULLIF(JobTitle_ID,0),@shift=NULLIF(Shif_ID,0),@type=Type
 FROM dbo.UsersMembers WITH(UPDLOCK,HOLDLOCK) WHERE ID=@Employee AND ISNULL(IsDeleted,0)=0 AND Type<>7
 AND (Brand_ID=@Brand OR Type=1) AND (@Batch=0 OR (Type<>1 AND IsActive=1 AND Branch_ID=@ExpectedBranch AND Department_ID=@ExpectedDepartment));
 IF @type IS NULL OR (@type<>1 AND @branch IS NULL) OR (@type IN (4,6) AND @department IS NULL)
 THROW 52402,N'راجع ربط الموظف بالعلامة والفرع والقسم.',1;
 IF @Started IS NULL OR @Started>CONVERT(date,GETDATE()) OR @Started<'19000101' THROW 52403,N'أدخل تاريخ استلام صحيحًا لا يتجاوز اليوم.',1;
 SELECT @old=ID FROM dbo.EmployeeCareer WITH(UPDLOCK,HOLDLOCK) WHERE EmployeeID=@Employee AND IsCurrent=1;
 IF ISNULL(@old,0)<>@Previous OR (@Batch=1 AND @old IS NOT NULL) THROW 52404,N'تغيّرت بيانات الوظيفة والدرجة. أعد فتح بيانات الموظف.',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.AcademyStructure g WITH(HOLDLOCK)
 JOIN dbo.AcademyStructure j WITH(HOLDLOCK) ON j.ID=g.ParentID
 JOIN dbo.AcademyStructure f WITH(HOLDLOCK) ON f.ID=j.ParentID
 JOIN dbo.Brands b WITH(HOLDLOCK) ON b.ID=g.BrandID
 WHERE g.ID=@Grade AND g.Kind='grade' AND j.ID=@Job AND j.Kind='job' AND f.ID=@Family AND f.Kind='family' AND b.ID=@Brand
 AND g.Active=1 AND j.Active=1 AND f.Active=1 AND g.Archived=0 AND j.Archived=0 AND f.Archived=0 AND b.IsActive=1 AND b.IsDeleted=0)
 THROW 52405,N'اختر العائلة والمسمى والدرجة من العلامة نفسها.',1;
 IF @type<>1 AND NOT EXISTS(SELECT 1 FROM dbo.Branches b WITH(HOLDLOCK) WHERE b.ID=@branch AND b.BrandID=@Brand AND b.IsActive=1 AND b.IsDeleted=0)
 THROW 52406,N'الفرع غير متاح لهذه العلامة.',1;
 IF @department IS NOT NULL AND @type<>1 AND NOT EXISTS(SELECT 1 FROM dbo.Departments WITH(HOLDLOCK) WHERE ID=@department AND BranchID=@branch AND IsDeleted=0 AND IsActive=1)
 THROW 52407,N'القسم غير متاح ضمن فرع الموظف.',1;
 IF @station IS NOT NULL AND @type<>1 AND NOT EXISTS(SELECT 1 FROM dbo.JobTitles WITH(HOLDLOCK) WHERE ID=@station AND DepartmentID=@department AND IsActive=1 AND IsDeleted=0)
 THROW 52408,N'المحطة غير متاحة ضمن قسم الموظف.',1;
 IF EXISTS(SELECT 1 FROM dbo.EmployeeCareer WHERE ID=@old AND GradeID=@Grade AND Started=@Started
 AND ISNULL(BranchID,0)=ISNULL(@branch,0) AND ISNULL(DepartmentID,0)=ISNULL(@department,0)
 AND ISNULL(StationID,0)=ISNULL(@station,0) AND ISNULL(ShiftID,0)=ISNULL(@shift,0)) RETURN;
 IF EXISTS(SELECT 1 FROM dbo.EmployeeCareer WHERE ID=@old AND GradeID<>@Grade AND Started>@Started)
 THROW 52409,N'تاريخ استلام الوظيفة الجديدة يسبق تاريخ الوظيفة الحالية.',1;
 UPDATE dbo.EmployeeCareer SET IsCurrent=0 WHERE ID=@old;
 INSERT dbo.EmployeeCareer(EmployeeID,BrandID,FamilyID,JobID,GradeID,Started,BranchID,DepartmentID,StationID,ShiftID,Actor)
 VALUES(@Employee,@Brand,@Family,@Job,@Grade,@Started,@branch,@department,@station,@shift,@Actor);
END;
GO
IF OBJECT_ID('dbo.EmployeeCareerGuard','TR') IS NULL EXEC('CREATE TRIGGER dbo.EmployeeCareerGuard ON dbo.AcademyStructure AFTER UPDATE AS RETURN');
GO
ALTER TRIGGER dbo.EmployeeCareerGuard ON dbo.AcademyStructure AFTER UPDATE AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS(SELECT 1 FROM inserted i JOIN deleted d ON d.ID=i.ID JOIN dbo.EmployeeCareer c WITH(HOLDLOCK)
 ON c.IsCurrent=1 AND i.ID IN (c.FamilyID,c.JobID,c.GradeID)
 WHERE i.Active=0 OR i.Archived=1 OR ISNULL(i.ParentID,0)<>ISNULL(d.ParentID,0))
 THROW 52005,N'التعريف مرتبط بموظفين. راجع وظائفهم ودرجاتهم أولًا.',1;
END;
GO
