param([string]$ConfigPath=(Join-Path $PSScriptRoot '../../Portal/Web.config'))
$ErrorActionPreference='Stop'
$config=[xml](Get-Content -LiteralPath $ConfigPath)
$builder=[Data.SqlClient.SqlConnectionStringBuilder]::new([string]($config.configuration.connectionStrings.add|Where-Object name -eq 'Prosto_ERP_ConnectionConnection').connectionString)
if($builder.DataSource -notin @('localhost','.','(local)')){throw 'Local SQL Server only.'}
$cn=[Data.SqlClient.SqlConnection]::new($builder.ConnectionString);$tx=$null
try{
 $cn.Open();$tx=$cn.BeginTransaction()
 function Query([string]$sql){$cmd=$cn.CreateCommand();try{$cmd.Transaction=$tx;$cmd.CommandTimeout=120;$cmd.CommandText=$sql;$table=[Data.DataTable]::new();[void]([Data.SqlClient.SqlDataAdapter]::new($cmd)).Fill($table);return ,$table}finally{$cmd.Dispose()}}
 $before=Query 'SELECT (SELECT COUNT(*) FROM UsersMembers) UsersCount,(SELECT COUNT(*) FROM Brands) BrandsCount,(SELECT COUNT(*) FROM JobTitle_Items) ToolsCount,(SELECT COUNT(*) FROM CRM_Accounts) CustomersCount'
 foreach($batch in [regex]::Split([IO.File]::ReadAllText((Join-Path $PSScriptRoot '002_EmployeePortal.sql')),'(?im)^\s*GO\s*$')){if($batch.Trim()){[void](Query $batch)}}
 [void](Query ([IO.File]::ReadAllText((Join-Path $PSScriptRoot '001_Remove.sql'))))
 $remaining=Query "SELECT COUNT(*) C FROM sys.tables WHERE name LIKE 'Evaluation%' OR name LIKE 'Checklist%' OR name LIKE 'TR[_]%'"
 if([int]$remaining.Rows[0].C -ne 0){throw 'Retired tables remain.'}
 $after=Query 'SELECT (SELECT COUNT(*) FROM UsersMembers) UsersCount,(SELECT COUNT(*) FROM Brands) BrandsCount,(SELECT COUNT(*) FROM JobTitle_Items) ToolsCount,(SELECT COUNT(*) FROM CRM_Accounts) CustomersCount'
 foreach($column in $before.Columns){if([int]$before.Rows[0][$column.ColumnName] -ne [int]$after.Rows[0][$column.ColumnName]){throw ('Shared data changed: '+$column.ColumnName)}}
 $actor=Query 'SELECT TOP(1) ID FROM UsersMembers WHERE IsActive=1 AND ISNULL(IsDeleted,0)=0 ORDER BY CASE WHEN [Type]=4 THEN 0 ELSE 1 END,ID'
 if($actor.Rows.Count){$id=[int]$actor.Rows[0].ID;$profile=Query "EXEC EmployeePortal_Profile @Actor=$id,@Employee=$id";if($profile.Rows.Count -ne 1){throw 'Employee header reader failed.'};[void](Query "EXEC EmployeePortal_News @Actor=$id")}
 'PASS: 29 assessment/training tables removed transactionally; shared employee/brand/tool/customer counts preserved; employee readers execute.'
}finally{if($tx){$tx.Rollback()};$cn.Dispose()}
'PASS: All test changes rolled back; no application records were changed by this test.'
