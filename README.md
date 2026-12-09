# AssetControl

Gestão de ativos de TI com C#, ASP.NET Core e SQL Server. Um projeto de portfólio e estudo com regras de negócio explícitas, segurança no servidor e uma interface em português feita com HTML, CSS e JavaScript nativo.

**Estado da entrega:** código implementado e compilação validada. A homologação completa permanece pendente: o Controle de Aplicativos do Windows deste ambiente bloqueou assemblies locais e o executável da API (`0x800711C7`). O esquema SQL foi validado separadamente em SQL Server; a execução das migrations pelo EF, os testes HTTP e as telas autenticadas ainda precisam ser executados em um ambiente que permita carregar os binários. Consulte [o relatório real de validação](docs/VALIDATION.md).

## O problema

Planilhas isoladas perdem o vínculo entre equipamento, departamento e responsável. O AssetControl registra o patrimônio, entrega e devolução, transferências, atendimento de manutenção e o operador de cada mudança, preservando o histórico.

## Funcionalidades implementadas no código

- Login com Identity/JWT, consulta da conta, alteração de senha e logout com revogação de sessões.
- Administração de usuários, três perfis e vínculo explícito com colaboradores.
- Equipamentos com filtros, paginação, edição e baixa patrimonial.
- Categorias, departamentos e colaboradores com ativação/desativação.
- Entregas, devoluções e transferências com histórico e transação.
- Abertura, conclusão e cancelamento de manutenção, custos e técnico responsável.
- Dashboard consultado no banco e auditoria sem endpoints de alteração.
- Frontend responsivo: sidebar, tabelas, formulários em modais, ficha de equipamento, mensagens e estados vazios.

Não há registros demonstrativos, cadastro público, serviços pagos, frameworks de frontend, contêineres ou infraestrutura distribuída. O inventário inicial fica vazio.

## Stack e estrutura

.NET 10, ASP.NET Core Controllers, EF Core/SQL Server, ASP.NET Core Identity, JWT Bearer, Swashbuckle, xUnit. Frontend com ES Modules, Fetch e async/await.

```text
AssetControl.sln
src/
  AssetControl.Domain/          entidades, invariantes e transições
  AssetControl.Application/     contratos, DTOs e casos de uso
  AssetControl.Infrastructure/  SQL Server, EF, migrations, Identity, JWT
  AssetControl.API/             Controllers, pipeline, frontend em wwwroot
tests/
  AssetControl.UnitTests/       domínio, permissões e serviços
  AssetControl.IntegrationTests/ SQL Server exclusivo e WebApplicationFactory
scripts/                       configuração e verificações locais
docs/                          arquitetura, segurança e trilha de estudo
```

Domain não depende dos demais projetos; Application depende de Domain; Infrastructure implementa os contratos de Application; API compõe as dependências e publica HTTP. Veja [ARCHITECTURE](docs/ARCHITECTURE.md).

## Pré-requisitos

- SDK .NET 10; `global.json` permite o SDK 10.0.401 e feature bands compatíveis mais recentes.
- Instância SQL Server acessível. SQL Server Express ou Developer atende ao desenvolvimento.
- Uma identidade de migração com permissão de criar o banco novo/DDL e outra identidade limitada para execução.
- Certificado HTTPS local: `dotnet dev-certs https --trust` (execute você mesmo se o sistema solicitar confiança).
- Node.js é opcional, necessário apenas para a checagem sintática do JavaScript.
- `sqlcmd` é opcional para os checks SQL independentes.

## Configuração local

Execute na raiz do repositório:

```powershell
dotnet restore
dotnet tool restore
dotnet build
```

Crie um banco **novo e exclusivo** chamado `AssetControl`, ou escolha outro nome dedicado. Não aponte estes comandos para bases existentes de terceiros. Configure uma conexão de migração somente no processo do terminal:

```powershell
$env:ConnectionStrings__Default = 'Server=localhost;Database=AssetControl;Integrated Security=True;Encrypt=True;TrustServerCertificate=True'
dotnet ef migrations has-pending-model-changes --project src/AssetControl.Infrastructure --startup-project src/AssetControl.API
dotnet ef database update --project src/AssetControl.Infrastructure --startup-project src/AssetControl.API
Remove-Item Env:ConnectionStrings__Default
```

**Antes de aplicar:** a primeira checagem precisa informar que não existem mudanças pendentes. O snapshot inicial ainda não pôde ser homologado neste host devido ao bloqueio de carregamento. Não ignore essa checagem nem desabilite avisos de migrations. `TrustServerCertificate=True` é uma concessão para SQL local; use certificado confiável e `False` nos demais ambientes.

Configure a identidade de execução limitada usando [runtime-permissions.sql](scripts/runtime-permissions.sql), após revisão pelo operador SQL. O script só define permissões dentro do banco selecionado; não cria logins, não contém senhas e não é executado automaticamente. Não use `sa`, `sysadmin` ou `db_owner` na aplicação.

Grave conexão de execução e chave aleatória em User Secrets:

```powershell
./scripts/Configure-Secrets.ps1
```

O script lê a conexão de maneira oculta e envia JSON pela entrada padrão ao CLI. Secrets ficam fora do repositório. Eles não são criptografia de cofre: proteja a conta do sistema operacional. Em outros ambientes use `ConnectionStrings__Default`, `Jwt__SigningKey`, `Jwt__Issuer` e `Jwt__Audience` pelo mecanismo de secrets da hospedagem.

## Primeiro administrador

Depois das migrations e dos secrets, execute:

```powershell
./scripts/Provision-Administrator.ps1
```

Informe nome, e-mail e uma senha própria. A senha precisa ter no mínimo 12 caracteres, maiúscula, minúscula, número e símbolo. O comando lê a senha de maneira oculta, passa os dados apenas ao processo filho e limpa as variáveis ao terminar. O provisionamento recusa um segundo administrador inicial, cria os três perfis e usa transação serializável. Contas seguintes são criadas por um administrador autenticado, no módulo Usuários.

## Executar

```powershell
dotnet run --project src/AssetControl.API --launch-profile https
```

Abra [https://localhost:7178](https://localhost:7178). Swagger fica em [https://localhost:7178/swagger](https://localhost:7178/swagger) somente em Development. Use o perfil HTTPS; HTTP é redirecionado. Frontend e API são servidos na mesma origem.

Ao entrar pela primeira vez, cadastre departamentos e categorias, depois colaboradores e equipamentos. Abra a ficha de um equipamento para entregar, devolver, transferir, abrir manutenção ou dar baixa. O perfil Colaborador vê somente equipamentos com associação ativa ao seu vínculo. Após recarregar a página, entre novamente: tokens ficam apenas em memória.

## Testes

```powershell
dotnet test tests/AssetControl.UnitTests
$env:ASSETCONTROL_TEST_SQL = 'Server=localhost;Integrated Security=True;Encrypt=True;TrustServerCertificate=True'
dotnet test tests/AssetControl.IntegrationTests
Remove-Item Env:ASSETCONTROL_TEST_SQL
node --experimental-vm-modules scripts/check-javascript.cjs
dotnet list AssetControl.sln package --vulnerable --include-transitive
```

Os testes de integração ignoram o catálogo informado e criam `AssetControl_Tests_<GUID>`. Recusam reutilizar uma base e removem somente a base que criaram. Sem `ASSETCONTROL_TEST_SQL`, testes relacionais são explicitamente ignorados. A conexão precisa de permissão para criar e remover essa base descartável. Não há EF InMemory ou substituição do SQL Server.

Verificação SQL independente, que **não substitui** os testes de migrations e API:

```powershell
./scripts/Verify-SqlSchema.ps1 -Server localhost
```

## API e decisões

Exemplo de sessão PowerShell sem persistência de token em disco:

```powershell
$credential = Get-Credential -Message 'Conta do AssetControl'
$body = @{ email = $credential.UserName; password = $credential.GetNetworkCredential().Password } | ConvertTo-Json
$session = Invoke-RestMethod https://localhost:7178/api/auth/login -Method Post -ContentType application/json -Body $body
$headers = @{ Authorization = "Bearer $($session.accessToken)" }
Invoke-RestMethod https://localhost:7178/api/assets -Headers $headers
Invoke-RestMethod https://localhost:7178/api/auth/logout -Method Post -Headers $headers
$session = $null; $headers = $null; $body = $null
```

Versões de registros são Base64 de `rowversion`, devolvidas pela API e obrigatórias em alterações. Envie a versão da última leitura. Uma versão antiga retorna 409; leia de novo antes de decidir repetir a alteração. Consulte os contratos em [API](docs/API.md).

Optou-se por services explícitos e repositories específicos. EF já oferece transações de SaveChanges; não existe Generic Repository, Unit of Work adicional, MediatR, AutoMapper, CQRS ou Event Sourcing. Um filtro transacional mantém leituras de validação protegidas até o commit das escritas de patrimônio. Identity coordena suas próprias transações. JWT dura 15 minutos, sem refresh token. Logout e mudança de senha invalidam todas as sessões do usuário via security stamp verificado no servidor.

## Documentação e estudo

1. [Regras de negócio](docs/BUSINESS-RULES.md) e entidades de Domain.
2. [Arquitetura](docs/ARCHITECTURE.md) e services de Application.
3. [Banco](docs/DATABASE.md) e repositories de Infrastructure.
4. [Autenticação](docs/AUTHENTICATION.md), [segurança](docs/SECURITY.md) e Controllers.
5. [Trilha de estudo com exercícios](docs/STUDY-GUIDE.md).
6. [Perguntas e respostas para entrevistas](docs/INTERVIEW-GUIDE.md).

CSV, fornecedores, garantias, relatório de custo por departamento e auditoria de campos detalhada estão deliberadamente fora do escopo inicial. Os desafios e critérios de aceitação estão no guia de estudo.

## Limitações conhecidas

O bloqueio do Windows impede homologar migrations, autenticação em execução, testes de integração e fluxos autenticados neste host. Não foi alterada nenhuma política de segurança. A tela de login foi inspecionada em desktop e 390 px; as demais telas dependem da homologação da API. Não há upload de fotos, importação, exportação ou notificações externas. Os índices de chave composta padrão do Identity emitem avisos de tamanho máximo no SQL Server; as identidades internas são GUIDs em texto e os provedores externos de login não são expostos. Veja [VALIDATION](docs/VALIDATION.md) para resultados e próximos passos verificáveis.
