SET XACT_ABORT ON;
IF OBJECT_ID('dbo.LearningEvidence','U') IS NULL
 CREATE TABLE dbo.LearningEvidence(
 ID uniqueidentifier NOT NULL PRIMARY KEY,
 EnrollmentID uniqueidentifier NOT NULL REFERENCES dbo.LearningEnrollments(ID),
 Actor int NOT NULL, CreatedUtc datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
 Mime varchar(10) NOT NULL CHECK (Mime IN ('image/jpeg','image/png')),
 Photo varbinary(max) NOT NULL CHECK(DATALENGTH(Photo) BETWEEN 12 AND 4194304)
 );
