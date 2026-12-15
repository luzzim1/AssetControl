$ErrorActionPreference = 'Stop'

$secretPath = Join-Path $env:APPDATA 'Microsoft/UserSecrets/AssetControl-Local-Development/secrets.json'
if (-not (Test-Path -LiteralPath $secretPath)) {
    throw 'Os User Secrets locais do AssetControl não foram encontrados.'
}

$settings = Get-Content -LiteralPath $secretPath -Raw | ConvertFrom-Json
$password = $settings.'LocalSetup:AdministratorPassword'
if ([string]::IsNullOrWhiteSpace($password)) {
    throw 'A senha inicial não está mais nos User Secrets. Use a senha definida na sua conta.'
}

try {
    Set-Clipboard -Value $password
    Write-Host 'Senha inicial copiada. Cole no login, altere-a em Minha conta e limpe a área de transferência.'
} finally {
    $password = $null
    $settings = $null
}
