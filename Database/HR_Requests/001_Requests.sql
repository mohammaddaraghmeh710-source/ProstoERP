SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF COL_LENGTH('dbo.HR_Vacations_Types','AllowPastDate') IS NULL
 ALTER TABLE dbo.HR_Vacations_Types ADD AllowPastDate bit NOT NULL CONSTRAINT DF_HRVacation_Past DEFAULT(0) WITH VALUES,AllowInsufficientBalance bit NOT NULL CONSTRAINT DF_HRVacation_Balance DEFAULT(0) WITH VALUES;
IF COL_LENGTH('dbo.HR_Leaves_Types','AllowPastDate') IS NULL
 ALTER TABLE dbo.HR_Leaves_Types ADD AllowPastDate bit NOT NULL CONSTRAINT DF_HRLeave_Past DEFAULT(0) WITH VALUES,AllowInsufficientBalance bit NOT NULL CONSTRAINT DF_HRLeave_Balance DEFAULT(0) WITH VALUES;
IF OBJECT_ID('dbo.HR_Requests') IS NULL
BEGIN
 CREATE TABLE dbo.HR_Requests(
 ID int IDENTITY PRIMARY KEY,Kind varchar(8) NOT NULL CHECK(Kind IN('vacation','leave')),
 ApplicantID int NOT NULL REFERENCES dbo.UsersMembers(ID),ApplicantName nvarchar(300) NOT NULL,
 BrandID int NOT NULL REFERENCES dbo.Brands(ID),BranchID int NOT NULL REFERENCES dbo.Branches(ID),ShiftID int NULL,
 VacationTypeID int NULL REFERENCES dbo.HR_Vacations_Types(ID),LeaveTypeID int NULL REFERENCES dbo.HR_Leaves_Types(ID),TypeName nvarchar(200) NOT NULL,
 WorkflowID int NOT NULL REFERENCES dbo.HR_Workflows(ID),WorkflowVersion int NOT NULL,RulesSnapshot nvarchar(max) NOT NULL,
 StartsAt datetime2 NOT NULL,EndsAt datetime2 NOT NULL,Duration decimal(12,4) NOT NULL CHECK(Duration>0),BalanceSnapshot decimal(12,4) NOT NULL,
 AllowPastSnapshot bit NOT NULL,AllowInsufficientSnapshot bit NOT NULL,
 AlternateID int NULL REFERENCES dbo.UsersMembers(ID),Reason nvarchar(2000) NOT NULL,Notes nvarchar(2000) NOT NULL,Phone nvarchar(30) NOT NULL,
 Status varchar(8) NOT NULL CHECK(Status IN('pending','approved','rejected')),CurrentStep int NOT NULL,Version int NOT NULL DEFAULT(1),
 SubmissionKey uniqueidentifier NOT NULL,PayloadHash char(64) NOT NULL,CreatedUtc datetime2 NOT NULL DEFAULT(SYSUTCDATETIME()),ClosedUtc datetime2 NULL,
 UNIQUE(ApplicantID,SubmissionKey),CHECK(EndsAt>=StartsAt),
 CHECK((Kind='vacation' AND VacationTypeID IS NOT NULL AND LeaveTypeID IS NULL) OR (Kind='leave' AND VacationTypeID IS NULL AND LeaveTypeID IS NOT NULL)));
 CREATE TABLE dbo.HR_Request_Steps(RequestID int NOT NULL REFERENCES dbo.HR_Requests(ID),StepNo int NOT NULL,TargetKind varchar(8) NOT NULL CHECK(TargetKind IN('role','employee','hr')),TargetID int NULL,PRIMARY KEY(RequestID,StepNo));
 CREATE TABLE dbo.HR_Request_Recipients(RequestID int NOT NULL,StepNo int NOT NULL,UserID int NOT NULL REFERENCES dbo.UsersMembers(ID),NameSnapshot nvarchar(300) NOT NULL,PRIMARY KEY(RequestID,StepNo,UserID),FOREIGN KEY(RequestID,StepNo) REFERENCES dbo.HR_Request_Steps(RequestID,StepNo));
 CREATE TABLE dbo.HR_Request_Actions(ID bigint IDENTITY PRIMARY KEY,RequestID int NOT NULL,StepNo int NOT NULL,ActorID int NOT NULL REFERENCES dbo.UsersMembers(ID),Decision varchar(8) NOT NULL CHECK(Decision IN('approved','rejected')),Comment nvarchar(2000) NOT NULL,ActionUtc datetime2 NOT NULL DEFAULT(SYSUTCDATETIME()),UNIQUE(RequestID,StepNo),FOREIGN KEY(RequestID,StepNo) REFERENCES dbo.HR_Request_Steps(RequestID,StepNo));
 CREATE TABLE dbo.HR_Request_Files(ID int IDENTITY PRIMARY KEY,RequestID int NOT NULL REFERENCES dbo.HR_Requests(ID),OriginalName nvarchar(200) NOT NULL,StoredName varchar(80) NOT NULL UNIQUE,Mime varchar(40) NOT NULL,ByteLength int NOT NULL,Hash char(64) NOT NULL);
 CREATE TABLE dbo.HR_Request_Notices(ID bigint IDENTITY PRIMARY KEY,RequestID int NOT NULL REFERENCES dbo.HR_Requests(ID),ToUserID int NOT NULL REFERENCES dbo.UsersMembers(ID),Event varchar(12) NOT NULL CHECK(Event IN('action','approved','rejected')),Version int NOT NULL,CreatedUtc datetime2 NOT NULL DEFAULT(SYSUTCDATETIME()),ReadUtc datetime2 NULL,UNIQUE(RequestID,ToUserID,Event,Version));
 CREATE INDEX IX_HR_Requests_Applicant ON dbo.HR_Requests(ApplicantID,Kind,ID DESC);
 CREATE INDEX IX_HR_Request_Recipients_User ON dbo.HR_Request_Recipients(UserID,RequestID,StepNo);
 CREATE INDEX IX_HR_Request_Notices_User ON dbo.HR_Request_Notices(ToUserID,ReadUtc,ID DESC);
END;
COMMIT;
