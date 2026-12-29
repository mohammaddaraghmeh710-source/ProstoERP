SET XACT_ABORT ON;
BEGIN TRAN;
IF OBJECT_ID('dbo.LearningEnrollments','U') IS NULL
BEGIN
 CREATE TABLE dbo.LearningEnrollments(
   ID uniqueidentifier NOT NULL PRIMARY KEY,
   EmployeeID int NOT NULL REFERENCES dbo.UsersMembers(ID),
   BrandID int NOT NULL REFERENCES dbo.Brands(ID),
   PathID uniqueidentifier NOT NULL,
   Revision int NOT NULL,
   JobID int NULL, GradeID int NULL,
   AssignedBy int NOT NULL, AssignedUtc datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
   ClosedBy int NULL, ClosedUtc datetime2 NULL,
   Version int NOT NULL DEFAULT 1, Progress nvarchar(max) NOT NULL,
   Phase varchar(10) NOT NULL DEFAULT 'new', AssessorType int NULL,
   UpdatedUtc datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
   CONSTRAINT FK_LearningEnrollmentRelease FOREIGN KEY(PathID,Revision) REFERENCES dbo.LearningReleases(PathID,Revision)
 );
 CREATE UNIQUE INDEX UX_LearningEnrollmentActive ON dbo.LearningEnrollments(EmployeeID) WHERE ClosedUtc IS NULL;
 CREATE INDEX IX_LearningEvaluation ON dbo.LearningEnrollments(AssessorType,BrandID) WHERE ClosedUtc IS NULL;
END;
IF OBJECT_ID('dbo.LearningActivity','U') IS NULL
BEGIN
 CREATE TABLE dbo.LearningActivity(
   ID bigint IDENTITY PRIMARY KEY, EnrollmentID uniqueidentifier NOT NULL REFERENCES dbo.LearningEnrollments(ID),
   Actor int NOT NULL, ActionName varchar(18) NOT NULL, Details nvarchar(max) NOT NULL,
   CreatedUtc datetime2 NOT NULL DEFAULT SYSUTCDATETIME()
 );
 CREATE INDEX IX_LearningActivity ON dbo.LearningActivity(EnrollmentID,ID);
END;
COMMIT;
