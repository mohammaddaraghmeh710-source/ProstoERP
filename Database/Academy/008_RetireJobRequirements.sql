SET XACT_ABORT ON;
BEGIN TRY
BEGIN TRAN;
IF OBJECT_ID('dbo.DemoAcademyProsto','U') IS NOT NULL
 EXEC(N'UPDATE m SET VersionID=NULL FROM dbo.DemoAcademyProsto m JOIN dbo.AcademyRoleVersion v ON v.ID=m.VersionID WHERE v.Mode=''rule''');
DELETE a FROM dbo.AcademyRoleScope a JOIN dbo.AcademyRoleVersion v WITH(UPDLOCK,HOLDLOCK) ON v.ID=a.VersionID WHERE v.Mode='rule';
DELETE FROM dbo.AcademyRoleVersion WHERE Mode='rule';
IF OBJECT_ID('dbo.CK_AcademyProfilesOnly','C') IS NULL
 ALTER TABLE dbo.AcademyRoleVersion WITH CHECK ADD CONSTRAINT CK_AcademyProfilesOnly CHECK(Mode='profile');
EXEC(N'ALTER PROCEDURE dbo.AcademyRoleSave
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
    THROW 52201,N''الإجراء غير متاح.'',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.Brands WITH(UPDLOCK) WHERE ID=@Brand AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
    THROW 52202,N''العلامة غير متاحة.'',1;
 IF @Mode<>''profile'' OR @Subject<=0
    THROW 52203,N''راجع نوع السجل.'',1;
 DECLARE @old int,@job int,@oldRole int,@id int;
 SELECT @old=ID,@oldRole=RoleID FROM dbo.AcademyRoleVersion WITH(UPDLOCK)
 WHERE CurrentVersion=1 AND BrandID=@Brand AND Mode=@Mode AND SubjectID=@Subject;
 IF ISNULL(@old,0)<>@Previous THROW 52204,N''تغيّرت البيانات. حدّث الصفحة قبل الحفظ.'',1;
 DECLARE @items TABLE(d int NOT NULL,s int NULL);
 INSERT @items SELECT x.value(''@d'',''int''),NULLIF(x.value(''@s'',''int''),0) FROM @Scope.nodes(''/items/i'') n(x);
 IF EXISTS(SELECT 1 FROM @items GROUP BY d,s HAVING COUNT(*)>1) THROW 52205,N''تكرار في الاختيار.'',1;
 IF EXISTS(SELECT 1 FROM @items i LEFT JOIN dbo.Departments d ON d.ID=i.d AND d.IsActive=1 AND ISNULL(d.IsDeleted,0)=0
 LEFT JOIN dbo.Branches b ON b.ID=d.BranchID AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0 AND b.BrandID=@Brand
 LEFT JOIN dbo.JobTitles s ON s.ID=i.s AND s.DepartmentID=d.ID AND s.IsActive=1 AND ISNULL(s.IsDeleted,0)=0
 WHERE b.ID IS NULL OR (i.s IS NOT NULL AND s.ID IS NULL) OR (@Mode=''profile'' AND i.s IS NULL))
    THROW 52206,N''راجع تبعية الأقسام والمحطات وحالتها.'',1;
 SELECT @job=CASE WHEN Kind=''job'' THEN ID ELSE ParentID END FROM dbo.AcademyStructure WHERE ID=@Role AND BrandID=@Brand AND Kind IN (''job'',''grade'') AND Active=1 AND Archived=0;
 IF @Role<>0 AND NOT EXISTS(SELECT 1 FROM dbo.AcademyStructure j JOIN dbo.AcademyStructure f ON f.ID=j.ParentID WHERE j.ID=@job AND j.Kind=''job'' AND j.Active=1 AND j.Archived=0 AND f.Active=1 AND f.Archived=0)
    THROW 52207,N''المسمى أو الدرجة غير متاحة.'',1;
   IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WHERE ID=@Subject AND Brand_ID=@Brand AND Type<>1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0
     AND ISNULL(Branch_ID,0)=@Branch AND ISNULL(Department_ID,0)=@Department AND ISNULL(JobTitle_ID,0)=@CurrentStation)
     THROW 52209,N''تغيّر موقع الموظف أو حسابه. حدّث الصفحة.'',1;
 UPDATE dbo.AcademyRoleVersion SET CurrentVersion=0 WHERE ID=@old;
 INSERT dbo.AcademyRoleVersion(BrandID,Mode,SubjectID,RoleID,EmployeeID,BranchID,DepartmentID,CurrentStationID,Actor)
 VALUES(@Brand,@Mode,@Subject,NULLIF(@Role,0),CASE WHEN @Mode=''profile'' THEN @Subject END,NULLIF(@Branch,0),NULLIF(@Department,0),NULLIF(@CurrentStation,0),@Actor);
 SET @id=SCOPE_IDENTITY();
 INSERT dbo.AcademyRoleScope SELECT @id,d,s FROM @items;
 COMMIT;
 END TRY
 BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK;
 THROW;
 END CATCH
END;');
EXEC(N'ALTER TRIGGER dbo.AcademyRoleGuard ON dbo.AcademyStructure AFTER UPDATE AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS(SELECT 1 FROM inserted i JOIN deleted old ON old.ID=i.ID
 JOIN dbo.AcademyRoleVersion v WITH(HOLDLOCK) ON v.RoleID=i.ID AND v.CurrentVersion=1
 WHERE (i.Archived=1 OR i.Active=0 OR ISNULL(i.ParentID,0)<>ISNULL(old.ParentID,0))
 AND v.Mode=''profile'')
 THROW 52005,N''الوظيفة مرتبطة بملف موظف. راجع الارتباطات أولًا.'',1;
END;');
EXEC(N'ALTER PROCEDURE dbo.AssignEmployeeCareer @Actor int,@Employee int,@Brand int,@Family int,@Job int,@Grade int,@Started date,@Previous int,@Batch bit=0,@ExpectedBranch int=0,@ExpectedDepartment int=0
AS
BEGIN
 SET NOCOUNT ON;
 IF @@TRANCOUNT=0 THROW 52400,N''يجب حفظ الوظيفة والدرجة ضمن معاملة.'',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.UsersMembers WITH(HOLDLOCK) WHERE ID=@Actor AND Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0)
 THROW 52401,N''لا تملك صلاحية الحفظ.'',1;
 DECLARE @branch int,@department int,@station int,@shift int,@type int,@old int;
 SELECT @branch=NULLIF(Branch_ID,0),@department=NULLIF(Department_ID,0),@station=NULLIF(JobTitle_ID,0),@shift=NULLIF(Shif_ID,0),@type=Type
 FROM dbo.UsersMembers WITH(UPDLOCK,HOLDLOCK) WHERE ID=@Employee AND ISNULL(IsDeleted,0)=0 AND Type<>7
 AND (Brand_ID=@Brand OR Type=1) AND (@Batch=0 OR (Type<>1 AND IsActive=1 AND Branch_ID=@ExpectedBranch AND Department_ID=@ExpectedDepartment));
 IF @type IS NULL OR (@type<>1 AND @branch IS NULL) OR (@type IN (4,6) AND @department IS NULL)
 THROW 52402,N''راجع ربط الموظف بالعلامة والفرع والقسم.'',1;
 IF @Started IS NULL OR @Started>CONVERT(date,GETDATE()) OR @Started<''19000101'' THROW 52403,N''أدخل تاريخ استلام صحيحًا لا يتجاوز اليوم.'',1;
 SELECT @old=ID FROM dbo.EmployeeCareer WITH(UPDLOCK,HOLDLOCK) WHERE EmployeeID=@Employee AND IsCurrent=1;
 IF ISNULL(@old,0)<>@Previous OR (@Batch=1 AND @old IS NOT NULL) THROW 52404,N''تغيّرت بيانات الوظيفة والدرجة. أعد فتح بيانات الموظف.'',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.AcademyStructure g WITH(HOLDLOCK)
 JOIN dbo.AcademyStructure j WITH(HOLDLOCK) ON j.ID=g.ParentID
 JOIN dbo.AcademyStructure f WITH(HOLDLOCK) ON f.ID=j.ParentID
 JOIN dbo.Brands b WITH(HOLDLOCK) ON b.ID=g.BrandID
 WHERE g.ID=@Grade AND g.Kind=''grade'' AND j.ID=@Job AND j.Kind=''job'' AND f.ID=@Family AND f.Kind=''family'' AND b.ID=@Brand
 AND g.Active=1 AND j.Active=1 AND f.Active=1 AND g.Archived=0 AND j.Archived=0 AND f.Archived=0 AND b.IsActive=1 AND b.IsDeleted=0)
 THROW 52405,N''اختر العائلة والمسمى والدرجة من العلامة نفسها.'',1;
 IF @type<>1 AND NOT EXISTS(SELECT 1 FROM dbo.Branches b WITH(HOLDLOCK) WHERE b.ID=@branch AND b.BrandID=@Brand AND b.IsActive=1 AND b.IsDeleted=0)
 THROW 52406,N''الفرع غير متاح لهذه العلامة.'',1;
 IF @department IS NOT NULL AND @type<>1 AND NOT EXISTS(SELECT 1 FROM dbo.Departments WITH(HOLDLOCK) WHERE ID=@department AND BranchID=@branch AND IsDeleted=0 AND IsActive=1)
 THROW 52407,N''القسم غير متاح ضمن فرع الموظف.'',1;
 IF @station IS NOT NULL AND @type<>1 AND NOT EXISTS(SELECT 1 FROM dbo.JobTitles WITH(HOLDLOCK) WHERE ID=@station AND DepartmentID=@department AND IsActive=1 AND IsDeleted=0)
 THROW 52408,N''المحطة غير متاحة ضمن قسم الموظف.'',1;
 IF EXISTS(SELECT 1 FROM dbo.EmployeeCareer WHERE ID=@old AND GradeID=@Grade AND Started=@Started
 AND ISNULL(BranchID,0)=ISNULL(@branch,0) AND ISNULL(DepartmentID,0)=ISNULL(@department,0)
 AND ISNULL(StationID,0)=ISNULL(@station,0) AND ISNULL(ShiftID,0)=ISNULL(@shift,0)) RETURN;
 IF EXISTS(SELECT 1 FROM dbo.EmployeeCareer WHERE ID=@old AND GradeID<>@Grade AND Started>@Started)
 THROW 52409,N''تاريخ استلام الوظيفة الجديدة يسبق تاريخ الوظيفة الحالية.'',1;
 UPDATE dbo.EmployeeCareer SET IsCurrent=0 WHERE ID=@old;
 INSERT dbo.EmployeeCareer(EmployeeID,BrandID,FamilyID,JobID,GradeID,Started,BranchID,DepartmentID,StationID,ShiftID,Actor)
 VALUES(@Employee,@Brand,@Family,@Job,@Grade,@Started,@branch,@department,@station,@shift,@Actor);
END;');
COMMIT;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK;
 THROW;
END CATCH;
