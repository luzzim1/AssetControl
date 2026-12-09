param([string]$Server = 'localhost')
$ErrorActionPreference = 'Stop'
$database = 'AssetControl_Tests_Schema_' + [guid]::NewGuid().ToString('N')
if ($database -notmatch '^AssetControl_Tests_Schema_[a-f0-9]{32}$') { throw 'Invalid test database name.' }
$created = $false
try {
    & sqlcmd -S $Server -E -C -I -b -Q "IF DB_ID(N'$database') IS NOT NULL THROW 51000, 'Refusing to reuse database', 1; CREATE DATABASE [$database];"
    if ($LASTEXITCODE) { throw 'Failed to create exclusive test database.' }
    $created = $true
    & sqlcmd -S $Server -d $database -E -C -I -b -i (Join-Path $PSScriptRoot 'schema.sql')
    if ($LASTEXITCODE) { throw 'Schema creation failed.' }
    & sqlcmd -S $Server -d $database -E -C -I -b -i (Join-Path $PSScriptRoot 'verify-schema.sql')
    if ($LASTEXITCODE) { throw 'Relational checks failed.' }
} finally {
    # Delete only the unique database created by this invocation, even if a check fails.
    if ($created -and $database -match '^AssetControl_Tests_Schema_[a-f0-9]{32}$') {
        & sqlcmd -S $Server -E -C -I -b -Q "ALTER DATABASE [$database] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$database];"
        if ($LASTEXITCODE) { Write-Warning "Cleanup failed for $database. Remove this disposable test database manually." }
    }
}
