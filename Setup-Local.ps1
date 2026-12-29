[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^[\w.()\\,-]+$')][string]$Server,
    [Parameter(Mandatory)][ValidatePattern('^[\w][\w .-]*$')][string]$Database
)
$ErrorActionPreference = 'Stop'
function New-LocalToken {
    $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
    try {
        $bytes = New-Object byte[] 32
        $rng.GetBytes($bytes)
        return [BitConverter]::ToString($bytes).Replace('-', '')
    } finally { $rng.Dispose() }
}

$files = @(
    'Portal/Web.config'
    'Prosto_ERP_API/Web.config'
    'Prosto_ERP_API/Authentication/AuthenticationAttribute.cs'
    'Prosto_ERP_ClassLibrary/app.config'
    'Prosto_ERP_ClassLibrary/My Project/Settings.settings'
    'Prosto_ERP_ClassLibrary/My Project/Settings.Designer.vb'
)
$storage = Join-Path $PSScriptRoot 'Portal\FileManager'
$secret = New-LocalToken
$values = @{
    'PasswordReset.ApiBaseUrl' = 'http://localhost:3001/'
    'AttendanceApi.BaseUrl' = 'http://localhost:3001/'
    'PasswordReset.BasicUsername' = 'local-portal'
    'PasswordReset.BasicPassword' = $secret
    'PasswordReset.HashKey' = New-LocalToken
    'MobileApi.AssetBaseUrl' = 'http://localhost:52219/'
    'MobileApi.CorrespondenceStoragePath' = Join-Path $storage 'Correspondence'
    'MobileApi.FeedbackStoragePath' = Join-Path $storage 'EmployeeFeedback'
}
$pending = @{}
foreach ($file in $files) {
    $path = Join-Path $PSScriptRoot $file
    if (Test-Path -LiteralPath $path) { throw "Existing configuration: $file. Use a fresh checkout or configure manually." }
    $source = [IO.File]::ReadAllText("$path.example").Replace('YOUR_SERVER',$Server).Replace('YOUR_DATABASE',$Database)
    if ($file.EndsWith('Web.config')) {
        $xml = [xml]::new()
        $xml.PreserveWhitespace = $true
        $xml.LoadXml($source)
        foreach ($entry in $xml.configuration.appSettings.add) {
            if ($values.ContainsKey($entry.key)) { $entry.SetAttribute('value', $values[$entry.key]) }
        }
        $source = $xml.OuterXml
    } elseif ($file.EndsWith('.cs')) {
        $source = $source.Replace('REPLACE_WITH_LOCAL_USERNAME','local-portal').Replace('REPLACE_WITH_LOCAL_SECRET',$secret)
    }
    $pending[$path] = $source
}
$hr = Join-Path $storage 'HRRequests'
[void][IO.Directory]::CreateDirectory($hr)
$guard = Join-Path $hr 'web.config'
if (!(Test-Path -LiteralPath $guard)) {
    $pending[$guard] = '<configuration><system.web><authorization><deny users="*" /></authorization></system.web><system.webServer><handlers><clear /></handlers></system.webServer></configuration>'
}
foreach ($path in $pending.Keys) {
    [IO.File]::WriteAllText($path, $pending[$path], [Text.UTF8Encoding]::new($true))
}
Write-Host 'Local configuration created. Restore NuGet packages and build ERP_Prosto.sln.'
