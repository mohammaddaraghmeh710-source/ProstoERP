param(
    [Parameter(Mandatory)][string]$PortalRoot
)
$ErrorActionPreference = 'Stop'
$portal = (Resolve-Path -LiteralPath $PortalRoot).Path
$folder = Join-Path $portal 'App_Data/SystemGuideMedia'
[void][IO.Directory]::CreateDirectory($folder)
[xml]$config = Get-Content -LiteralPath (Join-Path $portal 'Web.config') -Raw
$setting = $config.configuration.connectionStrings.add |
    Where-Object name -eq 'Prosto_ERP_ConnectionConnection'
$db = [System.Data.SqlClient.SqlConnection]::new($setting.connectionString)
$moved = 0
try {
    $db.Open()
    while ($true) {
        $tx = $db.BeginTransaction()
        try {
            $command = $db.CreateCommand()
            $command.Transaction = $tx
            $command.CommandText = 'SELECT TOP (1) ID, Payload FROM dbo.SystemGuideMedia WITH (UPDLOCK, HOLDLOCK) WHERE StorageKey IS NULL ORDER BY ID'
            $reader = $command.ExecuteReader([System.Data.CommandBehavior]::SequentialAccess)
            try {
                if (!$reader.Read()) { break }
                $id = $reader.GetInt32(0)
                $key = [guid]::NewGuid().ToString('N')
                $path = Join-Path $folder $key
                $inputStream = $reader.GetStream(1)
                try {
                    $outputStream = [IO.File]::Open($path, 'CreateNew', 'Write', 'None')
                    try {
                        $inputStream.CopyTo($outputStream)
                        $outputStream.Flush($true)
                    } finally { $outputStream.Dispose() }
                } finally { $inputStream.Dispose() }
            } finally { $reader.Dispose() }
            $command.CommandText = 'UPDATE dbo.SystemGuideMedia SET StorageKey=@key, Payload=NULL WHERE ID=@id AND StorageKey IS NULL AND DATALENGTH(Payload)=@length'
            [void]$command.Parameters.Add('@key', [System.Data.SqlDbType]::Char, 32)
            $command.Parameters['@key'].Value = $key
            [void]$command.Parameters.Add('@id', [System.Data.SqlDbType]::Int)
            $command.Parameters['@id'].Value = $id
            [void]$command.Parameters.Add('@length', [System.Data.SqlDbType]::BigInt)
            $command.Parameters['@length'].Value = (Get-Item -LiteralPath $path).Length
            if ($command.ExecuteNonQuery() -ne 1) { throw "Could not verify copied attachment $id" }
            $tx.Commit()
            $moved++
        } finally { $tx.Dispose() }
    }
} finally { $db.Dispose() }
Write-Output "Moved $moved attachments to $folder"
