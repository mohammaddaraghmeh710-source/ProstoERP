# Reassert canonical customer membership contracts after older feature migrations.
# Caller owns a verified backup and transaction. Existing installations opt in via Apply-AccountOrganization.
function Apply-CrmAccountOrganization([Data.SqlClient.SqlConnection]$Connection,[Data.SqlClient.SqlTransaction]$Transaction,[switch]$Enable) {
 $cmd=$Connection.CreateCommand();$cmd.Transaction=$Transaction;$cmd.CommandTimeout=120
 try {
  $cmd.CommandText="SELECT CASE WHEN OBJECT_ID('dbo.CRM_Account_Brands','U') IS NOT NULL THEN 1 ELSE 0 END"
  if(-not $Enable -and [int]$cmd.ExecuteScalar() -ne 1){return}
  $cmd.CommandText="DECLARE @Lock int;EXEC @Lock=sys.sp_getapplock @Resource=N'CRM_Write',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=15000;IF @Lock<0 THROW 51201,'CRM is busy.',1;"
  [void]$cmd.ExecuteNonQuery()
  $files=@('020_CRM_Account_Organization.sql')
  $cmd.CommandText="SELECT CASE WHEN OBJECT_ID('dbo.News','U') IS NOT NULL AND OBJECT_ID('dbo.Information_Page_Customers','U') IS NOT NULL AND OBJECT_ID('dbo.Circulars','U') IS NOT NULL THEN 1 ELSE 0 END";if([int]$cmd.ExecuteScalar() -eq 1){$files+='022_CRM_MultiBrand_Content.sql'}
  $cmd.CommandText="SELECT CASE WHEN OBJECT_ID('dbo.CK_Circular_TargetKind','C') IS NOT NULL THEN 1 ELSE 0 END"
  if([int]$cmd.ExecuteScalar() -eq 1){$files+='..\Circulars\007_RecipientAudiences.sql';$cmd.CommandText="SELECT CASE WHEN OBJECT_ID('dbo.Circular_Versions','U') IS NOT NULL AND OBJECT_ID('dbo.Circular_RestoreVersion','P') IS NOT NULL THEN 1 ELSE 0 END";if([int]$cmd.ExecuteScalar() -eq 1){$files+='..\Circulars\008_FileManagerStorage.sql'}}
  $cmd.CommandText="SELECT CASE WHEN OBJECT_ID('dbo.News_Published','V') IS NOT NULL THEN 1 ELSE 0 END"
  if([int]$cmd.ExecuteScalar() -eq 1){$files+='..\News\003_ScheduledPublishingAndHistory.sql'}
  $cmd.CommandText="SELECT CASE WHEN OBJECT_ID('dbo.FK_JobTitle_Items_MaintenanceAccount','F') IS NOT NULL THEN 1 ELSE 0 END"
  if([int]$cmd.ExecuteScalar() -eq 1){$files+='023_CRM_Maintenance_Accounts.sql';$files+='024_CRM_Activity_Paging.sql'}
  $cmd.CommandText="SELECT COUNT(*) FROM sys.extended_properties WHERE class=0 AND name=N'Prosto.PolicyExecutionRetired'"
  if([int]$cmd.ExecuteScalar() -gt 0){$files+='../PolicyExecution_Retirement/001_Remove.sql'}
  foreach($file in $files){foreach($batch in [regex]::Split([IO.File]::ReadAllText((Join-Path $PSScriptRoot $file)),'(?im)^\s*GO\s*$')){if($batch.Trim()){$cmd.CommandText=$batch;[void]$cmd.ExecuteNonQuery()}};Write-Output "$file applied"}
 }finally{$cmd.Dispose()}
}
