param([ValidateSet('009_PortalFlow.sql','010_NoticePolicy.sql')][string]$Migration='009_PortalFlow.sql')
$ErrorActionPreference='Stop'
$config=[xml](Get-Content (Join-Path $PSScriptRoot '../../Portal/Web.config'))
$builder=[Data.SqlClient.SqlConnectionStringBuilder]::new(($config.configuration.connectionStrings.add|Where-Object name -eq 'Prosto_ERP_ConnectionConnection').connectionString)
if($builder.DataSource -notin @('localhost','.','(local)')){throw 'Local SQL Server required.'}
$cn=[Data.SqlClient.SqlConnection]::new($builder.ConnectionString);$tx=$null
try{
 $cn.Open()
 . (Join-Path $PSScriptRoot '../CRM/FileLogoMigration.ps1');Backup-CrmLogoDatabase $cn
 $tx=$cn.BeginTransaction()
 foreach($batch in [regex]::Split([IO.File]::ReadAllText((Join-Path $PSScriptRoot $Migration)),'(?im)^\s*GO\s*$')){
  if($batch.Trim()){$cmd=$cn.CreateCommand();$cmd.Transaction=$tx;$cmd.CommandTimeout=120;$cmd.CommandText=$batch;try{[void]$cmd.ExecuteNonQuery()}finally{$cmd.Dispose()}}
 }
 $tx.Commit();$tx=$null
 "Applied correspondence migration $Migration atomically."
}catch{if($tx -and $tx.Connection){$tx.Rollback()};throw}finally{$cn.Dispose()}
