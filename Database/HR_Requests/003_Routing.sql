SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID('dbo.HR_Request_Routing','U') IS NULL
BEGIN
 CREATE TABLE dbo.HR_Request_Routing(
  RequestID int NOT NULL, StepNo int NOT NULL,
  Outcome varchar(8) NOT NULL CHECK(Outcome IN ('skipped','waiting')),
  Reason nvarchar(300) NOT NULL,
  OccurredUtc datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
  ResolvedUtc datetime2 NULL, ResolvedBy int NULL REFERENCES dbo.UsersMembers(ID),
  PRIMARY KEY(RequestID,StepNo),
  FOREIGN KEY(RequestID,StepNo) REFERENCES dbo.HR_Request_Steps(RequestID,StepNo));
 CREATE INDEX IX_HR_Routing_Waiting ON dbo.HR_Request_Routing(Outcome,ResolvedUtc,OccurredUtc);
 -- Older HR assignments may only contain the applicant. Keep them pending for an independent approver.
 INSERT dbo.HR_Request_Routing(RequestID,StepNo,Outcome,Reason)
 SELECT r.ID,r.CurrentStep,'waiting',N'يلزم اعتماد موظف موارد بشرية آخر غير مقدم الطلب.'
 FROM dbo.HR_Requests r JOIN dbo.HR_Request_Steps s ON s.RequestID=r.ID AND s.StepNo=r.CurrentStep
 WHERE r.Status='pending' AND s.TargetKind='hr' AND NOT EXISTS
 (SELECT 1 FROM dbo.HR_Request_Recipients p JOIN dbo.UsersMembers u ON u.ID=p.UserID
 WHERE p.RequestID=r.ID AND p.StepNo=r.CurrentStep AND p.UserID<>r.ApplicantID AND u.IsHR=1
 AND u.Brand_ID=r.BrandID AND u.IsActive=1 AND ISNULL(u.IsDeleted,0)=0 AND u.Type<>7);
END;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.HR_Requests') AND name='IX_HR_ApprovedAbsences')
 CREATE INDEX IX_HR_ApprovedAbsences ON dbo.HR_Requests(ApplicantID,EndsAt,StartsAt) INCLUDE (Kind) WHERE Status='approved';
COMMIT TRANSACTION;
