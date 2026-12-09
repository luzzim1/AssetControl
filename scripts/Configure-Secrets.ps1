$ErrorActionPreference = 'Stop'
$api = Join-Path $PSScriptRoot '../src/AssetControl.API'
Write-Host 'Informe a conexão da identidade SQL de execução, com permissões limitadas. Não use sa nem sysadmin.'
$connection = Read-Host 'Connection string de execução' -AsSecureString
try {
    $settings = @{
        'ConnectionStrings:Default' = [System.Net.NetworkCredential]::new('', $connection).Password
        'Jwt:SigningKey' = [Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
    }
    $settings | ConvertTo-Json | dotnet user-secrets set --project $api
    if ($LASTEXITCODE) { throw 'Falha ao gravar User Secrets.' }
    Write-Host 'Secrets configurados fora do repositório. A chave JWT foi gerada aleatoriamente.'
} finally { $connection.Dispose(); if ($settings) { $settings.Clear() } }
