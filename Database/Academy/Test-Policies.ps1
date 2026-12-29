. "$PSScriptRoot\Test-Training.ps1"
$content=$contentOriginal
$sample=[Newtonsoft.Json.Linq.JObject]::Parse($content)
$sample['noPlacement']=$true
$sample['startLevel']=[Newtonsoft.Json.Linq.JValue]::new([string]$level2)
$sample['noPractical']=$true
foreach($s in $sample['stages']){
 $s['noPractical']=$true
 $s['pre']['mode']=[Newtonsoft.Json.Linq.JValue]::new('off')
 $s['post']['mode']=[Newtonsoft.Json.Linq.JValue]::new('off')
 foreach($m in $s['materials']){$m['post']['mode']=[Newtonsoft.Json.Linq.JValue]::new('off')}
}
$sample['stages'][0]['mandatory']=$true
$sample['stages'][0]['materials'][0]['post']['mode']=[Newtonsoft.Json.Linq.JValue]::new('optional')
$content=$sample.ToString()
$state=$runType::Initial()
$r=New-TrainingRun 1 $state
Assert-TrainingBlocked {$r.BeginExam()}
$r.StartFixed()
Assert-Training ((Read-TrainingStatus $r).s -eq 0) 'Required stage bypass'
Assert-TrainingBlocked {$r.SkipExam()}
$r.Watch(0,10,$true,$false)
$r=New-TrainingRun 6 $state
$r.Watch(10,10,$false,$true)
Assert-Training ((Read-TrainingStatus $r).phase -eq 'watch') 'Seek ahead'
$r=New-TrainingRun 11 $state
$r.Watch(10,10,$false,$true)
Assert-Training ((Read-TrainingStatus $r).policy.optionalExam) 'Optional quick'
$r.SkipExam()
Assert-Training ((Read-TrainingStatus $r).s -eq 1) 'Next stage'
foreach($n in 20,40){
 $r=New-TrainingRun $n $state
 $r.Watch(0,10,$true,$false)
 $r=New-TrainingRun ($n+10) $state
 $r.Watch(10,10,$false,$true)
}
Assert-Training ((Read-TrainingStatus $r).phase -eq 'done') 'Disabled practical'
Assert-TrainingBlocked {$r.SkipExam()}
'PASS: required stage, fixed start, full video, skipped quiz and disabled tests'
