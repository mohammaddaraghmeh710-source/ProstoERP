param([string]$BuildDirectory='C:/Projects/ERPProsto/tmp/hr-workflow-build')
$ErrorActionPreference='Stop'
$cfg=[xml][IO.File]::ReadAllText((Join-Path $PSScriptRoot '../../Portal/Web.config'))
$source=[Data.SqlClient.SqlConnectionStringBuilder]::new([string]($cfg.configuration.connectionStrings.add|Where-Object name -eq 'Prosto_ERP_ConnectionConnection').connectionString)
if($source.DataSource -notin @('localhost','.','(local)')){throw 'Local SQL required.'}
$test=[Data.SqlClient.SqlConnectionStringBuilder]::new($source.ConnectionString);$test['Initial Catalog']='HRWorkflowTest_'+[guid]::NewGuid().ToString('N')
$master=[Data.SqlClient.SqlConnectionStringBuilder]::new($source.ConnectionString);$master['Initial Catalog']='master'
function Execute([string]$connection,[string]$sql){$cn=[Data.SqlClient.SqlConnection]::new($connection);try{$cn.Open();$cmd=$cn.CreateCommand();$cmd.CommandText=$sql;[void]$cmd.ExecuteNonQuery()}finally{$cn.Dispose()}}
try{
 Execute $master.ConnectionString ('CREATE DATABASE ['+$test.InitialCatalog+']')
 Execute $test.ConnectionString @'
CREATE TABLE Users_Types(ID int PRIMARY KEY,Title_Ar nvarchar(200),Item_Order int,IsActive bit,IsDeleted bit);
CREATE TABLE Brands(ID int PRIMARY KEY,Title_Ar nvarchar(200),IsActive bit,IsDeleted bit);
CREATE TABLE Branches(ID int PRIMARY KEY,BrandID int,Title_Ar nvarchar(200),IsActive bit,IsDeleted bit);
CREATE TABLE UsersMembers(ID int PRIMARY KEY,FullName_Ar nvarchar(200),Brand_ID int,Branch_ID int,Type int,IsActive bit,IsDeleted bit);
CREATE TABLE HR_Vacations_Types(ID int PRIMARY KEY,Name_AR nvarchar(200),Core_ID int,Sort_Order int,Is_Active bit,Is_Deleted bit);
CREATE TABLE HR_Leaves_Types(ID int PRIMARY KEY,Name_AR nvarchar(200),Core_ID int,Sort_Order int,Is_Active bit,Is_Deleted bit);
INSERT Users_Types VALUES(1,'Admin',1,1,0),(2,'Branch manager',2,1,0),(4,'Employee',4,1,0);
INSERT Brands VALUES(1,'Test brand',1,0),(2,'Other test brand',1,0);
INSERT Branches VALUES(1,1,'Test branch',1,0),(2,2,'Other test branch',1,0),(3,1,'Administration branch',1,0);
INSERT UsersMembers VALUES(1,'Test admin',1,1,1,1,0),(2,'Test employee',1,3,4,1,0),(3,'Other employee',2,2,4,1,0),(4,'Test HR',1,3,4,1,0),
(5,'Test branch manager',1,1,2,1,0),(6,'Test branch employee',1,1,4,1,0);
ALTER TABLE UsersMembers ADD Department_ID int NULL, Shif_ID int NULL;
ALTER TABLE HR_Vacations_Types ADD BrandID int NULL;
ALTER TABLE HR_Leaves_Types ADD BrandID int NULL;
INSERT HR_Vacations_Types VALUES(1,'Test vacation',101,1,1,0,NULL);
INSERT HR_Leaves_Types VALUES(1,'Test leave',201,1,1,0,NULL);
'@
 Execute $test.ConnectionString ([IO.File]::ReadAllText((Join-Path $PSScriptRoot '001_Workflows.sql')))
 Execute $test.ConnectionString 'UPDATE UsersMembers SET IsHR=1 WHERE ID=4'
 $exe=Join-Path $BuildDirectory 'WorkflowTests.exe'
 & 'C:/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe' /nologo /target:exe "/out:$exe" "/reference:$BuildDirectory/CRM.dll" /reference:System.Web.dll /reference:System.Web.Extensions.dll /reference:System.Configuration.dll /reference:System.Data.dll (Join-Path $PSScriptRoot 'WorkflowTests.cs')
 if($LASTEXITCODE){throw 'Test compilation failed.'}
 $xml=[xml]'<configuration><connectionStrings><add name="Prosto_ERP_ConnectionConnection" connectionString="" providerName="System.Data.SqlClient" /></connectionStrings></configuration>'
 $xml.configuration.connectionStrings.add.connectionString=$test.ConnectionString;$xml.Save($exe+'.config')
 & $exe;if($LASTEXITCODE){throw 'Workflow tests failed.'}
}finally{
 # Only this freshly-created disposable database may be removed.
 if($test.InitialCatalog -match '^HRWorkflowTest_[a-f0-9]{32}$'){Execute $master.ConnectionString ('IF DB_ID('''+$test.InitialCatalog+''') IS NOT NULL BEGIN ALTER DATABASE ['+$test.InitialCatalog+'] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;DROP DATABASE ['+$test.InitialCatalog+'];END')}
}
