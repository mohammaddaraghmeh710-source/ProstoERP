# Explicit opt-in, local test system only. All inserted training data rolls back.
param([Parameter(Mandatory=$true)][int]$TestEmployeeNo,[Parameter(Mandatory=$true)][int]$TestBrand)
. "$PSScriptRoot\Test-Training.ps1"
$cfg=[xml](Get-Content "$PSScriptRoot\..\..\Portal\Web.config" -Raw)
$connection=[System.Data.SqlClient.SqlConnection]::new(($cfg.configuration.connectionStrings.add | Where-Object name -eq 'Prosto_ERP_ConnectionConnection').connectionString)
if($connection.DataSource -ne 'localhost'){throw 'Only local database allowed'}
$connection.Open()
$transaction=$connection.BeginTransaction()
try{
 $cmd=$connection.CreateCommand()
 $cmd.Transaction=$transaction
 $cmd.CommandText='SELECT TOP 1 ID FROM dbo.UsersMembers WHERE Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0'
 $admin=[int]$cmd.ExecuteScalar()
 $cmd.CommandText='SELECT TOP 1 ID FROM dbo.UsersMembers WHERE Type=4 AND Brand_ID=@b AND Employee_Number=@no AND IsActive=1 AND ISNULL(IsDeleted,0)=0 AND NOT EXISTS(SELECT 1 FROM dbo.LearningEnrollments e WHERE e.EmployeeID=UsersMembers.ID AND ClosedUtc IS NULL)'
 [void]$cmd.Parameters.AddWithValue('@b',$TestBrand)
 [void]$cmd.Parameters.AddWithValue('@no',$TestEmployeeNo)
 $employee=[int]$cmd.ExecuteScalar()
 if(!$employee -or !$admin){throw 'Choose a non-enrolled synthetic employee and an active admin.'}
 $handler=[CRM.TrainingHandler]::new()
 $flags=[Reflection.BindingFlags]'Instance,NonPublic'
 function Set-TestField($name,$value){[CRM.TrainingHandler].GetField($name,$flags).SetValue($handler,$value)}
 Set-TestField db $connection
 Set-TestField tx $transaction
 Set-TestField stamp ([long]100)
 function Invoke-AcademyTest([string]$op,[hashtable]$body,[bool]$manager=$false){
  Set-TestField actor $(if($manager){$admin}else{$employee})
  Set-TestField role $(if($manager){1}else{4})
  Set-TestField brand $TestBrand
  $body.brand=$TestBrand
  Set-TestField data ([Newtonsoft.Json.Linq.JObject]::Parse(($body|ConvertTo-Json -Depth 10)))
  $result=[CRM.TrainingHandler].GetMethod('Dispatch',$flags).Invoke($handler,@($op))
  $json=[Newtonsoft.Json.JsonConvert]::SerializeObject($result)
  if($json -match '"correct"|"questions"'){throw 'Private data in response'}
  $json|ConvertFrom-Json
 }
 function Test-Denied([scriptblock]$action){
  try{& $action}catch{if($_.Exception.GetBaseException() -is [System.Web.HttpException]){return};throw}
  throw 'Forbidden action accepted'
 }
 $cmd.CommandText="INSERT dbo.LearningPaths (ID,BrandID,Revision,TitleAr,TitleEn,Position,Body,Actor) VALUES(@path,@b,1,N'Test','Test',1,@doc,@admin);
 INSERT dbo.LearningReleases(PathID,Revision,Body,Levels,Actor) VALUES(@path,1,@doc,@levels,@admin)"
 $path=[guid]::NewGuid()
 [void]$cmd.Parameters.AddWithValue('@path',$path)
 [void]$cmd.Parameters.AddWithValue('@doc',$content)
 [void]$cmd.Parameters.AddWithValue('@levels',$levels)
 [void]$cmd.Parameters.AddWithValue('@admin',$admin)
 [void]$cmd.ExecuteNonQuery()
 $catalog=Invoke-AcademyTest catalog @{}
 Assert-Training (!($catalog | Where-Object id -eq $path.ToString())) 'Draft visible'
 Test-Denied {Invoke-AcademyTest roster @{}}
 $assign=@{employee=$employee;path=$path.ToString();rev=1}
 Test-Denied {Invoke-AcademyTest assign $assign $true}
 $cmd.CommandText='UPDATE dbo.LearningPaths SET Published=1 WHERE ID=@path'
 [void]$cmd.ExecuteNonQuery()
 $roster=Invoke-AcademyTest roster @{} $true
 Assert-Training (($roster.paths | Where-Object id -eq $path.ToString()) -and ($roster.staff | Where-Object employee -eq $employee)) 'Roster'
 Test-Denied {Invoke-AcademyTest assign $assign}
 [void](Invoke-AcademyTest assign $assign $true)
 Test-Denied {Invoke-AcademyTest assign $assign $true}
 $catalog=Invoke-AcademyTest catalog @{}
 Assert-Training (@($catalog | Where-Object assigned).Count -eq 1) 'Exactly one path'
 $initial=Invoke-AcademyTest load @{}
 Assert-Training ($initial.path.stages.Count -eq 2 -and !$initial.path.stages[0].materials[0].video) 'Locked lesson'
 $session=@{id=$initial.id;version=$initial.version}
 $begin=Invoke-AcademyTest begin $session
 Test-Denied {Invoke-AcademyTest begin $session}
 foreach($i in 0,1){
   $session.version=$begin.version;$session.index=$i;$session.choice=0
   $begin=Invoke-AcademyTest answer $session
 }
 $session.version=$begin.version
 $reply=Invoke-AcademyTest submit $session
 Assert-Training ($reply.state.phase -eq 'watch' -and $reply.path.stages[0].materials[0].video -and !$reply.path.stages[1].materials[1].video) 'Placement unlock'
 $cmd.CommandText="UPDATE dbo.LearningEnrollments SET Phase='pending',AssessorType=1,Progress=@progress WHERE ID=@enrollment"
 [void]$cmd.Parameters.AddWithValue('@progress',(($reply.state|ConvertTo-Json -Depth 20 -Compress).Replace('"watch"','"pending"')))
 [void]$cmd.Parameters.AddWithValue('@enrollment',[guid]$initial.id)
 [void]$cmd.ExecuteNonQuery()
 $queue=Invoke-AcademyTest queue @{} $true
 $check=@{id=$reply.id;employee=$employee;version=$reply.version;marks=@($true,$true)}
 Assert-Training ($queue | Where-Object id -eq $reply.id) 'Reviewer queue'
 Test-Denied {Invoke-AcademyTest evaluate $check}
 $decision=Invoke-AcademyTest evaluate $check $true
 Assert-Training ($decision.pass) 'Manual decision'
 Test-Denied {Invoke-AcademyTest evaluate $check $true}
 $cmd.CommandText='UPDATE dbo.LearningPaths SET Paused=1 WHERE ID=@path'
 [void]$cmd.ExecuteNonQuery()
 Test-Denied {Invoke-AcademyTest load @{}}
 $check.version++
 [void](Invoke-AcademyTest release $check $true)
 'PASS: CMS release, assignment, employee access, versioning, assessment and pause'
}finally{$transaction.Rollback();$connection.Dispose();'Rolled back local test training rows'}
