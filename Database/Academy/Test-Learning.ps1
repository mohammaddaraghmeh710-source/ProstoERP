# Run with Windows PowerShell after building Portal. Uses only synthetic in-memory data.
$ErrorActionPreference='Stop'
$bin=Resolve-Path "$PSScriptRoot\..\..\Portal\bin"
Add-Type -AssemblyName System.Web
foreach ($dll in 'Newtonsoft.Json','CRM') { [void][Reflection.Assembly]::LoadFrom("$bin\$dll.dll") }
$rules=[CRM.LearningHandler].Assembly.GetType('CRM.LearningRules')
$arabic=[string][char]0x645+[char]0x633+[char]0x627+[char]0x631
$level=[guid]::NewGuid().ToString()
$levels=[Newtonsoft.Json.Linq.JArray]::Parse("[{id:'$level',ar:'$arabic',en:'Test',min:0,color:'#123456'}]")
$rules.GetMethod('ExpandLevelRanges').Invoke($null,[object[]](,$levels))
$rules.GetMethod('CheckLevels').Invoke($null,[object[]](,$levels))
function Test-LevelRanges([int[]]$bounds,[bool]$valid) {
  $items=[Newtonsoft.Json.Linq.JArray]::new()
  for ($i=0; $i -lt $bounds.Length; $i+=2) {
    $items.Add([Newtonsoft.Json.Linq.JObject]::Parse("{id:'$([guid]::NewGuid())',ar:'$arabic $i',en:'Test $i',min:$($bounds[$i]),max:$($bounds[$i+1]),color:'#123456'}"))
  }
  try { $rules.GetMethod('CheckLevels').Invoke($null,[object[]](,$items)) }
  catch {
    if ($valid -or $_.Exception.GetBaseException() -isnot [ArgumentException]) {throw $_.Exception.GetBaseException()}
    return
  }
  if (!$valid) {throw 'Invalid level ranges accepted'}
}
Test-LevelRanges @(0,50,51,70,71,100) $true
Test-LevelRanges @(0,50,50,70,71,100) $false
Test-LevelRanges @(0,50,52,70,71,100) $false
Test-LevelRanges @(0,50,51,49,50,100) $false
Test-LevelRanges @(1,50,51,100) $false
Test-LevelRanges @(0,99) $false
$asset=[guid]::NewGuid().ToString()
$basic="ar:'$arabic',en:'Demo',descar:'<p>$arabic</p>',descen:'<p>Intro</p>',goals:[{ar:'$arabic',en:'Goal'}],outcomes:[{ar:'$arabic',en:'Outcome'}],allowedCriticalErrors:0,days:5,assessor:'2',pass:70,checks:[{ar:'$arabic',en:'Test',weight:100,critical:true}]"
$bank="{count:1,tries:2,minutes:15,wait:0,pass:70,mix:false,questions:[{ar:'$arabic',en:'Q',weight:50,kind:'single',difficulty:'easy',options:[{ar:'$arabic',en:'Yes',correct:true},{ar:'$arabic 2',en:'No',correct:false}]}]}"
$path="{pos:1,$basic,video:{id:'$asset'},stages:[{$basic,id:'$([guid]::NewGuid())',level:'$level',pre:$bank,post:$bank,materials:[{id:'$([guid]::NewGuid())',ar:'$arabic',en:'Lesson',video:{id:'$asset'},files:[],post:$bank}]}]}"
function Test-LearningContent([string]$json,[bool]$publish,[bool]$valid) {
  $doc=[Newtonsoft.Json.Linq.JObject]::Parse($json)
  $args2=[object[]]::new(3)
  $args2[0]=$doc
  $args2[1]=$levels
  $args2[2]=$publish
  try { $refs=$rules.GetMethod('CheckPath').Invoke($null,$args2) }
  catch {
    if ($valid -or $_.Exception.GetBaseException() -isnot [ArgumentException]) {throw $_.Exception.GetBaseException()}
    return
  }
  if ($doc.SelectToken('stages[0].materials[0].optional') -ne $null) {throw 'Legacy optional flag retained'}
  if (!$valid) { throw 'Invalid content accepted' }
  if ($publish -and $refs.Count -ne 2) {throw 'Asset count'}
}
Test-LearningContent $path $true $true
Test-LearningContent ($path.Replace('allowedCriticalErrors:0','allowedCriticalErrors:1')) $true $true
Test-LearningContent ($path.Replace('allowedCriticalErrors:0','allowedCriticalErrors:2')) $true $false
Test-LearningContent ($path.Replace("kind:'single'","kind:'multi'")) $true $false
Test-LearningContent ($path.Replace("goals:[{ar:'$arabic',en:'Goal'}]","goals:[]")) $true $false
Test-LearningContent ($path.Replace('correct:false','correct:true')) $true $false
Test-LearningContent ($path.Replace('weight:100','weight:99')) $true $false
Test-LearningContent ($path.Replace('count:1','count:2')) $true $false
Test-LearningContent ($path.Replace('weight:50','weight:0')) $true $false
Test-LearningContent ($path.Replace('correct:true','correct:false')) $true $false
Test-LearningContent ($path.Replace("video:{id:'$asset'},",'')) $true $false
Test-LearningContent ($path.Replace("video:{id:'$asset'},",'')) $false $true
$legacy=$path.Replace('files:[]','optional:true,files:[]')
Test-LearningContent $legacy $true $true
Test-LearningContent $legacy $false $true
$emptyStage=[Newtonsoft.Json.Linq.JObject]::Parse($path)
$emptyStage.SelectToken('stages[0].materials').RemoveAll()
Test-LearningContent ($emptyStage.ToString()) $true $false
Test-LearningContent ($path.Replace("level:'$level'","level:'unknown'")) $true $false
'PASS: level, draft and publication checks'
