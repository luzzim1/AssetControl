# Testes e verificações locais

Execute os comandos a partir da raiz do repositório, em ambiente de desenvolvimento autorizado, com SDK compatível com `global.json` e runtimes .NET/ASP.NET Core atualizados e suportados. Este guia reúne instruções; sua inclusão na documentação não representa execução nesta revisão.

Os resultados anteriores, inclusive os bloqueios históricos do Windows, estão em [VALIDATION.md](VALIDATION.md). A [auditoria](SECURITY-AUDIT.md) e a [matriz de segurança](SECURITY-CHECKLIST.md) registram o escopo dos testes de segurança.

## Build e testes unitários

```powershell
dotnet restore
dotnet build -c Release
dotnet test tests/AssetControl.UnitTests/AssetControl.UnitTests.csproj -c Release
```

Os testes unitários exercitam domínio, permissões e serviços. Não dependem de conexão SQL Server.

## Integração com SQL Server real

Os testes usam `WebApplicationFactory` e SQL Server, com aplicação de migrations, provisionamento fictício e chamadas HTTP. Não usam EF InMemory para comprovar regras relacionais.

A identidade da conexão de testes precisa poder criar e remover bancos descartáveis nessa instância autorizada. Ela é distinta da identidade limitada usada pela API no dia a dia. Não aponte o fixture para instâncias de produção ou de terceiros.

```powershell
$env:ASSETCONTROL_TEST_SQL = 'Server=localhost;Database=master;Integrated Security=True;Encrypt=True;TrustServerCertificate=True'

try {
    dotnet test tests/AssetControl.IntegrationTests/AssetControl.IntegrationTests.csproj -c Release
} finally {
    Remove-Item Env:ASSETCONTROL_TEST_SQL -ErrorAction SilentlyContinue
}
```

O fixture substitui o catálogo informado por `AssetControl_Tests_<GUID>`, recusa reutilizar um banco existente e remove somente o banco criado por sua execução. O administrador e a chave JWT dos testes são gerados para esse contexto; nenhuma conta real é necessária.

`TrustServerCertificate=True` é uma exceção ao certificado de desenvolvimento do SQL local, com criptografia habilitada. Use validação de certificado confiável quando disponível. Nunca inclua credenciais reais no comando, no histórico do terminal ou no Git.

**Sem `ASSETCONTROL_TEST_SQL`, os testes relacionais são explicitamente ignorados.** Confira o total de testes ignorados antes de interpretar a execução como aprovação das integrações. Falha de fixture ou bloqueio de assembly também não comprova que as assertions passaram.

## JavaScript

Com Node.js disponível:

```powershell
node --experimental-vm-modules scripts/check-javascript.cjs
node --experimental-vm-modules --test scripts/test-authentication.cjs
```

A primeira verificação analisa a sintaxe dos nove módulos do frontend. A segunda executa cinco cenários auxiliares de restauração de sessão, CSRF, logout, expiração e falha de rede, com Fetch e timers simulados. Essas verificações não são testes de navegador real.

## Verificação SQL independente

Se `sqlcmd` estiver disponível e a instância for autorizada:

```powershell
./scripts/Verify-SqlSchema.ps1 -Server localhost
```

O script usa outro catálogo descartável para verificar constraints e concorrência. Ele não substitui a aplicação das migrations pelo EF nem os testes HTTP de integração.

## Dependências e conteúdo público

```powershell
dotnet package list --project AssetControl.sln --vulnerable --include-transitive
node scripts/check-publication.cjs --self-test
node scripts/check-publication.cjs --history
```

NuGet Audit avalia os pacotes resolvidos, não atualiza nem certifica o runtime instalado. O guard procura padrões de segredo, arquivos privados e artefatos binários no conteúdo candidato e nos objetos Git disponíveis. É uma verificação complementar, sem garantia de detectar todo formato de segredo.

## Testes de navegador e CI

A auditoria registrou sete grupos de cenários no Chrome real, usando SQL exclusivo e dados fictícios. Os scripts e screenshots detalhados dessa execução são evidências privadas e não fazem parte da distribuição. O projeto não fornece uma suíte pública equivalente de Playwright nem inclui essa ferramenta como dependência de produção.

O workflow em `.github/workflows/security.yml` prepara restore, build, testes, SQL LocalDB, JavaScript e controles de publicação. A presença do workflow não comprova seu resultado remoto; consulte a execução correspondente no GitHub antes de afirmar aprovação de CI.

Um bloqueio do Controle de Aplicativos do Windows deve ser tratado pelo responsável pelo ambiente. Não desative políticas para obter um resultado aprovado. Registre a etapa impedida e diferencie-a de um teste efetivamente executado.
