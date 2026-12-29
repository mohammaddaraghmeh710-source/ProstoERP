SET XACT_ABORT ON;
IF OBJECT_ID('dbo.SupportTypes','U') IS NULL
BEGIN
 CREATE TABLE dbo.SupportTypes(
  ID int IDENTITY PRIMARY KEY, BrandID int NOT NULL REFERENCES dbo.Brands(ID),
  NameAr nvarchar(200) NOT NULL, NameEn nvarchar(200) NOT NULL, SortOrder int NOT NULL CHECK(SortOrder>=0),
  Active bit NOT NULL, UNIQUE(BrandID,ID)
 );
 CREATE TABLE dbo.SupportTopics(
  ID int IDENTITY PRIMARY KEY, BrandID int NOT NULL, TypeID int NOT NULL,
  NameAr nvarchar(200) NOT NULL, NameEn nvarchar(200) NOT NULL, SortOrder int NOT NULL CHECK(SortOrder>=0),
  Active bit NOT NULL, FOREIGN KEY(BrandID,TypeID) REFERENCES dbo.SupportTypes(BrandID,ID), UNIQUE(BrandID,TypeID,ID)
 );
 CREATE TABLE dbo.SupportRequests(
  ID int IDENTITY PRIMARY KEY, BrandID int NOT NULL, TypeID int NOT NULL, TopicID int NOT NULL,
  BranchID int NULL REFERENCES dbo.Branches(ID), Customer bit NOT NULL, OwnerID int NOT NULL, Anonymous bit NOT NULL,
  Title nvarchar(300) NOT NULL, Details nvarchar(max) NOT NULL,
  Status tinyint NOT NULL DEFAULT 1 CHECK(Status IN(1,2,3)),
  CreatedUtc datetime2(0) NOT NULL DEFAULT SYSUTCDATETIME(),
  Operation uniqueidentifier NOT NULL, Revision rowversion NOT NULL,
  FOREIGN KEY(BrandID,TypeID,TopicID) REFERENCES dbo.SupportTopics(BrandID,TypeID,ID),
  UNIQUE(Customer,OwnerID,Operation)
 );
 CREATE INDEX IX_SupportRequests_Owner ON dbo.SupportRequests(Customer,OwnerID,ID DESC);
 CREATE INDEX IX_SupportRequests_Source ON dbo.SupportRequests(Customer,Status,ID DESC);
 CREATE TABLE dbo.SupportEvents(
  ID bigint IDENTITY PRIMARY KEY, RequestID int NOT NULL REFERENCES dbo.SupportRequests(ID),
  EventType tinyint NOT NULL CHECK(EventType IN(1,2,3,4,5)), ActorID int NOT NULL,
  ActorCustomer bit NOT NULL, Body nvarchar(max) NULL, CreatedUtc datetime2(0) NOT NULL DEFAULT SYSUTCDATETIME()
 );
 CREATE INDEX IX_SupportEvents_Request ON dbo.SupportEvents(RequestID,ID);
 CREATE TABLE dbo.SupportAttachments(
  ID int IDENTITY PRIMARY KEY, RequestID int NOT NULL REFERENCES dbo.SupportRequests(ID),
  StoragePath nvarchar(260) NOT NULL UNIQUE, OriginalName nvarchar(255) NOT NULL, SizeBytes int NOT NULL CHECK(SizeBytes BETWEEN 1 AND 10485760)
 );
 CREATE INDEX IX_SupportAttachments_Request ON dbo.SupportAttachments(RequestID,ID);
 CREATE TABLE dbo.SupportNotices(
  ID bigint IDENTITY PRIMARY KEY, RequestID int NOT NULL REFERENCES dbo.SupportRequests(ID),
  EventID bigint NOT NULL REFERENCES dbo.SupportEvents(ID), Customer bit NOT NULL, RecipientID int NOT NULL,
  Kind tinyint NOT NULL CHECK(Kind IN(1,2)), CreatedUtc datetime2(0) NOT NULL DEFAULT SYSUTCDATETIME(), ReadUtc datetime2(0) NULL,
  UNIQUE(EventID,Customer,RecipientID)
 );
 CREATE INDEX IX_SupportNotices_Recipient ON dbo.SupportNotices(Customer,RecipientID,ReadUtc,ID DESC);
 CREATE TABLE dbo.SupportCatalogEvents(
  ID bigint IDENTITY PRIMARY KEY, BrandID int NOT NULL, Kind char(1) NOT NULL CHECK(Kind IN('T','P')),
  ItemID int NOT NULL, ActorID int NOT NULL, Action varchar(10) NOT NULL, CreatedUtc datetime2(0) NOT NULL DEFAULT SYSUTCDATETIME()
 );
END;
GO
