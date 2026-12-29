SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF COL_LENGTH('dbo.UsersMembers','IsHR') IS NULL
 ALTER TABLE dbo.UsersMembers ADD IsHR bit NOT NULL CONSTRAINT DF_UsersMembers_IsHR DEFAULT(0) WITH VALUES;
IF OBJECT_ID('dbo.HR_Workflows') IS NULL
BEGIN
 CREATE TABLE dbo.HR_Workflows(
  ID int IDENTITY PRIMARY KEY, Kind varchar(8) NOT NULL CHECK(Kind IN('vacation','leave')),
  BrandID int NOT NULL REFERENCES dbo.Brands(ID), Name nvarchar(120) NOT NULL,
  Notes nvarchar(1000) NOT NULL DEFAULT(''), IsActive bit NOT NULL,
  RulesJson nvarchar(max) NOT NULL, Version int NOT NULL DEFAULT(1),
  AddedUser int NOT NULL REFERENCES dbo.UsersMembers(ID), AddedUtc datetime2 NOT NULL DEFAULT(SYSUTCDATETIME()),
  ModifiedUser int NOT NULL REFERENCES dbo.UsersMembers(ID), ModifiedUtc datetime2 NOT NULL DEFAULT(SYSUTCDATETIME())
 );
 CREATE TABLE dbo.HR_Workflow_Branches(WorkflowID int NOT NULL REFERENCES dbo.HR_Workflows(ID),BranchID int NOT NULL REFERENCES dbo.Branches(ID),PRIMARY KEY(WorkflowID,BranchID));
 CREATE TABLE dbo.HR_Workflow_Types(ID int IDENTITY PRIMARY KEY,WorkflowID int NOT NULL REFERENCES dbo.HR_Workflows(ID),
  VacationTypeID int NULL REFERENCES dbo.HR_Vacations_Types(ID),LeaveTypeID int NULL REFERENCES dbo.HR_Leaves_Types(ID),
  CHECK((VacationTypeID IS NOT NULL AND LeaveTypeID IS NULL) OR (LeaveTypeID IS NOT NULL AND VacationTypeID IS NULL)));
 CREATE UNIQUE INDEX UX_HR_Workflow_Vacation ON dbo.HR_Workflow_Types(WorkflowID,VacationTypeID) WHERE VacationTypeID IS NOT NULL;
 CREATE UNIQUE INDEX UX_HR_Workflow_Leave ON dbo.HR_Workflow_Types(WorkflowID,LeaveTypeID) WHERE LeaveTypeID IS NOT NULL;
 CREATE TABLE dbo.HR_Workflow_Audit(ID bigint IDENTITY PRIMARY KEY,WorkflowID int NOT NULL REFERENCES dbo.HR_Workflows(ID),ActorID int NOT NULL REFERENCES dbo.UsersMembers(ID),OccurredUtc datetime2 NOT NULL DEFAULT(SYSUTCDATETIME()),BeforeJson nvarchar(max) NULL,AfterJson nvarchar(max) NOT NULL);
 CREATE TABLE dbo.HR_EmployeeFlag_Audit(ID bigint IDENTITY PRIMARY KEY,EmployeeID int NOT NULL REFERENCES dbo.UsersMembers(ID),ActorID int NOT NULL REFERENCES dbo.UsersMembers(ID),OldValue bit NOT NULL,NewValue bit NOT NULL,OccurredUtc datetime2 NOT NULL DEFAULT(SYSUTCDATETIME()));
END;
COMMIT;
