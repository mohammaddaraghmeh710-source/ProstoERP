param([switch]$Test)
$ErrorActionPreference='Stop'
$config=[xml](Get-Content (Join-Path $PSScriptRoot '../../Portal/Web.config'))
$builder=[Data.SqlClient.SqlConnectionStringBuilder]::new(($config.configuration.connectionStrings.add|Where-Object name -eq 'Prosto_ERP_ConnectionConnection').connectionString)
if($builder.DataSource -notin @('localhost','.','(local)')){throw 'Local SQL Server required.'}
$cn=[Data.SqlClient.SqlConnection]::new($builder.ConnectionString);$tx=$null
function Execute([string]$sql){$cmd=$cn.CreateCommand();try{$cmd.Transaction=$tx;$cmd.CommandTimeout=90;$cmd.CommandText=$sql;[void]$cmd.ExecuteNonQuery()}finally{$cmd.Dispose()}}
try{
 $cn.Open();$tx=$cn.BeginTransaction()
 $names=@('CRM_Maintenance_Options','CRM_Require_Tool_Maintenance','CRM_Save_Accounts');$applied=0
 foreach($batch in [regex]::Split([IO.File]::ReadAllText((Join-Path $PSScriptRoot '023_CRM_Maintenance_Accounts.sql')),'(?im)^\s*GO\s*$')){
  if($batch -match '(?i)CREATE OR ALTER PROCEDURE dbo\.(\w+)' -and $names -contains $Matches[1]){Execute $batch;$applied++}
 }
 if($applied -ne 3){throw 'Expected three reviewed procedures.'}
 if($Test){
  Execute @'
DECLARE @Actor int=(SELECT TOP(1) ID FROM dbo.UsersMembers WHERE Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0 ORDER BY ID),@Brand int,@Job int;
SELECT TOP(1) @Brand=b.BrandID,@Job=j.ID FROM dbo.JobTitles j JOIN dbo.Departments d ON d.ID=j.DepartmentID JOIN dbo.Branches b ON b.ID=d.BranchID JOIN dbo.Brands br ON br.ID=b.BrandID WHERE br.IsActive=1 AND ISNULL(br.IsDeleted,0)=0;
IF @Actor IS NULL OR @Job IS NULL THROW 51999,'Active administrator and tool organization required for fixture.',1;
DECLARE @MaintenanceType int=(SELECT ID FROM dbo.CRM_Account_Types WHERE System_Code='MAINTENANCE'),@OtherType int=(SELECT TOP(1) ID FROM dbo.CRM_Account_Types WHERE ISNULL(System_Code,'')<>'MAINTENANCE' AND Is_Deleted=0);
IF @MaintenanceType IS NULL OR @OtherType IS NULL THROW 51999,'Maintenance and ordinary types required.',1;
DECLARE @Name nvarchar(200)=N'Maintenance selection fixture '+CONVERT(nvarchar(36),NEWID()),@Maintenance int,@Other int;
INSERT dbo.CRM_Accounts(Name_AR,Account_Type_ID,Brand_ID,AddedUser,Is_Active,Is_Deleted) VALUES(@Name,@MaintenanceType,@Brand,@Actor,1,0);SET @Maintenance=SCOPE_IDENTITY();
INSERT dbo.CRM_Account_Brands(Account_ID,Brand_ID,AddedUser) VALUES(@Maintenance,@Brand,@Actor);
INSERT dbo.CRM_Accounts(Name_AR,Account_Type_ID,Brand_ID,AddedUser,Is_Active,Is_Deleted) VALUES(@Name+N' ordinary',@OtherType,@Brand,@Actor,1,0);SET @Other=SCOPE_IDENTITY();
INSERT dbo.CRM_Account_Brands(Account_ID,Brand_ID,AddedUser) VALUES(@Other,@Brand,@Actor);
DECLARE @Options table(ID int,Name_AR nvarchar(200),Name_EN nvarchar(200),Is_Available bit,Brand_IDs varchar(max));
INSERT @Options EXEC dbo.CRM_Maintenance_Options @Actor,1;
IF NOT EXISTS(SELECT 1 FROM @Options WHERE ID=@Maintenance) OR EXISTS(SELECT 1 FROM @Options o JOIN dbo.CRM_Accounts a ON a.ID=o.ID JOIN dbo.CRM_Account_Types t ON t.ID=a.Account_Type_ID WHERE ISNULL(t.System_Code,'')<>'MAINTENANCE') THROW 51999,'Options type scope failed.',1;
EXEC dbo.CRM_Require_Tool_Maintenance @Actor,@Maintenance,@Job,NULL;
BEGIN TRY EXEC dbo.CRM_Require_Tool_Maintenance @Actor,@Other,@Job,NULL;THROW 51999,'Ordinary customer accepted.',1;END TRY BEGIN CATCH IF ERROR_NUMBER()<>51201 THROW;END CATCH;
DELETE dbo.CRM_Account_Brands WHERE Account_ID=@Maintenance;
BEGIN TRY EXEC dbo.CRM_Require_Tool_Maintenance @Actor,@Maintenance,@Job,NULL;THROW 51999,'Unassigned brand accepted.',1;END TRY BEGIN CATCH IF ERROR_NUMBER()<>51201 THROW;END CATCH;
'@
  $tx.Rollback();'PASS: maintenance-type options, valid brand acceptance, ordinary-type rejection and unassigned-brand rejection. Synthetic rows rolled back.'
 }else{$tx.Commit();'Maintenance-type selection and server validation applied.'}
 $tx=$null
}catch{if($tx -and $tx.Connection){$tx.Rollback()};throw}finally{$cn.Dispose()}
