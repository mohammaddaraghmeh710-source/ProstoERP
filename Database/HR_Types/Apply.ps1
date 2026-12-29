param([Parameter(Mandatory=$true)][int]$Actor,[Parameter(Mandatory=$true)][int]$BrandID,[switch]$Apply,[string]$BuildDirectory='C:/Projects/ERPProsto/tmp/employee-hr-build',[string]$ConfigPath='')
$ErrorActionPreference='Stop'
if(!$ConfigPath){$ConfigPath=Join-Path $PSScriptRoot '../../Portal/Web.config'}
Add-Type -AssemblyName System.Net.Http
foreach($dll in @('Prosto_ERP_ClassLibrary.dll','Newtonsoft.Json.dll','System.Net.Http.WinHttpHandler.dll','CRM.dll')){[void][Reflection.Assembly]::LoadFrom((Join-Path $BuildDirectory $dll))}
$config=[xml][IO.File]::ReadAllText($ConfigPath)
$builder=[Data.SqlClient.SqlConnectionStringBuilder]::new([string]($config.configuration.connectionStrings.add|Where-Object name -eq 'Prosto_ERP_ConnectionConnection').connectionString)
if($builder.DataSource -notin @('localhost','.','(local)')){throw 'Local SQL Server required.'}
$cn=[Data.SqlClient.SqlConnection]::new($builder.ConnectionString)
function Query([string]$sql,[Data.SqlClient.SqlTransaction]$tx=$null,[hashtable]$parameters=@{}){
 $cmd=$cn.CreateCommand();$cmd.CommandText=$sql;$cmd.Transaction=$tx;$cmd.CommandTimeout=180
 foreach($key in $parameters.Keys){[void]$cmd.Parameters.AddWithValue($key,$parameters[$key])}
 try{$dt=[Data.DataTable]::new();[void]([Data.SqlClient.SqlDataAdapter]::new($cmd)).Fill($dt);return ,$dt}finally{$cmd.Dispose()}
}
$contextSql="SELECT s.HrUrl,s.HrUsername,s.HrPassword,s.Version FROM dbo.UsersMembers a JOIN dbo.Brands b ON b.ID=@Brand AND b.IsActive=1 AND ISNULL(b.IsDeleted,0)=0 JOIN dbo.AttendanceIntegrationSettings s ON s.BrandID=b.ID WHERE a.ID=@Actor AND a.Type=1 AND a.IsActive=1 AND ISNULL(a.IsDeleted,0)=0"
$guard="IF EXISTS(SELECT 1 FROM sys.foreign_keys WHERE referenced_object_id IN(OBJECT_ID('dbo.HR_Vacations_Types'),OBJECT_ID('dbo.HR_Leaves_Types'))) THROW 51401,'HR type references exist; replacement refused.',1; IF EXISTS(SELECT 1 FROM sys.triggers WHERE parent_id IN(OBJECT_ID('dbo.HR_Vacations_Types'),OBJECT_ID('dbo.HR_Leaves_Types')) AND is_disabled=0) THROW 51401,'Unexpected HR type triggers; replacement refused.',1; IF EXISTS(SELECT 1 FROM sys.sql_expression_dependencies d JOIN sys.objects o ON o.object_id=d.referencing_id WHERE d.referenced_id IN(OBJECT_ID('dbo.HR_Vacations_Types'),OBJECT_ID('dbo.HR_Leaves_Types')) AND o.type NOT IN('C','D') AND o.name NOT IN('Insert_HR_Vacations_Types','Insert_HR_Leaves_Types','Select_HR_Vacations_Types_All','Select_HR_Leaves_Types_All','Select_HR_Vacations_Types_ByID','Select_HR_Leaves_Types_ByID','Select_HR_Vacations_Types_Filter','Select_HR_Leaves_Types_Filter','Select_HR_Vacations_Types_ForDDL','Select_HR_Leaves_Types_ForDDL','Update_HR_Vacations_Types_ByID','Update_HR_Leaves_Types_ByID','Update_HR_Vacations_Types_IsActive_ByID','Update_HR_Leaves_Types_IsActive_ByID','Update_HR_Vacations_Types_IsDeleted_ByID','Update_HR_Leaves_Types_IsDeleted_ByID')) THROW 51401,'Unknown HR type consumer; replacement refused.',1;"
try{
 $cn.Open();[void](Query $guard)
 $settings=Query $contextSql $null @{'@Actor'=$Actor;'@Brand'=$BrandID}
 if($settings.Rows.Count -ne 1){throw 'Active administrator and configured active brand required.'}
 $row=$settings.Rows[0];$version=[Convert]::ToBase64String([byte[]]$row.Version)
 $user=[Prosto_ERP_ClassLibrary.AttendanceIntegration]::Unprotect([byte[]]$row.HrUsername);$password=[Prosto_ERP_ClassLibrary.AttendanceIntegration]::Unprotect([byte[]]$row.HrPassword)
 $handler=[CRM.EmployeeHRData]::CreateHandler();$http=[Net.Http.HttpClient]::new($handler)
 $catalog=@()
 try{
  $api=[CRM.EmployeeHRClient]::new($http,[string]$row.HrUrl,$user,$password)
  foreach($id in 1..19){
   $record=$api.VacationType($id).GetAwaiter().GetResult()
   if($null -eq $record){throw "Missing API type $id; replacement refused."}
   $ar=[CRM.EmployeeHRData]::Value($record,'ArName').Trim();$en=[CRM.EmployeeHRData]::Value($record,'EnName').Trim()
   if(!$ar -or !$en -or $ar.Length -gt 200 -or $en.Length -gt 200){throw 'Invalid API names; replacement refused.'}
   $leave=$id -in @(3,4,5,17)
   if($leave -ne $ar.StartsWith('مغادرة')){throw 'API classification changed; replacement refused.'}
   $catalog+=@{Core=$id;Ar=$ar;En=$en;Kind=$(if($leave){'Leaves'}else{'Vacations'})}
  }
 }finally{$http.Dispose();$user=$null;$password=$null}
 if($catalog.Count -ne 19 -or @($catalog|Where-Object Kind -eq 'Leaves').Count -ne 4){throw 'Incomplete API catalog.'}
 $before=Query 'SELECT (SELECT COUNT(*) FROM dbo.HR_Vacations_Types) Vacations,(SELECT COUNT(*) FROM dbo.HR_Leaves_Types) Leaves'
 "Existing rows: vacations=$($before.Rows[0].Vacations), leaves=$($before.Rows[0].Leaves). Incoming API: 15 vacations, 4 leaves; Core_ID=VacationNo; limits=NULL; Sort_Order=VacationNo."
 if(!$Apply){'Preview only. Use -Apply for the explicitly authorized replacement.';return}
 $backupCmd=$cn.CreateCommand();$backupCmd.CommandText="SELECT CONVERT(nvarchar(4000),SERVERPROPERTY('InstanceDefaultBackupPath'))";$backupFolder=[string]$backupCmd.ExecuteScalar()
 if(!$backupFolder){throw 'Backup folder unavailable.'}
 $backup=Join-Path $backupFolder ('HRTypes-'+[guid]::NewGuid().ToString('N')+'.bak')
 try{$backupCmd.CommandTimeout=300;$backupCmd.CommandText='BACKUP DATABASE ['+$builder.InitialCatalog.Replace(']',']]')+'] TO DISK=@Path WITH COPY_ONLY,CHECKSUM;';[void]$backupCmd.Parameters.AddWithValue('@Path',$backup);[void]$backupCmd.ExecuteNonQuery();$backupCmd.CommandText='RESTORE VERIFYONLY FROM DISK=@Path WITH CHECKSUM;';[void]$backupCmd.ExecuteNonQuery();"Verified full backup: $backup"}finally{$backupCmd.Dispose()}
 $tx=$cn.BeginTransaction([Data.IsolationLevel]::Serializable)
 try{
  [void](Query "SET XACT_ABORT ON; DECLARE @Lock int;EXEC @Lock=sys.sp_getapplock @Resource='HR_Types_Replace',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=15000;IF @Lock<0 THROW 51401,'HR types are busy.',1; SELECT COUNT(*) FROM dbo.HR_Vacations_Types WITH(TABLOCKX,HOLDLOCK); SELECT COUNT(*) FROM dbo.HR_Leaves_Types WITH(TABLOCKX,HOLDLOCK);" $tx)
  [void](Query $guard $tx)
  $current=Query $contextSql $tx @{'@Actor'=$Actor;'@Brand'=$BrandID}
  if($current.Rows.Count -ne 1 -or [Convert]::ToBase64String([byte[]]$current.Rows[0].Version) -ne $version){throw 'Identity/brand/settings changed; replacement refused.'}
  foreach($batch in [regex]::Split([IO.File]::ReadAllText((Join-Path $PSScriptRoot '004_Order_Optional_Max.sql')),'(?im)^\s*GO\s*$')){if($batch.Trim()){[void](Query $batch $tx)}}
  [void](Query 'DELETE FROM dbo.HR_Vacations_Types;DELETE FROM dbo.HR_Leaves_Types;' $tx)
  foreach($type in $catalog){
   # Table suffix is an internal two-value classification, never API-supplied SQL.
   $table='dbo.HR_'+$type.Kind+'_Types'
   [void](Query ("INSERT "+$table+"(Core_ID,Name_AR,Name_En,Max_Value,Sort_Order,AddedUser,Is_Active) VALUES(@Core,@Ar,@En,NULL,@Core,@Actor,1)") $tx @{'@Core'=$type.Core;'@Ar'=$type.Ar;'@En'=$type.En;'@Actor'=$Actor})
  }
  $saved=Query 'SELECT Core_ID,Name_AR,Name_En,Max_Value,Sort_Order FROM dbo.HR_Vacations_Types UNION ALL SELECT Core_ID,Name_AR,Name_En,Max_Value,Sort_Order FROM dbo.HR_Leaves_Types' $tx
  if($saved.Rows.Count -ne 19){throw 'Imported count mismatch.'}
  foreach($type in $catalog){$match=@($saved.Rows|Where-Object Core_ID -eq $type.Core);if($match.Count -ne 1 -or $match[0].Name_AR -cne $type.Ar -or $match[0].Name_En -cne $type.En -or $match[0].Max_Value -isnot [DBNull] -or $match[0].Sort_Order -ne $type.Core){throw 'Imported value mismatch.'}}
  $tx.Commit();'Committed: 15 vacations and 4 leaves; every Core_ID/name/order verified against API and every maximum is NULL.'
 }catch{if($tx.Connection){$tx.Rollback()};throw}finally{$tx.Dispose()}
}finally{$cn.Dispose()}
