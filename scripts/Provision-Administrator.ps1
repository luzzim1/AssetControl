$ErrorActionPreference = 'Stop'
$api = Join-Path $PSScriptRoot '../src/AssetControl.API'
$email = Read-Host 'E-mail do primeiro administrador'
$name = Read-Host 'Nome do administrador'
$password = Read-Host 'Senha (mínimo 12 caracteres, maiúscula, minúscula, número e símbolo)' -AsSecureString
try {
    $env:Provision__Email = $email
    $env:Provision__Name = $name
    $env:Provision__Password = [System.Net.NetworkCredential]::new('', $password).Password
    dotnet run --project $api --no-launch-profile -- --provision-admin
    if ($LASTEXITCODE) { throw 'Falha no provisionamento. Nenhuma senha fixa é criada.' }
} finally {
    Remove-Item Env:Provision__Email,Env:Provision__Name,Env:Provision__Password -ErrorAction SilentlyContinue
    $password.Dispose()
}
