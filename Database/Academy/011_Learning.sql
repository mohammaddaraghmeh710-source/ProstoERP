SET XACT_ABORT ON;
BEGIN TRAN;
IF OBJECT_ID('dbo.LearningLevels','U') IS NULL
 CREATE TABLE dbo.LearningLevels(BrandID int PRIMARY KEY REFERENCES dbo.Brands(ID),Revision int NOT NULL,Body nvarchar(max) NOT NULL,Actor int NOT NULL,Updated datetime2 NOT NULL DEFAULT SYSUTCDATETIME());
IF OBJECT_ID('dbo.LearningPaths','U') IS NULL
BEGIN
 CREATE TABLE dbo.LearningPaths(ID uniqueidentifier PRIMARY KEY,BrandID int NOT NULL REFERENCES dbo.Brands(ID),Revision int NOT NULL,Published int NULL,Paused bit NOT NULL DEFAULT 0,TitleAr nvarchar(200) NOT NULL,TitleEn nvarchar(200) NOT NULL,Position int NOT NULL,Body nvarchar(max) NOT NULL,Actor int NOT NULL,Updated datetime2 NOT NULL DEFAULT SYSUTCDATETIME());
 CREATE INDEX IX_LearningPaths ON dbo.LearningPaths(BrandID,Position);
END;
IF OBJECT_ID('dbo.LearningReleases','U') IS NULL
 CREATE TABLE dbo.LearningReleases(PathID uniqueidentifier NOT NULL REFERENCES dbo.LearningPaths(ID),Revision int NOT NULL,Body nvarchar(max) NOT NULL,Levels nvarchar(max) NOT NULL,Actor int NOT NULL,Created datetime2 DEFAULT SYSUTCDATETIME(),PRIMARY KEY(PathID,Revision));
IF OBJECT_ID('dbo.LearningAssets','U') IS NULL
 CREATE TABLE dbo.LearningAssets(ID uniqueidentifier PRIMARY KEY,RelativePath varchar(150) NOT NULL UNIQUE,OriginalName nvarchar(255) NOT NULL,Mime varchar(150) NOT NULL,Actor int NOT NULL,Created datetime2 DEFAULT SYSUTCDATETIME());
COMMIT;
