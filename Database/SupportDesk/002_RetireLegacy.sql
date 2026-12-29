-- Irreversible cutover. Run after deploying and verifying the new SupportDesk.
SET XACT_ABORT ON;
IF @@TRANCOUNT=0 THROW 51531,'Run the support cutover in a transaction.',1;
IF OBJECT_ID('dbo.SupportRequests','U') IS NULL OR OBJECT_ID('dbo.SupportNotices','U') IS NULL
 THROW 51531,'Install the new support schema before retiring old feedback.',1;

DECLARE @Tables TABLE(ID int PRIMARY KEY, Name sysname NOT NULL);
INSERT @Tables
 SELECT object_id,name FROM sys.tables WHERE schema_id=SCHEMA_ID('dbo')
 AND (name LIKE 'Employee[_]Feedback[_]%' OR name LIKE 'Customer[_]Feedback[_]%'
 OR name IN('Customer_Portal_Feedback','CustomerApi_FeedbackOperations','MobileApi_FeedbackEvents'));
DECLARE @Modules TABLE(ID int PRIMARY KEY, Name sysname NOT NULL, Kind varchar(12) NOT NULL);
INSERT @Modules
 SELECT object_id,name,CASE WHEN type='P' THEN 'PROCEDURE' WHEN type='V' THEN 'VIEW' ELSE 'FUNCTION' END
 FROM sys.objects WHERE schema_id=SCHEMA_ID('dbo') AND type IN('P','V','FN','IF','TF')
 AND (name LIKE 'Employee[_]Feedback[_]%' OR name LIKE 'Customer[_]Feedback%'
 OR name LIKE 'Feedback[_]%' OR name LIKE 'MobileApi[_]Feedback%' OR name LIKE 'CustomerApi[_]Feedback%'
 OR name LIKE 'Select[_]Employee[_]Feedback[_]%' OR name LIKE 'Delete[_]Employee[_]Feedback[_]%'
 OR name LIKE 'Save[_]Employee[_]Feedback[_]%' OR name LIKE 'Update[_]Employee[_]Feedback[_]%'
 OR name IN('Customer_SubmitFeedback','Insert_Employee_Feedback_Request','Insert_Customer_Feedback_Request','Select_Customer_Feedback_Options'));

IF EXISTS(SELECT 1 FROM sys.foreign_keys f JOIN @Tables t ON t.ID=f.referenced_object_id
 WHERE NOT EXISTS(SELECT 1 FROM @Tables p WHERE p.ID=f.parent_object_id))
 THROW 51531,'A shared table still references the retired feedback schema.',1;
IF EXISTS(SELECT 1 FROM sys.sql_expression_dependencies d JOIN sys.objects o ON o.object_id=d.referencing_id
 WHERE o.type IN('P','V','FN','IF','TF','TR') AND NOT EXISTS(SELECT 1 FROM @Modules m WHERE m.ID=o.object_id)
 AND (EXISTS(SELECT 1 FROM @Tables t WHERE t.ID=d.referenced_id) OR EXISTS(SELECT 1 FROM @Modules m WHERE m.ID=d.referenced_id)))
 THROW 51531,'A shared SQL module still references the retired feedback schema.',1;

DECLARE @ID int,@Name sysname,@Kind varchar(12),@DDL nvarchar(400);
WHILE EXISTS(SELECT 1 FROM @Modules)
BEGIN
 SELECT TOP(1) @ID=ID,@Name=Name,@Kind=Kind FROM @Modules ORDER BY CASE Kind WHEN 'PROCEDURE' THEN 1 WHEN 'VIEW' THEN 2 ELSE 3 END,ID;
 SET @DDL='DROP '+@Kind+' dbo.'+QUOTENAME(@Name);
 EXEC sys.sp_executesql @DDL;
 DELETE @Modules WHERE ID=@ID;
END;
WHILE EXISTS(SELECT 1 FROM @Tables)
BEGIN
 SET @ID=NULL;
 SELECT TOP(1) @ID=t.ID,@Name=t.Name FROM @Tables t
 WHERE NOT EXISTS(SELECT 1 FROM sys.foreign_keys f WHERE f.referenced_object_id=t.ID AND f.parent_object_id<>t.ID);
 IF @ID IS NULL THROW 51531,'A cycle prevents retiring old feedback tables safely.',1;
 SET @DDL='DROP TABLE dbo.'+QUOTENAME(@Name);
 EXEC sys.sp_executesql @DDL;
 DELETE @Tables WHERE ID=@ID;
END;
IF OBJECT_ID('dbo.Customer_Portal_Activity','U') IS NOT NULL
 DELETE dbo.Customer_Portal_Activity WHERE Action='feedback';
GO
