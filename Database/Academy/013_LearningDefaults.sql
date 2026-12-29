SET XACT_ABORT ON;
IF OBJECT_ID('dbo.LearningDefaults','U') IS NULL
 CREATE TABLE dbo.LearningDefaults(BrandID int PRIMARY KEY REFERENCES dbo.Brands(ID), Revision int NOT NULL, Body nvarchar(max) NOT NULL CHECK(ISJSON(Body)=1), Actor int NOT NULL, Updated datetime2 DEFAULT SYSUTCDATETIME());