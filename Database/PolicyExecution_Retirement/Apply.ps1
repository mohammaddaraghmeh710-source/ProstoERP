param([switch]$Test)
$ErrorActionPreference='Stop'
$config=[xml](Get-Content (Join-Path $PSScriptRoot '../../Portal/Web.config'))
$builder=[Data.SqlClient.SqlConnectionStringBuilder]::new(($config.configuration.connectionStrings.add|Where-Object name -eq 'Prosto_ERP_ConnectionConnection').connectionString)
if($builder.DataSource -notin @('localhost','.','(local)')){throw 'Local SQL Server required.'}
$cn=[Data.SqlClient.SqlConnection]::new($builder.ConnectionString);$tx=$null
$portal=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../Portal'))
$recovery=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../../tmp/policy-execution-retirement'))
$candidates=[Collections.Generic.List[string]]::new()
function Execute([string]$sql){$cmd=$cn.CreateCommand();try{$cmd.Transaction=$tx;$cmd.CommandTimeout=120;$cmd.CommandText=$sql;[void]$cmd.ExecuteNonQuery()}finally{$cmd.Dispose()}}
try{
 $cn.Open()
 # Collect references only before dropping their dedicated fields.
 foreach($table in @('Brands','Branches','Departments','JobTitles','JobTitle_Items')){
  foreach($column in @('Working_Method_Video_Ar','Working_Method_Video_En')){
   $cmd=$cn.CreateCommand();$cmd.CommandText="IF COL_LENGTH('dbo.$table','$column') IS NOT NULL EXEC(N'SELECT DISTINCT [$column] FROM dbo.[$table] WHERE NULLIF([$column],'''') IS NOT NULL');"
   $t=[Data.DataTable]::new();[void]([Data.SqlClient.SqlDataAdapter]::new($cmd)).Fill($t);foreach($row in $t.Rows){if(-not $candidates.Contains([string]$row[0])){$candidates.Add([string]$row[0])}};$cmd.Dispose()
  }
 }
 if(-not $Test){
  . (Join-Path $PSScriptRoot '../CRM/FileLogoMigration.ps1');Backup-CrmLogoDatabase $cn
  [void][IO.Directory]::CreateDirectory($recovery)
  foreach($url in $candidates){
   if($url -notmatch '^/FileManager/[a-fA-F0-9-]+\.(mp4|avi|mov|wmv|webm|flv|png|jpe?g)$'){throw 'Review an unexpected retired media path before deletion.'}
   $file=[IO.Path]::GetFullPath((Join-Path $portal $url.TrimStart('/')))
   if(-not $file.StartsWith(($portal+'\FileManager\'),[StringComparison]::OrdinalIgnoreCase)){throw 'Media path escaped FileManager.'}
   if(Test-Path -LiteralPath $file){$copy=Join-Path $recovery ([IO.Path]::GetFileName($file));Copy-Item -LiteralPath $file -Destination $copy -Force;if((Get-FileHash -LiteralPath $file).Hash -ne (Get-FileHash -LiteralPath $copy).Hash){throw 'Media recovery copy verification failed.'}}
  }
 }
 $tx=$cn.BeginTransaction()
 foreach($batch in [regex]::Split([IO.File]::ReadAllText((Join-Path $PSScriptRoot '001_Remove.sql')),'(?im)^\s*GO\s*$')){if($batch.Trim()){Execute $batch}}
 Execute @'
IF EXISTS(SELECT 1 FROM sys.columns c JOIN sys.tables t ON t.object_id=c.object_id WHERE t.name IN('Brands','Branches','Departments','JobTitles','JobTitle_Items') AND (c.name LIKE 'Policies[_]%' OR c.name LIKE 'Working[_]Method[_]Video%' OR c.name LIKE 'Evaluation[_]Method[_]Video%')) THROW 51990,'Retired fields remain.',1;
IF EXISTS(SELECT 1 FROM sys.sql_modules m WHERE m.definition LIKE '%Policies[_]%' OR m.definition LIKE '%Working[_]Method[_]Video[_]%') THROW 51990,'An active SQL dependency still references retired fields.',1;
EXEC dbo.Select_Brands_All;
EXEC dbo.Select_JobTitle_Items_All;
'@
 if($Test){$tx.Rollback();$tx=$null;'PASS: policy/execution columns and dependencies removed inside a rolled-back transaction; core readers remain valid.';return}
 $tx.Commit();$tx=$null
 # A file shared by another current feature is retained. Scan string references without returning their contents.
 foreach($url in $candidates){
  $cmd=$cn.CreateCommand();$cmd.CommandTimeout=120;$cmd.CommandText=@'
DECLARE @sql nvarchar(max)=N'',@shared int=0;
SELECT @sql=@sql+N'IF EXISTS(SELECT 1 FROM '+QUOTENAME(s.name)+N'.'+QUOTENAME(t.name)+N' WHERE CHARINDEX(@Url,CONVERT(nvarchar(max),'+QUOTENAME(c.name)+N'))>0) SET @Shared=1;'
FROM sys.tables t JOIN sys.schemas s ON s.schema_id=t.schema_id JOIN sys.columns c ON c.object_id=t.object_id JOIN sys.types ty ON ty.user_type_id=c.user_type_id WHERE ty.name IN('varchar','nvarchar','char','nchar','text','ntext','xml');
EXEC sys.sp_executesql @sql,N'@Url nvarchar(4000),@Shared int OUTPUT',@Url,@shared OUTPUT;SELECT @shared;
'@;[void]$cmd.Parameters.AddWithValue('@Url',$url);$shared=[int]$cmd.ExecuteScalar();$cmd.Dispose()
  $file=[IO.Path]::GetFullPath((Join-Path $portal $url.TrimStart('/')))
  if($shared -eq 0 -and $file.StartsWith(($portal+'\FileManager\'),[StringComparison]::OrdinalIgnoreCase) -and (Test-Path -LiteralPath $file)){Remove-Item -LiteralPath $file -Force;'Removed exclusive retired media: '+[IO.Path]::GetFileName($file)}elseif($shared -gt 0){'Retained media referenced by another current record: '+[IO.Path]::GetFileName($file)}
 }
 'Policy/execution fields, data and dependent SQL contracts removed. Organization/tool records preserved.'
}catch{if($tx -and $tx.Connection){$tx.Rollback()};throw}finally{$cn.Dispose()}
