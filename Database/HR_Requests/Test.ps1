param([string]$BuildDirectory='C:/Projects/ERPProsto/tmp/hr-requests-build')
$ErrorActionPreference='Stop'
$cfg=[xml][IO.File]::ReadAllText((Join-Path $PSScriptRoot '../../Portal/Web.config'))
$source=[Data.SqlClient.SqlConnectionStringBuilder]::new([string]($cfg.configuration.connectionStrings.add|Where-Object name -eq 'Prosto_ERP_ConnectionConnection').connectionString)
if($source.DataSource -notin @('localhost','.','(local)')){throw 'Local SQL required.'}
$test=[Data.SqlClient.SqlConnectionStringBuilder]::new($source.ConnectionString);$test['Initial Catalog']='HRRequestTest_'+[guid]::NewGuid().ToString('N')
$master=[Data.SqlClient.SqlConnectionStringBuilder]::new($source.ConnectionString);$master['Initial Catalog']='master'
function Execute([string]$connection,[string]$sql){$cn=[Data.SqlClient.SqlConnection]::new($connection);try{$cn.Open();$cmd=$cn.CreateCommand();$cmd.CommandText=$sql;$cmd.CommandTimeout=120;[void]$cmd.ExecuteNonQuery()}finally{$cn.Dispose()}}
try{
 Execute $master.ConnectionString ('CREATE DATABASE ['+$test.InitialCatalog+']')
 Execute $test.ConnectionString @'
CREATE TABLE Users_Types(ID int PRIMARY KEY,Title_Ar nvarchar(200),Item_Order int,IsActive bit,IsDeleted bit);
CREATE TABLE Brands(ID int PRIMARY KEY,Title_Ar nvarchar(200),IsActive bit,IsDeleted bit);
CREATE TABLE Branches(ID int PRIMARY KEY,BrandID int,Title_Ar nvarchar(200),IsActive bit,IsDeleted bit);
CREATE TABLE Departments(ID int PRIMARY KEY,Title_Ar nvarchar(200));
CREATE TABLE JobTitles(ID int PRIMARY KEY,Title_Ar nvarchar(200));
CREATE TABLE UsersMembers(ID int PRIMARY KEY,FullName_Ar nvarchar(200),Employee_Number int,Brand_ID int,Branch_ID int,Department_ID int,JobTitle_ID int,Shif_ID int,Type int,IsActive bit,IsDeleted bit);
CREATE TABLE HR_Vacations_Types(ID int PRIMARY KEY,Name_AR nvarchar(200),Name_En nvarchar(200),Core_ID int,Sort_Order int,Max_Value int NULL,Is_Active bit,Is_Deleted bit);
CREATE TABLE HR_Leaves_Types(ID int PRIMARY KEY,Name_AR nvarchar(200),Name_En nvarchar(200),Core_ID int,Sort_Order int,Max_Value decimal(9,2) NULL,Is_Active bit,Is_Deleted bit);
INSERT Users_Types VALUES(1,'Admin',1,1,0),(2,'Branch manager',2,1,0),(3,'Shift manager',3,1,0),(4,'Employee',4,1,0);
INSERT Brands VALUES(1,'Test brand',1,0),(2,'Other test brand',1,0);
INSERT Branches VALUES(1,1,'Test branch',1,0),(2,2,'Other brand branch',1,0),(3,1,'Administration branch',1,0);
INSERT UsersMembers VALUES(1,'Test admin',1,NULL,NULL,NULL,NULL,NULL,1,1,0),(2,'Test applicant',2,1,1,NULL,NULL,10,4,1,0),(3,'Shift manager',3,1,1,NULL,NULL,10,3,1,0),(4,'Branch manager',4,1,1,NULL,NULL,10,2,1,0),(5,'Central approver',5,1,3,NULL,NULL,10,4,1,0),(6,'Unrelated employee',6,2,2,NULL,NULL,10,4,1,0),(7,'HR applicant',7,1,1,NULL,NULL,10,4,1,0),(8,'Other shift manager',8,1,1,NULL,NULL,20,3,1,0),(9,'Second HR',9,1,3,NULL,NULL,10,4,1,0);
INSERT HR_Vacations_Types VALUES(1,'Test vacation','Test vacation',101,1,NULL,1,0),(2,'Unrouted vacation','Unrouted vacation',102,2,NULL,1,0);
INSERT HR_Leaves_Types VALUES(1,'Test leave','Test leave',201,1,NULL,1,0);
'@
 Execute $test.ConnectionString ([IO.File]::ReadAllText((Join-Path $PSScriptRoot '../HR_Workflows/001_Workflows.sql')))
 Execute $test.ConnectionString ([IO.File]::ReadAllText((Join-Path $PSScriptRoot '001_Requests.sql')))
 Execute $test.ConnectionString ([IO.File]::ReadAllText((Join-Path $PSScriptRoot '002_TypePolicies.sql')))
 Execute $test.ConnectionString ([IO.File]::ReadAllText((Join-Path $PSScriptRoot '003_Routing.sql')))
 Execute $test.ConnectionString 'UPDATE UsersMembers SET IsHR=1 WHERE ID IN(7,9)'
 $exe=Join-Path $BuildDirectory 'RequestTests.exe'
 & 'C:/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe' /nologo /target:exe "/out:$exe" "/reference:$BuildDirectory/CRM.dll" /reference:System.Web.dll /reference:System.Web.Extensions.dll /reference:System.Configuration.dll /reference:System.Data.dll (Join-Path $PSScriptRoot 'RequestTests.cs')
 if($LASTEXITCODE){throw 'Test compilation failed.'}
 $xml=[xml]'<configuration><connectionStrings><add name="Prosto_ERP_ConnectionConnection" connectionString="" providerName="System.Data.SqlClient" /></connectionStrings></configuration>'
 $xml.configuration.connectionStrings.add.connectionString=$test.ConnectionString;$xml.Save($exe+'.config')
 & $exe;if($LASTEXITCODE){throw 'Request tests failed.'}
 $reportExe=Join-Path $BuildDirectory 'ReportTests.exe'
 & 'C:/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe' /nologo /target:exe "/out:$reportExe" "/reference:$BuildDirectory/CRM.dll" /reference:System.Web.dll /reference:System.Data.dll /reference:System.Configuration.dll /reference:System.IO.Compression.dll /reference:System.Xml.Linq.dll (Join-Path $PSScriptRoot 'ReportTests.cs')
 if($LASTEXITCODE){throw 'Report test compilation failed.'}
 Copy-Item -LiteralPath ($exe+'.config') -Destination ($reportExe+'.config')
 & $reportExe;if($LASTEXITCODE){throw 'Report tests failed.'}
 Execute $test.ConnectionString 'ALTER TABLE dbo.UsersMembers ADD Password nvarchar(max) NULL;'
 & 'C:/Windows/System32/WindowsPowerShell/v1.0/powershell.exe' -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Test-Host.ps1') -BuildDirectory $BuildDirectory
 if($LASTEXITCODE){throw 'HTTP request tests failed.'}
}finally{
 if($test.InitialCatalog -match '^HRRequestTest_[a-f0-9]{32}$'){Execute $master.ConnectionString ('IF DB_ID('''+$test.InitialCatalog+''') IS NOT NULL BEGIN ALTER DATABASE ['+$test.InitialCatalog+'] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;DROP DATABASE ['+$test.InitialCatalog+'];END')}
}
