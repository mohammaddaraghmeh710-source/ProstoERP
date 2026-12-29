# Run with Windows PowerShell after building Portal. Synthetic records only.
$ErrorActionPreference='Stop'
$bin=Resolve-Path "$PSScriptRoot\..\..\Portal\bin"
Add-Type -AssemblyName System.Web
foreach ($dll in 'Newtonsoft.Json','CRM') { [void][Reflection.Assembly]::LoadFrom("$bin\$dll.dll") }
$runType=[CRM.TrainingHandler].Assembly.GetType('CRM.LearningRun')
$viewType=[CRM.TrainingHandler].Assembly.GetType('CRM.LearningView')
$level1=[guid]::NewGuid().ToString()
$level2=[guid]::NewGuid().ToString()
$video=[guid]::NewGuid().ToString()
$other=[guid]::NewGuid().ToString()
$levels="[ {id:'$level1',ar:'مبتدئ',en:'Beginner',min:0,max:50},{id:'$level2',ar:'متقدم',en:'Advanced',min:51,max:100} ]"
$base="ar:'تجربة',en:'Sample',descar:'Description',days:3,goals:[{ar:'الهدف'}],outcomes:[{ar:'النتيجة'}],assessor:'1',pass:70,allowedCriticalErrors:0,checks:[{ar:'بند',weight:10,critical:true},{ar:'بند ثان',weight:90,critical:false}]"
$bank="{count:1,pass:70,tries:1,minutes:1,wait:2,shuffle:false,show:false,mix:true,easy:1,medium:0,hard:0,questions:[{ar:'Test',weight:25,difficulty:'easy',options:[{ar:'A',correct:true},{ar:'B',correct:false}]}]}"
$unit="ar:'مادة',files:[],post:$bank"
$stage="$base,pre:$bank,post:$bank"
$content="{$base,stages:[{$stage,level:'$level1',materials:[{$unit,video:{id:'$video'}}]},{$stage,level:'$level2',materials:[{$unit,video:{id:'$other'}},{$unit,video:{id:'$video'}}]}]}"
function Assert-Training($ok,$message){if(!$ok){throw $message}}
function New-TrainingRun([long]$clock,$state){
 $constructor=$runType.GetConstructors()[0]
 $constructor.Invoke(@([Newtonsoft.Json.Linq.JObject]::Parse($content),[Newtonsoft.Json.Linq.JArray]::Parse($levels),$state,$clock))
}
function Read-TrainingStatus($run){
 $result=$runType.GetMethod('PublicState',[Reflection.BindingFlags]'NonPublic,Instance').Invoke($run,$null)
 $json=$result.ToString()
 Assert-Training ($json -notmatch '"correct"|"questions"|"assessor"') "Private fields returned"
 $json | ConvertFrom-Json
}
function Assert-TrainingBlocked([scriptblock]$action){
 try{& $action}catch{if($_.Exception.GetBaseException() -is [ArgumentException]){return};throw}
 throw 'Invalid action was accepted'
}
$state=$runType::Initial()
$run=New-TrainingRun 100 $state
Assert-Training (-not $viewType::CanRead($run,$video)) 'Locked asset'
$doc=[Newtonsoft.Json.Linq.JObject]::Parse($content)
$pathIntro=[guid]::NewGuid().ToString()
$stepIntro=[guid]::NewGuid().ToString()
$doc['video']=[Newtonsoft.Json.Linq.JObject]::Parse("{id:'$pathIntro'}")
$doc['stages'][1]['video']=[Newtonsoft.Json.Linq.JObject]::Parse("{id:'$stepIntro'}")
Assert-Training ($viewType::IntroAsset($doc,$pathIntro) -and $viewType::IntroAsset($doc,$stepIntro)) 'Intro allowlist'
Assert-Training (!$viewType::IntroAsset($doc,$video) -and !$viewType::IntroAsset($doc,$other)) 'Lesson blocked'
$outline=$viewType::Explore($doc,[Newtonsoft.Json.Linq.JArray]::Parse($levels)).ToString()
Assert-Training ($outline.Contains($stepIntro) -and $outline.Contains($pathIntro) -and !$outline.Contains($video) -and $outline -notmatch 'questions|checks|files|correct') 'Public outline only'
Assert-TrainingBlocked {$run.FinishExam()}
$run.BeginExam()
$preview=Read-TrainingStatus $run
Assert-Training ($preview.exam.items.Count -eq 2 -and $preview.exam.deadline -eq 220) 'Placement policy'
$run.Answer(0,0)
Assert-TrainingBlocked {$run.FinishExam()}
$run.Answer(1,1)
$run.FinishExam()
$preview=Read-TrainingStatus $run
Assert-Training ($preview.phase -eq 'watch' -and $preview.start -eq 0 -and $preview.feedback.score -eq 50) 'Placement boundary'
Assert-Training ($viewType::CanRead($run,$video) -and !$viewType::CanRead($run,$other)) 'Lesson gate'
Assert-TrainingBlocked {$run.BeginExam()}
$halfState=$state.DeepClone()
$half=New-TrainingRun 100 $halfState
$half.Watch(0,60,$true,$false)
$half=New-TrainingRun 130 $halfState
$half.Watch(30,60,$false,$false)
$half=New-TrainingRun 140 $halfState
$halfView=Read-TrainingStatus $half
Assert-Training ($halfView.phase -eq 'watch' -and $halfView.pct.'0-0' -eq 50 -and $halfView.pos.'0-0' -eq 30) '30 of 60 should persist at 50 percent'
Assert-TrainingBlocked {$half.BeginExam()}
$run.Watch(10,10,$true,$true)
Assert-Training ((Read-TrainingStatus $run).phase -eq 'watch') 'Seek bypass'
$run=New-TrainingRun 112 $state
$run.Watch(10,10,$false,$true)
$run.BeginExam()
$run.Answer(0,1)
$run.FinishExam()
Assert-TrainingBlocked {$run.BeginExam()}
Assert-Training ($run.Status() -eq 'limit') 'Attempt limit'
$run.ExtraAttempt()
$run.BeginExam()
$run.Answer(0,0)
$run.FinishExam()
Assert-Training ((Read-TrainingStatus $run).phase -eq 'post') 'Post exam'
$run.BeginExam()
$run.Answer(0,0)
$run.FinishExam()
$run.Evaluate([Newtonsoft.Json.Linq.JArray]::Parse('[false,true]'))
Assert-Training ((Read-TrainingStatus $run).phase -eq 'pending') 'Critical failure blocked'
$run.Evaluate([Newtonsoft.Json.Linq.JArray]::Parse('[true,true]'))
Assert-Training ((Read-TrainingStatus $run).phase -eq 'pre') 'Next stage'
Assert-TrainingBlocked {$run.Evaluate([Newtonsoft.Json.Linq.JArray]::Parse('[true,true]'))}
$run.BeginExam()
$run.Answer(0,1)
$run.FinishExam()
foreach($n in 1,2){
 $run.Watch(0,10,$true,$false)
 $run=New-TrainingRun (112+12*$n) $state
 $run.Watch(10,10,$false,$true)
 $run.BeginExam()
 $run.Answer(0,0)
 $run.FinishExam()
}
$run.BeginExam()
$run.Answer(0,0)
$run.FinishExam()
$run.Evaluate([Newtonsoft.Json.Linq.JArray]::Parse('[true,true]'))
Assert-Training ((Read-TrainingStatus $run).phase -eq 'final') 'Final evaluation required'
$run.Evaluate([Newtonsoft.Json.Linq.JArray]::Parse('[true,true]'))
Assert-Training ((Read-TrainingStatus $run).phase -eq 'done') 'Complete'
Assert-Training ($viewType::CanRead($run,$video) -and $viewType::CanRead($run,$other)) 'Completed legacy release permits review'
$blockedReview=$content
$content=$content.Replace("stages:[","noReview:true,stages:[")
$lockedRun=New-TrainingRun 999 $state
Assert-Training (-not $viewType::CanRead($lockedRun,$video)) 'Disabled review blocks lesson'
$content=$blockedReview
$run=New-TrainingRun 100 ($runType::Initial())
$run.BeginExam()
$run.Answer(0,0)
$run.Answer(1,0)
$run.FinishExam()
$preview=Read-TrainingStatus $run
Assert-Training ($preview.start -eq 1 -and $preview.passed.Count -eq 0 -and $viewType::CanRead($run,$video)) 'Placement review'
$state=$runType::Initial()
$run=New-TrainingRun 100 $state
$run.BeginExam()
$run=New-TrainingRun 222 $state
Assert-Training ($run.Expired()) 'Timeout'
Assert-TrainingBlocked {$run.Answer(0,0)}
$run.FinishExam()
Assert-Training ((Read-TrainingStatus $run).phase -eq 'new') 'Timed out diagnostic must not unlock'
$contentOriginal=$content
$weighted=$bank.Replace("weight:25","weight:75").Replace("ar:'Test'","ar:'Heavy'")
$content=$content.Replace("pre:$bank,post:$bank,level:'$level1'","pre:$weighted,post:$bank,level:'$level1'")
$run=New-TrainingRun 100 ($runType::Initial())
$run.BeginExam()
$items=(Read-TrainingStatus $run).exam.items
for($i=0;$i -lt 2;$i++){ $run.Answer($i,[int]($items[$i].q -ne 'Heavy')) }
$run.FinishExam()
Assert-Training ((Read-TrainingStatus $run).feedback.score -eq 75) 'Weighted scoring'
$content=$contentOriginal
$mp4=[IO.Path]::GetTempFileName()
try{
 [IO.File]::WriteAllBytes($mp4,[byte[]](0,0,0,36,109,111,111,118,0,0,0,28,109,118,104,100,0,0,0,0,0,0,0,0,0,0,0,0,0,0,3,232,0,0,39,16))
 Assert-Training ($viewType::Duration($mp4) -eq 10) 'MP4 timescale'
} finally { [IO.File]::Delete($mp4) }
'Training state machine passed'
