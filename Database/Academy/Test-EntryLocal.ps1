# Local QA only. All DB commands run inside a rolled-back transaction.
$ErrorActionPreference='Stop'
. "$PSScriptRoot\Test-Training.ps1"
$cfg=[xml](Get-Content "$PSScriptRoot\..\..\Portal\Web.config" -Raw)
$c=[System.Data.SqlClient.SqlConnection]::new(($cfg.configuration.connectionStrings.add | Where-Object name -eq 'Prosto_ERP_ConnectionConnection').connectionString)
if($c.DataSource -ne 'localhost'){throw 'Local test database only'}
$c.Open()
$tx=$c.BeginTransaction()
try{
 $q=$c.CreateCommand()
 $q.Transaction=$tx
 $q.CommandText='SELECT TOP 1 ID FROM UsersMembers WHERE Type=1 AND IsActive=1 AND ISNULL(IsDeleted,0)=0'
 $admin=[int]$q.ExecuteScalar()
 $q.CommandText='SELECT ID FROM UsersMembers WHERE Type=4 AND Employee_Number=46 AND Brand_ID=29 AND IsActive=1'
 $emp=[int]$q.ExecuteScalar()
 if(!$admin -or !$emp){throw 'Demo accounts missing'}
 $h=[CRM.TrainingHandler]::new()
 $flags=[Reflection.BindingFlags]'Instance,NonPublic'
 function Set-TrackValue($name,$v){[CRM.TrainingHandler].GetField($name,$flags).SetValue($h,$v)}
 Set-TrackValue db $c
 Set-TrackValue tx $tx
 Set-TrackValue stamp ([DateTimeOffset]::UtcNow.ToUnixTimeSeconds())
 Set-TrackValue brand 29
 function Invoke-Track([int]$actor,[int]$role,[string]$op,[hashtable]$body){
  Set-TrackValue actor $actor
  Set-TrackValue role $role
  Set-TrackValue data ([Newtonsoft.Json.Linq.JObject]::Parse(($body|ConvertTo-Json -Depth 8)))
  $timer=[Diagnostics.Stopwatch]::StartNew()
  $res=[CRM.TrainingHandler].GetMethod('Dispatch',$flags).Invoke($h,@($op))
  Write-Host "$op $($timer.ElapsedMilliseconds) ms"
  if($op -eq 'exportTracking'){return $res.Length}
  [Newtonsoft.Json.JsonConvert]::SerializeObject($res)|ConvertFrom-Json
 }
 function Expect-Denied([scriptblock]$call){
  try{& $call}catch{if($_.Exception.GetBaseException() -is [System.Web.HttpException]){return};throw}
  throw 'Expected rejection'
 }

 $cms=[CRM.LearningHandler]::new()
 foreach($pair in @{actor=$admin;cn=$c;tx=$tx;brand=29}.GetEnumerator()){
  [CRM.LearningHandler].GetField($pair.Key,$flags).SetValue($cms,$pair.Value)
 }
 $manage=[CRM.LearningHandler].GetMethod('Manage',$flags)
 $index=$manage.Invoke($cms,@('list',[Newtonsoft.Json.Linq.JObject]::Parse("{catalog:'questions'}")))
 $courses=[Newtonsoft.Json.JsonConvert]::SerializeObject($index)|ConvertFrom-Json
 $key='e794d150-3267-4f64-8538-abc104600060'
 $demo=$courses.paths|Where-Object id -eq $key
 $outline=$demo.outline|ConvertFrom-Json
 Assert-Training ($outline[0].materials[0].quick.Count -gt 0 -and $outline[0].before.Count -gt 0 -and $outline[0].after.Count -gt 0) 'Question index'
 $profile=Invoke-Track $admin 1 profile @{employee=$emp}
 $self=Invoke-Track $emp 4 profile @{employee='me'}
 $mat=$profile.person.stages[0].materials[0]
 Assert-Training ($mat.pct -eq $self.person.stages[0].materials[0].pct -and $mat.views.duration -eq 60 -and $profile.person.stages[0].status -eq 'current') 'Admin and learner progress'
 Write-Host "PASS admin and learner $($mat.pct)% $($mat.pos) seconds"
 $roster=Invoke-Track $admin 1 roster @{brand=29}
 $members=@($roster.staff|Where-Object {!$_.id}|Select-Object -First 2 employee,id,version)
 Assert-Training ($members.Count -eq 2) 'Group fixtures'
 $argsGroup=@{brand=29;path=$key;rev=1;members=$members}
 Expect-Denied {Invoke-Track $emp 4 assignGroup $argsGroup}
 [void](Invoke-Track $admin 1 assignGroup $argsGroup)
 $r=Invoke-Track $admin 1 roster @{brand=29}
 Assert-Training (@($r.staff|Where-Object {$_.employee -in $members.employee -and $_.path -eq $key}).Count -eq 2) 'Assign two'
 'PASS group and role check. Rolling back'
}catch{Write-Host $_.Exception.GetBaseException().StackTrace;throw $_.Exception.GetBaseException()}finally{$tx.Rollback();$c.Dispose()}
