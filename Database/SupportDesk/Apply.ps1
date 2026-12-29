param(
 [string]$ConfigPath=(Join-Path $PSScriptRoot '../../Portal/Web.config'),
 [string]$PortalRoot=(Join-Path $PSScriptRoot '../../Portal'),
 [switch]$RetireLegacy
)
$ErrorActionPreference='Stop'
$config=[xml][IO.File]::ReadAllText((Resolve-Path -LiteralPath $ConfigPath).Path)
$connectionString=[string]($config.configuration.connectionStrings.add | Where-Object name -eq 'Prosto_ERP_ConnectionConnection').connectionString
if([string]::IsNullOrWhiteSpace($connectionString)){throw 'Missing portal connection string.'}
$root=(Resolve-Path -LiteralPath $PortalRoot).Path
$db=[Data.SqlClient.SqlConnection]::new($connectionString)
$legacyPaths=[Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
$pendingFiles=[Collections.Generic.List[string]]::new()

function Run-SqlScript($cmd,[string]$name) {
 $sql=[IO.File]::ReadAllText((Join-Path $PSScriptRoot $name))
 foreach($batch in [regex]::Split($sql,'(?im)^GO\s*$')){
  if($batch.Trim()){$cmd.CommandText=$batch;[void]$cmd.ExecuteNonQuery()}
 }
}

try {
 $db.Open()
 $transaction=$db.BeginTransaction()
 try {
  $cmd=$db.CreateCommand()
  $cmd.Transaction=$transaction
  $cmd.CommandTimeout=120
  Run-SqlScript $cmd '001_Schema.sql'
  if($RetireLegacy){
   $cmd.CommandText="IF OBJECT_ID('dbo.Employee_Feedback_Attachments','U') IS NOT NULL SELECT FileName FROM dbo.Employee_Feedback_Attachments WITH(TABLOCKX,HOLDLOCK);"
   $old=$cmd.ExecuteReader()
   try {
    while($old.Read()){
     $name=[string]$old.GetValue(0)
     if($name -cmatch '^FileManager/EmployeeFeedback/[a-f0-9]{32}\.[a-z0-9]{1,5}$'){
      [void]$legacyPaths.Add((Join-Path $root $name))
     } elseif($name -match '^[\p{L}\p{N}_ .-]+\.[a-zA-Z0-9]{1,5}$'){
      foreach($folder in @('App_Data/EmployeeFeedback','FileManager/Employee_Feedback')){
       [void]$legacyPaths.Add((Join-Path (Join-Path $root $folder) $name))
      }
     }
    }
   } finally {$old.Dispose()}
   $cmd.CommandText="SELECT StoragePath FROM dbo.SupportAttachments;"
   $new=$cmd.ExecuteReader()
   try{while($new.Read()){[void]$legacyPaths.Remove((Join-Path $root $new.GetString(0)))}}finally{$new.Dispose()}
   Run-SqlScript $cmd '002_RetireLegacy.sql'
  }
  $transaction.Commit()
 } finally {if($transaction.Connection){$transaction.Rollback()}}
} finally {$db.Dispose()}

foreach($file in $legacyPaths){
 if(-not (Test-Path -LiteralPath $file -PathType Leaf)){continue}
 try{Remove-Item -LiteralPath $file -ErrorAction Stop}catch{$pendingFiles.Add($file)}
}
if($pendingFiles.Count){throw ('Database cutover completed. Remove the remaining legacy attachments: '+($pendingFiles -join ', '))}
if($RetireLegacy){'SupportDesk installed. Legacy feedback tables and referenced attachment files were removed.'}
else{'SupportDesk schema installed.'}
