-- Local sample only. Adds a completed first stage in a closed assignment for demo 46.
-- Reuses the existing explicitly synthetic path, never overwrites the current assignment.
SET XACT_ABORT ON;
BEGIN TRAN;
DECLARE @history uniqueidentifier='c751b5be-381b-48c1-a8a3-548fe31366b5',
 @path uniqueidentifier='8595d70e-c784-45ba-a5d0-bd430494310a',@source uniqueidentifier,
 @assigned datetime2,@person int,@admin int,@rev int;
SELECT @source=e.ID,@assigned=DATEADD(day,-8,e.AssignedUtc),@person=e.EmployeeID,@admin=e.AssignedBy,@rev=e.Revision
FROM dbo.LearningEnrollments e WITH(UPDLOCK,HOLDLOCK)
JOIN dbo.UsersMembers u ON u.ID=e.EmployeeID
JOIN dbo.LearningPaths p ON p.ID=e.PathID
WHERE e.PathID=@path AND e.BrandID=29 AND e.ClosedUtc IS NULL AND e.Phase='done'
 AND u.Employee_Number=46 AND u.Brand_ID=29 AND p.TitleEn='Academy Demo 46'
 AND JSON_VALUE(e.Progress,'$.demo')='true';
IF @source IS NULL THROW 50146,'Expected the local synthetic course for employee 46',1;
IF NOT EXISTS(SELECT 1 FROM dbo.LearningEnrollments WITH(UPDLOCK,HOLDLOCK) WHERE ID=@history)
BEGIN
 DECLARE @epoch bigint=DATEDIFF_BIG(second,'19700101',@assigned);
 DECLARE @progress nvarchar(max)=N'{"demo":true,"phase":"pre","s":1,"m":0,"start":0,"level":0,"passed":[0],"pos":{"0-0":7,"0-1":7},"pct":{"0-0":100,"0-1":100},"attempt":0,"extra":0,"retry":0,"views":{"0-0":{"duration":7,"sessions":2,"seconds":9,"first":0,"last":0},"0-1":{"duration":7,"sessions":1,"seconds":7,"first":0,"last":0}}}';
 SET @progress=JSON_MODIFY(JSON_MODIFY(@progress,'$.views."0-0".first',@epoch+311),'$.views."0-0".last',@epoch+360);
 SET @progress=JSON_MODIFY(JSON_MODIFY(@progress,'$.views."0-1".first',@epoch+593),'$.views."0-1".last',@epoch+600);
 INSERT dbo.LearningEnrollments(ID,EmployeeID,BrandID,PathID,Revision,JobID,GradeID,AssignedBy,AssignedUtc,ClosedBy,ClosedUtc,Progress,Phase,UpdatedUtc)
 SELECT @history,@person,29,@path,@rev,JobID,GradeID,@admin,@assigned,@admin,DATEADD(day,6,@assigned),@progress,'pre',DATEADD(minute,15,DATEADD(day,2,@assigned)) FROM dbo.LearningEnrollments WHERE ID=@source;
 DECLARE @seed TABLE (n int,actor int,actionName varchar(18),body nvarchar(max),offsetSeconds int);
 INSERT @seed
 SELECT n,Actor,ActionName,Details,CASE n WHEN 1 THEN 300 WHEN 2 THEN 360 WHEN 3 THEN 420 WHEN 4 THEN 540 WHEN 5 THEN 600 WHEN 6 THEN 660 WHEN 7 THEN 900 WHEN 8 THEN 173700 END
 FROM (SELECT ROW_NUMBER() OVER(ORDER BY ID) n,Actor,ActionName,Details FROM dbo.LearningActivity WHERE EnrollmentID=@source AND JSON_VALUE(Details,'$.demo')='true') a
 WHERE n<=8;
 IF (SELECT COUNT(*) FROM @seed)<>8 OR NOT EXISTS(SELECT 1 FROM @seed WHERE n=8 AND actionName='evaluate' AND JSON_VALUE(body,'$.decision.pass')='true') THROW 50146,'Missing demo history',1;
 INSERT dbo.LearningActivity(EnrollmentID,Actor,ActionName,Details,CreatedUtc)
 SELECT @history,actor,op,detail,DATEADD(second,sec,@assigned) FROM (
 SELECT actor,actionName op,CASE WHEN actionName='submit' THEN JSON_MODIFY(body,'$.exam.deadline',@epoch+offsetSeconds-40+CASE WHEN n=1 THEN 1800 ELSE 900 END)
 WHEN actionName='evaluate' THEN JSON_MODIFY(JSON_MODIFY(body,'$.note',N'ملاحظة تجريبية على الفحص العملي'), '$.notes',JSON_QUERY(N'["تطبيق الخطوات بالترتيب الصحيح"]')) ELSE body END detail,offsetSeconds sec FROM @seed
 UNION ALL
 SELECT @person,'begin',JSON_MODIFY(JSON_MODIFY(N'{"demo":true,"stage":0,"material":0}','$.kind',JSON_VALUE(body,'$.result.kind')),'$.material',CAST(JSON_VALUE(body,'$.material') AS int)),offsetSeconds-40 FROM @seed WHERE actionName='submit'
 ) z ORDER BY sec;
END;
COMMIT;
SELECT Phase,CASE WHEN ClosedUtc IS NULL THEN 'active' ELSE 'history' END Kind,COUNT(a.ID) Events FROM dbo.LearningEnrollments e LEFT JOIN dbo.LearningActivity a ON e.ID=a.EnrollmentID WHERE e.ID IN(@history,@source) GROUP BY e.ID,Phase,ClosedUtc;
