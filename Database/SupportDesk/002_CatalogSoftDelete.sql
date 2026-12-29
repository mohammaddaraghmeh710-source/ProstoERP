-- Apply before the admin UI update. Existing catalog rows remain available.
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF COL_LENGTH(N'dbo.SupportTypes',N'IsDeleted') IS NULL
 ALTER TABLE dbo.SupportTypes ADD IsDeleted bit NOT NULL CONSTRAINT DF_SupportTypes_IsDeleted DEFAULT(0) WITH VALUES;
IF COL_LENGTH(N'dbo.SupportTopics',N'IsDeleted') IS NULL
 ALTER TABLE dbo.SupportTopics ADD IsDeleted bit NOT NULL CONSTRAINT DF_SupportTopics_IsDeleted DEFAULT(0) WITH VALUES;
COMMIT;
