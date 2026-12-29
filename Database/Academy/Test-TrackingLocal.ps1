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
 # Run the original completion fixture without overwriting the saved minute demo.
 $q.CommandText="IF EXISTS(SELECT 1 FROM dbo.LearningEnrollments WHERE EmployeeID=$emp AND ClosedUtc IS NULL AND PathID='e794d150-3267-4f64-8538-abc104600060')
 BEGIN
 UPDATE dbo.LearningEnrollments SET ClosedUtc=SYSUTCDATETIME(),ClosedBy=$admin WHERE EmployeeID=$emp AND ClosedUtc IS NULL;
 UPDATE dbo.LearningEnrollments SET ClosedUtc=NULL,ClosedBy=NULL WHERE ID='0566d3cc-019b-434b-9168-61b8d7e6e505' AND EmployeeID=$emp AND Phase='done';
 END"
 [void]$q.ExecuteNonQuery()
 $temp=[guid]::NewGuid()
 $q.CommandText="INSERT dbo.LearningPaths (ID,BrandID,Revision,TitleAr,TitleEn,Position,Body,Actor) VALUES(@path,29,1,N'Preview QA','Preview QA',1,@doc,@admin);
 INSERT dbo.LearningReleases(PathID,Revision,Body,Levels,Actor) VALUES(@path,1,@doc,@levels,@admin)"
 [void]$q.Parameters.AddWithValue('@path',$temp)
 [void]$q.Parameters.AddWithValue('@doc',$doc.ToString())
 [void]$q.Parameters.AddWithValue('@levels',$levels)
 [void]$q.Parameters.AddWithValue('@admin',$admin)
 [void]$q.ExecuteNonQuery()
 $argsPreview=@{path=$temp.ToString()}
 Expect-Denied {Invoke-Track $emp 4 explore $argsPreview}
 $q.CommandText='UPDATE dbo.LearningPaths SET Published=1 WHERE ID=@path'
 [void]$q.ExecuteNonQuery()
 $cat=Invoke-Track $emp 4 catalog @{}
 Assert-Training (@($cat|Where-Object assigned).Count -eq 1 -and @($cat|Where-Object id -eq $temp.ToString()).Count -eq 1) 'Preview and active catalog'
 $detail=Invoke-Track $emp 4 explore $argsPreview
 Assert-Training ($detail.video -eq $pathIntro -and $detail.stages[1].video -eq $stepIntro -and !$detail.stages[0].materials[0].video -and !$detail.stages[0].materials[0].available) 'Published preview'
 Set-TrackValue brand 0
 Expect-Denied {Invoke-Track $emp 4 explore $argsPreview}
 Set-TrackValue brand 29
 $tx.Save('review')
 $initial=Invoke-Track $emp 4 load @{}
 $key=$initial.id
 [void](Invoke-Track $admin 1 assign @{employee=$emp;brand=29;path=$temp.ToString();rev=1;id=$key;version=$initial.version})
 $catalog=Invoke-Track $emp 4 catalog @{}
 Assert-Training (@($catalog|Where-Object assigned).Count -eq 1 -and @($catalog|Where-Object archive -eq $key).Count -eq 1) 'Assigned and completed'
 $review=Invoke-Track $emp 4 completed @{archive=$key}
 Assert-Training ($review.state.phase -eq 'done' -and ($review|ConvertTo-Json -Depth 20) -notmatch '"questions"|"exam"|"feedback"|"policy"') 'Read only'
 $previous=[CRM.TrainingHandler].GetMethod('CompletedRun',$flags).Invoke($h,@([string]$key))
 $lessons=@($review.path.stages|ForEach-Object {$_.materials})
 Assert-Training ($lessons.Count -eq 3 -and @($lessons|Where-Object files).Count -gt 0) 'Completed media'
 foreach($lesson in $lessons){
  Assert-Training ($lesson.available -and $viewType::CanRead($previous,$lesson.video)) 'Review video'
  foreach($file in $lesson.files){Assert-Training ($viewType::CanRead($previous,$file.id)) 'Review attachment'}
 }
 $next=Invoke-Track $emp 4 load @{}
 Assert-Training ($next.state.phase -eq 'new' -and !$next.path.stages[0].materials[0].available) 'New course locked'
 Expect-Denied {Invoke-Track $emp 4 begin @{id=$next.id;version=$next.version;archive=$key}}
 Expect-Denied {Invoke-Track $emp 4 completed @{archive='c751b5be-381b-48c1-a8a3-548fe31366b5'}}
 Expect-Denied {Invoke-Track ($emp+1) 4 completed @{archive=$key}}
 Set-TrackValue brand 0
 Expect-Denied {Invoke-Track $emp 4 completed @{archive=$key}}
 Set-TrackValue brand 29
 $tx.Rollback('review')
 Assert-Training ((Invoke-Track $emp 4 load @{}).id -eq $key) 'Original enrollment restored'
 'PASS: reassignment, completed media, exam restriction, isolation, rollback'
 $q.CommandText='UPDATE dbo.LearningPaths SET Paused=1 WHERE ID=@path'
 [void]$q.ExecuteNonQuery()
 Expect-Denied {Invoke-Track $emp 4 explore $argsPreview}
 'PASS: preview permissions, draft, published, paused and brand isolation'
 $all=Invoke-Track $admin 1 tracking @{filters=@{}}
 $yes=Invoke-Track $admin 1 tracking @{filters=@{linked='yes'}}
 $no=Invoke-Track $admin 1 tracking @{filters=@{linked='no'}}
 Assert-Training ($all.count -eq ($yes.count+$no.count) -and $all.rows.Count -le 20) 'Pagination and assignment'
 $filtered=Invoke-Track $admin 1 tracking @{filters=@{q='46';linked='yes';min='100';metric='done'}}
 Assert-Training ($filtered.count -eq 1 -and $filtered.rows[0].employee -eq $emp) 'Exact employee and completed progress'
 $x=Invoke-Track $admin 1 profile @{employee=$emp}
 Assert-Training ($x.person.events.Count -ge 15 -and $x.person.completed -eq 3 -and $x.person.status -eq 'done') 'Demo 46'
 $past='c751b5be-381b-48c1-a8a3-548fe31366b5'
 $archive=Invoke-Track $admin 1 profile @{employee=$emp;enrollment=$past}
 Assert-Training ($archive.person.status -eq 'closed' -and $archive.person.phase -eq 'pre' -and $archive.person.events.Count -ge 13 -and $archive.person.waiting -eq 172800 -and $archive.person.percent -eq 67) 'Historical record'
 if($no.count){
  $other=$no.rows[0].employee
  $empty=Invoke-Track $admin 1 profile @{employee=$other}
  Assert-Training ($empty.person.linked -eq 'no') 'Unlinked record'
  Expect-Denied {Invoke-Track $admin 1 profile @{employee=$other;enrollment=$past}}
 }
 $own=Invoke-Track $emp 4 profile @{employee='me';lang='en'}
 Assert-Training (($own|ConvertTo-Json -Depth 20) -notmatch '"questions"|"options"' -and $own.person.stages.Count -eq 2) 'Learner view'
 Expect-Denied {Invoke-Track $emp 4 tracking @{}}
 Expect-Denied {Invoke-Track $emp 4 profile @{employee=($emp+1)}}
 Expect-Denied {Invoke-Track $emp 4 exportTracking @{}}
 $q.CommandText='SELECT TOP 1 ID FROM UsersMembers WHERE Type=2 AND Brand_ID=29 AND IsActive=1 AND ISNULL(IsDeleted,0)=0 AND Branch_ID<>(SELECT Branch_ID FROM UsersMembers WHERE ID='+$emp+')'
 $mgr=[int]$q.ExecuteScalar()
 if($mgr){
  $list=Invoke-Track $mgr 2 tracking @{lang='en';filters=@{}}
  Assert-Training ($list.options.branch.Count -le 1) 'Branch limit'
  Expect-Denied {Invoke-Track $mgr 2 profile @{employee=$emp}}
  'PASS: branch scope'
 }else{'SKIP: branch not available'}
 $size=Invoke-Track $admin 1 exportTracking @{filters=@{linked='yes'}}
 Assert-Training ($size -gt 500) 'Excel'
 "PASS: tracking, profile, assignment counts and export. Total $($all.count), assigned $($yes.count), unassigned $($no.count)"
}catch{Write-Host $_.Exception.GetBaseException().StackTrace;throw $_.Exception.GetBaseException()}finally{$tx.Rollback();$c.Dispose()}
