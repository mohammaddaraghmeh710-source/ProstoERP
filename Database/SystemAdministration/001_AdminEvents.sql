-- Additive. Run in the portal database before deploying the application.
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID(N'dbo.SystemAdminEvents',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.SystemAdminEvents(
    EventID bigint IDENTITY PRIMARY KEY,
    Entity varchar(48) NOT NULL,
    RecordID int NOT NULL,
    Operation varchar(16) NOT NULL,
    ActorID int NOT NULL,
    OccurredUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME()
 );
 CREATE INDEX IX_SystemAdminEvents_Entity ON dbo.SystemAdminEvents(Entity,EventID DESC)
 INCLUDE(RecordID,Operation,ActorID,OccurredUtc);
END;
COMMIT;
