param([string]$OutputFile)
. "$PSScriptRoot\Test-Policies.ps1"
foreach($best in $true,$false){
 $sample=[Newtonsoft.Json.Linq.JObject]::Parse($contentOriginal)
 $s=$sample['stages'][0]
 $b=$s['post']
 $b['bestScore']=$best
 $b['noBack']=$true
 $b['tries']=3
 $b['mix']=$false
 $b['count']=2
 $b['wait']=0
 $b['questions'].Add($b['questions'][0].DeepClone())
 $b['questions'][1]['ar']=[Newtonsoft.Json.Linq.JValue]::new('Other')
 $s['practicalTries']=1
 $s['evidenceRequired']=$true
 $s['retryFailed']=$true
 $content=$sample.ToString()
 $state=$runType::Initial()
 $state['phase']=[Newtonsoft.Json.Linq.JValue]::new('post')
 $r=New-TrainingRun 1 $state
 foreach($n in 1,0,2){
  $r.BeginExam()
  $r.Answer(0,[int]($n -eq 0))
  $r.Answer(1,[int]($n -lt 2))
  Assert-TrainingBlocked {$r.Answer(0,0)}
  $r.FinishExam()
  $st=Read-TrainingStatus $r
  Assert-Training ($st.feedback.score -eq $n*50) 'Per attempt'
  $expected=if($best -and $n -eq 0){50}else{$n*50}
  Assert-Training ($st.feedback.recordedScore -eq $expected) 'Best vs latest'
 }
 $r.Evaluate([Newtonsoft.Json.Linq.JArray]::Parse('[false,true]'))
 Assert-Training ((Read-TrainingStatus $r).phase -eq 'pending' -and $r.Status() -eq 'limit') 'Practical lock'
 Assert-Training ([bool]$viewType::Practical($r)['evidenceRequired']) 'Proof'
 $r.ExtraAttempt()
 $r.Evaluate([Newtonsoft.Json.Linq.JArray]::Parse('[true,false]'))
 Assert-Training ((Read-TrainingStatus $r).phase -eq 'pre') 'Retained marks'
}
'PASS best, latest, no back, practical limit, evidence requirement and retained marks'
$cases=0
$views=[System.Collections.Generic.List[string]]::new()
$handler=[CRM.TrainingHandler]::new()
$summaryMethod=$handler.GetType().GetMethod('Summarize',[Reflection.BindingFlags]'NonPublic,Instance')
$rowSet=[System.Data.DataTable]::new()
foreach($k in 'Progress','Phase','AssignedUtc','ClosedUtc','UpdatedUtc','changed','Paused','Revision','PathID'){[void]$rowSet.Columns.Add($k,[object])}
$row=$rowSet.NewRow()
$row['AssignedUtc']=$row['UpdatedUtc']=[datetime]::UtcNow
$row['changed']=$row['Paused']=$false
$row['Revision']=1
$row['PathID']=[guid]::NewGuid()
$events=[System.Collections.Generic.List[System.Data.DataRow]]::new()
$bounds=[Newtonsoft.Json.Linq.JArray]::Parse($levels)
function Capture-State($r,$n){
 $row['Progress']=$state.ToString()
 $row['Phase']=$r.Status()
 $out=[Newtonsoft.Json.Linq.JObject]::new()
 $summaryMethod.Invoke($handler,@($out,$row,$sample,$bounds,$events,$true,[bool]($bits -band 4)))
 Assert-Training ([int]$out['percent'] -eq [math]::Round(100*$n/3)) 'Profile percentage'
 $expectedChecks=3-[int][bool]($bits -band 1)-2*[int][bool]($bits -band 2)
 Assert-Training ([int]$out['requiredChecks'] -eq $expectedChecks) 'Assessment total'

 if(!$OutputFile){return}
 $stateJson=$runType.GetMethod('PublicState',[Reflection.BindingFlags]'NonPublic,Instance').Invoke($r,$null)
 $pr=$viewType::Practical($r)
 if(!$pr){$pr='null'}
 $views.Add('{"count":'+$n+',"state":'+$stateJson.ToString()+',"path":'+$viewType::Details($r).ToString()+',"practical":'+$pr.ToString()+'}')
}
$modes='required','optional','off'
foreach($pre in $modes){foreach($post in $modes){foreach($quick in $modes){foreach($bits in 0..7){
 $sample=[Newtonsoft.Json.Linq.JObject]::Parse($contentOriginal)
 $sample['noPlacement']=$true
 $sample['startLevel']=[Newtonsoft.Json.Linq.JValue]::new([string]$level1)
 $sample['noPractical']=[bool]($bits -band 1)
 $sample['noReview']=[bool]($bits -band 4)
 foreach($s in $sample['stages']){
  $s['noPractical']=[bool]($bits -band 2)
  $s['freeOrder']=[bool]($bits -band 4)
  $s['pre']['mode']=[Newtonsoft.Json.Linq.JValue]::new($pre)
  $s['post']['mode']=[Newtonsoft.Json.Linq.JValue]::new($post)
  foreach($m in $s['materials']){$m['post']['mode']=[Newtonsoft.Json.Linq.JValue]::new($quick)}
 }
 $content=$sample.ToString()
 $state=$runType::Initial()
 $r=New-TrainingRun 1 $state
 $r.StartFixed()
 $n=0
 $now=5
 $phases=@()
 for($i=0;$i -lt 20;$i++){
  $phase=[string]$state['phase']
  $phases+=$phase
  Capture-State $r $n
  if($phase -eq 'done'){break}
  if($phase -eq 'watch'){
   if($bits -band 4 -and [int]$state['s'] -eq 1 -and $n -eq 1){$r.ChooseMaterial(1)}
   $r.Watch(0,10,$true,$false)
   $now+=10
   $r=New-TrainingRun $now $state
   $r.Watch(10,10,$false,$true)
   if($quick -eq 'off'){$n++}
  }elseif($phase -in 'pending','final'){
   $r.Evaluate([Newtonsoft.Json.Linq.JArray]::Parse('[true,true]'))
  }else{
   $mode=@{pre=$pre;post=$post;quick=$quick}[$phase]
   if($mode -eq 'optional'){$r.SkipExam()}else{
    Assert-Training ($mode -eq 'required') "Disabled $phase"
    $r.BeginExam()
    $r.Answer(0,0)
    $r.FinishExam()
   }
   if($phase -eq 'quick'){$n++}
  }
 }
 Assert-Training ($phase -eq 'done' -and $n -eq 3) "Incomplete $phases"
 foreach($k in 'pre','post','quick','pending','final'){
  $expected=@{pre=1;post=2;quick=3;pending=2;final=1}[$k]
  if(@{pre=$pre;post=$post;quick=$quick}[$k] -eq 'off' -or ($k -eq 'pending' -and ($bits -band 2)) -or ($k -eq 'final' -and ($bits -band 1))){$expected=0}
  Assert-Training (@($phases -eq $k).Count -eq $expected) "$k $phases"
 }
 $cases++
}}}}
if($OutputFile){[IO.File]::WriteAllText($OutputFile,('['+($views -join ',')+']'))}
"PASS $cases synthetic employee journeys, $($views.Count) views"
