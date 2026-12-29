param([string]$ConfigPath=(Join-Path $PSScriptRoot '../../Portal/Web.config'))
$ErrorActionPreference='Stop'
$config=[xml][IO.File]::ReadAllText($ConfigPath)
$builder=[Data.SqlClient.SqlConnectionStringBuilder]::new([string]($config.configuration.connectionStrings.add|Where-Object name -eq 'Prosto_ERP_ConnectionConnection').connectionString)
if($builder.DataSource -notin @('localhost','.','(local)')){throw 'This runner only applies to the local configured database.'}
$cn=[Data.SqlClient.SqlConnection]::new($builder.ConnectionString)
try {
 $cn.Open();$cmd=$cn.CreateCommand();$cmd.CommandTimeout=300
 $cmd.CommandText="SELECT CONVERT(nvarchar(4000),SERVERPROPERTY('InstanceDefaultBackupPath'))"
 $folder=[string]$cmd.ExecuteScalar();if(!$folder){throw 'SQL backup directory unavailable.'}
 $backup=Join-Path $folder ('HRRequests-'+[guid]::NewGuid().ToString('N')+'.bak')
 $cmd.CommandText='BACKUP DATABASE ['+$builder.InitialCatalog.Replace(']',']]')+'] TO DISK=@Path WITH COPY_ONLY,CHECKSUM;'
 [void]$cmd.Parameters.AddWithValue('@Path',$backup);[void]$cmd.ExecuteNonQuery()
 $cmd.CommandText='RESTORE VERIFYONLY FROM DISK=@Path WITH CHECKSUM;';[void]$cmd.ExecuteNonQuery()
 $cmd.Parameters.Clear()
 foreach($migration in '001_Requests.sql','002_TypePolicies.sql','003_Routing.sql'){
  $cmd.CommandText=[IO.File]::ReadAllText((Join-Path $PSScriptRoot $migration));[void]$cmd.ExecuteNonQuery()
 }
 $cmd.CommandText="SELECT COUNT(*) FROM sys.columns WHERE object_id IN(OBJECT_ID('dbo.HR_Vacations_Types'),OBJECT_ID('dbo.HR_Leaves_Types')) AND name IN('AllowPastDate','AllowInsufficientBalance') AND system_type_id=104 AND is_nullable=0"
 if([int]$cmd.ExecuteScalar() -ne 4){throw 'Policy field verification failed.'}
 'Applied HR request schema and default-false type policies. Verified full backup: '+$backup
}finally{$cn.Dispose()}
