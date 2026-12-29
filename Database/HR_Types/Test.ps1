param([string]$ConfigPath=(Join-Path $PSScriptRoot '../../Portal/Web.config'))
$ErrorActionPreference='Stop'
$config=[xml][IO.File]::ReadAllText($ConfigPath)
$b=[Data.SqlClient.SqlConnectionStringBuilder]::new([string]($config.configuration.connectionStrings.add|Where-Object name -eq 'Prosto_ERP_ConnectionConnection').connectionString)
if($b.DataSource -notin @('localhost','.','(local)')){throw 'Local SQL required.'}
$b['Initial Catalog']='master';$master=$b.ConnectionString;$name='Prosto_HRTypes_Test_'+[guid]::NewGuid().ToString('N');$b['Initial Catalog']=$name;$test=$b.ConnectionString
function Query([string]$connection,[string]$sql){$cn=[Data.SqlClient.SqlConnection]::new($connection);try{$cn.Open();$cmd=$cn.CreateCommand();$cmd.CommandText=$sql;$cmd.CommandTimeout=120;$dt=[Data.DataTable]::new();[void]([Data.SqlClient.SqlDataAdapter]::new($cmd)).Fill($dt);return ,$dt}finally{$cn.Dispose()}}
function Check([bool]$ok,[string]$label){if(!$ok){throw $label};"PASS: $label"}
$created=$false
try{
 [void](Query $master "CREATE DATABASE [$name]");$created=$true
 foreach($file in @('001_Create_HR_Types.sql','003_Rename_Tables_Recreate_Procedures.sql','004_Order_Optional_Max.sql')){
  $sql=[regex]::Replace([IO.File]::ReadAllText((Join-Path $PSScriptRoot $file)),'(?im)^USE \[Prosto_Live\];','')
  foreach($batch in [regex]::Split($sql,'(?im)^\s*GO\s*$')){if($batch.Trim()){[void](Query $test $batch)}}
 }
 foreach($table in @('HR_Vacations_Types','HR_Leaves_Types')){
  [void](Query $test "EXEC dbo.Insert_$table @Core_ID=1,@Name_AR=N'آخر',@Name_En='Last',@Max_Value=NULL,@AddedUser=1,@Is_Active=1,@Sort_Order=20;EXEC dbo.Insert_$table @Core_ID=2,@Name_AR=N'أول',@Name_En='First',@Max_Value=NULL,@AddedUser=1,@Is_Active=1,@Sort_Order=1;")
  foreach($proc in @('All','Filter','ForDDL')){$rows=Query $test "EXEC dbo.Select_$($table)_$proc";Check ($rows.Rows.Count -eq 2 -and $rows.Rows[0].Core_ID -eq 2 -and $rows.Rows[0].Max_Value -is [DBNull]) "$table $proc honors order and nullable limit"}
  [void](Query $test "EXEC dbo.Update_$($table)_ByID @ID=1,@Core_ID=1,@Name_AR=N'معدل',@Name_En='Edited',@Max_Value=NULL,@Is_Active=1,@Modified_User=1,@Sort_Order=0")
  $rows=Query $test "EXEC dbo.Select_$($table)_All";Check ($rows.Rows[0].Core_ID -eq 1 -and $rows.Rows[0].Sort_Order -eq 0 -and $rows.Rows[0].Max_Value -is [DBNull]) "$table update persists order and NULL"
  foreach($invalid in @('Max_Value=-1,Sort_Order=0','Max_Value=0,Sort_Order=0','Max_Value=NULL,Sort_Order=-1')){$blocked=$false;try{[void](Query $test "INSERT dbo.$table(Core_ID,Name_AR,Name_En,Max_Value,Sort_Order,AddedUser) VALUES(99,'Invalid','Invalid',$(($invalid -split ',')[0] -replace 'Max_Value=',''),$(($invalid -split ',')[1] -replace 'Sort_Order=',''),1)")}catch{$blocked=$true};Check $blocked "$table rejects $invalid"}
 }
 'HR type schema/procedure tests passed.'
}finally{if($created){[void](Query $master "ALTER DATABASE [$name] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;DROP DATABASE [$name]")}}
