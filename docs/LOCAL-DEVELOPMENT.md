# Desenvolvimento local

Este guia é público e genérico. Detalhes da instalação da máquina e o procedimento específico de reversão SQL foram preservados em `.local/security-audit-2026-12-14/private-document-backups/LOCAL-DEVELOPMENT.md`, fora do Git. Não publique essa pasta.

## Pré-requisitos

- SDK .NET 10 compatível com `global.json`.
- Runtimes .NET e ASP.NET Core atualizados e suportados para execução local. Na revisão de 14/12/2026, o patch corrigido da linha 10 é **10.0.16**; verifique patches posteriores nos [downloads oficiais](https://dotnet.microsoft.com/en-us/download/dotnet/10.0). A seleção do SDK por `global.json` não instala runtimes. O projeto distribui somente fontes, sem instaladores; nenhuma alteração administrativa é executada por esta revisão.
- SQL Server de desenvolvimento e banco novo exclusivo do AssetControl.
- Certificado HTTPS de desenvolvimento confiável. Use o procedimento oficial do .NET; não ignore falhas TLS.

## Separar operação e execução

Antes da configuração, execute `dotnet restore`, `dotnet tool restore` e `dotnet build` na raiz da solução. Nenhum comando deste guia autoriza alterações globais na instância SQL ou nas políticas do Windows.

Migrations usam uma identidade de operação. A API usa outra identidade, limitada ao banco exclusivo, sem `sysadmin`, `db_owner` ou DDL. Revise `scripts/runtime-permissions.sql` e vincule somente a conta dedicada. Use autenticação Windows de baixo privilégio ou uma identidade SQL apropriada à política da instância. Não altere configurações globais sem uma decisão explícita do responsável.

Configure a conexão de operação somente no processo do terminal e confira o modelo antes de aplicar migrations:

```powershell
$env:ConnectionStrings__Default = 'Server=localhost;Database=AssetControl;Integrated Security=True;Encrypt=True;TrustServerCertificate=True'
dotnet tool restore
dotnet ef migrations has-pending-model-changes --project src/AssetControl.Infrastructure --startup-project src/AssetControl.API --configuration Debug
dotnet ef database update --project src/AssetControl.Infrastructure --startup-project src/AssetControl.API --configuration Debug
Remove-Item Env:ConnectionStrings__Default
```

O destino deve ser o banco novo escolhido pelo operador, nunca um banco de terceiros. `TrustServerCertificate=True` é uma concessão somente ao SQL local com certificado de desenvolvimento; produção exige certificado confiável e validação da cadeia.

## Secrets e administrador

```powershell
./scripts/Configure-Secrets.ps1
./scripts/Provision-Administrator.ps1
```

Informe a conexão da conta de execução, não a de operação. A chave JWT é gerada criptograficamente. O provisionamento lê a senha de forma oculta, usa Identity e recusa um segundo administrador inicial. User Secrets não é um cofre criptografado: proteja a conta do sistema operacional.

A senha inicial deve ter pelo menos 12 caracteres, com maiúscula, minúscula, número e símbolo. O script de provisionamento passa os dados somente ao processo filho e limpa as variáveis ao terminar. O comando cria os três perfis e o primeiro administrador em transação; contas seguintes são criadas por um administrador autenticado no módulo Usuários. Não existe senha padrão.

O script de secrets lê a conexão de forma oculta e envia a configuração ao CLI pela entrada padrão. Não use a conexão privilegiada de migrations como identidade de execução da API. Confirme que `has-pending-model-changes` não encontrou diferenças antes de aplicar migrations; não suprima avisos para prosseguir.

Se uma configuração anterior gerou uma senha inicial em User Secrets, `scripts/Copy-LocalAdministratorPassword.ps1` permite copiá-la sem imprimi-la. Depois de alterá-la em **Minha conta**, limpe a área de transferência e remova a cópia inicial:

```powershell
Set-Clipboard -Value ''
dotnet user-secrets remove 'LocalSetup:AdministratorPassword' --project src/AssetControl.API
```

Não use `user-secrets list` em logs compartilhados. Não envie segredos ao Git, relatórios ou decodificadores públicos de JWT.

## Visual Studio

1. Abra a solução e escolha `AssetControl.API` como projeto de inicialização.
2. Selecione **Debug**, **Any CPU** e o perfil **https**.
3. Pressione **F5** e abra [https://localhost:7178](https://localhost:7178).
4. Use a conta definida no provisionamento. O reload consulta `/api/auth/me` e mantém a sessão até a expiração original do JWT.

O frontend e a API usam a mesma origem. O JWT fica em cookie HttpOnly/Secure/Strict; escritas exigem antiforgery nativo. Veja [AUTHENTICATION.md](AUTHENTICATION.md).

## Terminal e primeiro uso

Depois de preparar o banco, os secrets e o administrador:

```powershell
dotnet run --project src/AssetControl.API --launch-profile https
```

A tela de login fica em [https://localhost:7178](https://localhost:7178), e o Swagger em `/swagger` somente no ambiente Development. O certificado HTTPS local deve ser confiável; se ainda não estiver preparado, o responsável pode usar `dotnet dev-certs https --trust`. Não ignore falhas TLS nem altere a confiança do sistema sem uma decisão explícita.

O inventário começa vazio. Cadastre categorias e departamentos antes de colaboradores e equipamentos. A ficha do equipamento concentra entrega, devolução, transferência, manutenção e baixa. O perfil Colaborador acessa apenas seu vínculo ativo.

Não há migrations automáticas nem provisionamento automático no startup normal. Reiniciar a API não substitui essas etapas de preparação.

## Testes

`ASSETCONTROL_TEST_SQL` aponta para uma instância de desenvolvimento autorizada. O fixture cria catálogos `AssetControl_Tests_<GUID>`, recusa reutilização e remove somente o catálogo criado. Não usa o banco de execução como banco de testes.

Comandos de testes unitários, integração, JavaScript e verificação independente do esquema estão em [TESTING.md](TESTING.md). Exemplos operacionais com cookie e CSRF estão em [API.md](API.md).

Falhas de Controle de Aplicativos do Windows devem ser tratadas pelo responsável pela máquina. Não desative mecanismos de segurança nem declare testes impedidos como aprovados.
