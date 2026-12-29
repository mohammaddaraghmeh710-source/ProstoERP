SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID('dbo.HR_BrandHolidays','U') IS NULL
    CREATE TABLE dbo.HR_BrandHolidays(BrandID int NOT NULL REFERENCES dbo.Brands(ID), HolidayDate date NOT NULL, PRIMARY KEY(BrandID,HolidayDate));

IF COL_LENGTH('dbo.HR_Vacations_Types','BrandID') IS NULL
BEGIN
    ALTER TABLE dbo.HR_Vacations_Types ADD
        BrandID int NULL REFERENCES dbo.Brands(ID),
        BalanceKind varchar(16) NOT NULL DEFAULT 'default' CHECK (BalanceKind IN ('default','annual','sick','independent','none')),
        MaxPastDays int NULL CHECK (MaxPastDays > 0),
        MinAdvanceDays int NOT NULL DEFAULT 0 CHECK (MinAdvanceDays >= 0),
        RequireAttachment bit NOT NULL DEFAULT 0,
        AlternateMode varchar(12) NOT NULL DEFAULT 'optional' CHECK (AlternateMode IN ('optional','required','hidden')),
        IncludeHolidays bit NOT NULL DEFAULT 1,
        AllowCancellation bit NOT NULL DEFAULT 0;
    EXEC(N'UPDATE t SET BrandID=s.BrandID FROM dbo.HR_Vacations_Types t JOIN
       (SELECT m.VacationTypeID TypeID, MIN(w.BrandID) BrandID FROM dbo.HR_Workflow_Types m
        JOIN dbo.HR_Workflows w ON w.ID=m.WorkflowID GROUP BY m.VacationTypeID HAVING COUNT(DISTINCT w.BrandID)=1) s ON s.TypeID=t.ID');
END;

IF COL_LENGTH('dbo.HR_Leaves_Types','BrandID') IS NULL
BEGIN
    ALTER TABLE dbo.HR_Leaves_Types ADD
        BrandID int NULL REFERENCES dbo.Brands(ID),
        BalanceKind varchar(16) NOT NULL DEFAULT 'default' CHECK (BalanceKind IN ('default','annual','sick','independent','none')),
        MaxPastDays int NULL CHECK (MaxPastDays > 0),
        MinAdvanceDays int NOT NULL DEFAULT 0 CHECK (MinAdvanceDays >= 0),
        RequireAttachment bit NOT NULL DEFAULT 0,
        AlternateMode varchar(12) NOT NULL DEFAULT 'optional' CHECK (AlternateMode IN ('optional','required','hidden')),
        IncludeHolidays bit NOT NULL DEFAULT 1,
        AllowCancellation bit NOT NULL DEFAULT 0;
    EXEC(N'UPDATE t SET BrandID=s.BrandID FROM dbo.HR_Leaves_Types t JOIN
       (SELECT m.LeaveTypeID TypeID, MIN(w.BrandID) BrandID FROM dbo.HR_Workflow_Types m
        JOIN dbo.HR_Workflows w ON w.ID=m.WorkflowID GROUP BY m.LeaveTypeID HAVING COUNT(DISTINCT w.BrandID)=1) s ON s.TypeID=t.ID');
END;
COMMIT;
