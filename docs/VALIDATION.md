# Validação e relatório da entrega

Registro da sessão iniciada em 08/12/2026, horário de São Paulo. Este documento distingue código implementado, verificações executadas e homologação pendente.

## Implementação

Solução com Domain, Application, Infrastructure e API; projetos xUnit unitário e integração; frontend em wwwroot com nove ES Modules, HTML e dois arquivos CSS; script SQL inicial, migration explícita e snapshot congelado; scripts de secrets, provisionamento e validação SQL. As funcionalidades e rotas estão em README e API.md.

Regras principais implementadas: unicidade de patrimônio/série, associação e manutenção abertas únicas, devolução preservando histórico, restauração de status após manutenção, baixa sem movimentação posterior, colaboradores/departamentos ativos, custos não negativos, datas válidas, concorrência com rowversion, autorização individual e revogação de sessões.

## Resultados observados

| Verificação | Resultado real |
|---|---|
| Inspeção | Pasta inicial vazia, sem Git; SDK 10.0.401 e runtime 10.0.12; SQL Server 17.0.1155.3 acessível com autenticação integrada fora da restrição de rede inicial |
| Restore | Executado; pacote transitivo Pkcs vulnerável corrigido para 10.0.13; restore passou |
| Build | Solução compilou com zero avisos e zero erros; repetir após qualquer nova alteração |
| Testes unitários | Uma execução anterior descobriu 31 casos: 22 de domínio aprovados; 9 de Application impedidos de carregar a DLL pelo Windows. Após a formatação, a tentativa final foi bloqueada antes da descoberta: TRX com zero testes executados; não é aprovação |
| Testes de integração | Comandos executados com conexão SQL dedicada; última execução da solução terminou com código 1 e os dois TRX registraram zero testes executados, por bloqueio de carregamento. Nenhum teste HTTP/EF foi aprovado |
| Auditoria NuGet | Nenhum pacote vulnerável encontrado, incluindo transitivos, na consulta executada |
| SQL gerado | `dotnet ef dbcontext script` executou e produziu scripts/schema.sql antes de o carregamento posterior ser bloqueado |
| Esquema e constraints SQL | Verify-SqlSchema.ps1 passou em base nova aleatória; base removida no finally |
| JavaScript | Nove módulos ES interpretados pelo parser do Node, após correção de parêntese em assets.js |
| PowerShell | Os três scripts passaram pela análise sintática do parser, sem executar provisionamento ou gravar secrets reais |
| UI login | Inspeção visual em desktop e 390×844; sem overflow horizontal no tamanho móvel; formulário bloqueia campos obrigatórios vazios |
| API em execução | dotnet run bloqueado ao iniciar AssetControl.API.exe pelo Controle de Aplicativos |
| Migrations e snapshot | Fontes compiladas; scaffolding/geração de script e comparação de modelo bloqueados ao carregar DLLs; ainda não homologados via EF |

Os checks SQL confirmaram separadamente: código e série únicos; segunda associação ativa rejeitada; nova associação permitida após devolução; segunda manutenção aberta rejeitada; valores negativos rejeitados; data de conclusão anterior/nula rejeitada para manutenção encerrada; departamento relacionado não excluível; atualização com rowversion antiga afeta zero linhas.

## Bloqueio ambiental

O Windows retornou FileLoadException, erro `0x800711C7`, informando que uma política de Controle de Aplicativo bloqueou binários compilados localmente. O problema ocorreu em Application, assemblies de testes, API e artefato auxiliar. O executável da API também foi bloqueado. Compilar não exige que o Windows permita executar cada assembly resultante.

Não foram desabilitadas políticas, alterado antivírus, alterados bancos existentes ou instalados componentes com privilégios administrativos. Nenhuma credencial administrativa, senha inicial ou chave JWT foi gravada no repositório. Os únicos bancos criados foram os descartáveis dos checks SQL, com nomes novos e remoção limitada ao catálogo criado pela própria execução.

## O que falta para declarar concluído

1. Executar em um ambiente .NET autorizado pelo responsável pela máquina, que permita os binários do projeto, sem contornar políticas por automação.
2. Rodar build e todos os testes unitários; investigar qualquer falha de regra que apareça após o carregamento funcionar.
3. Executar has-pending-model-changes e reconciliar qualquer diferença entre modelo e snapshot inicial. A migration inicial foi preparada a partir do SQL EF com metadados explícitos; sua equivalência ainda não está comprovada.
4. Aplicar e validar migrations por EF em base SQL exclusiva; rodar os seis cenários de integração, incluindo corrida de entrega, autorização por recurso, mudança de senha e desativação.
5. Homologar login real, lockout, expiração, alteração de senha, desativação e revogação de tokens, com usuário de execução limitado.
6. Inspecionar dashboard e todas as telas autenticadas em desktop/celular com dados cadastrados pelo backend real, incluindo estados vazios, erro, edição e conflitos.

O projeto não está declarado concluído enquanto esses itens permanecerem pendentes. O frontend não contém mocks para contornar o bloqueio.

## Arquivos para revisão

- `Domain/Entities/Asset.cs`: transições e histórico.
- `Application/Services/AssetService.cs` e `MaintenanceService.cs`: casos de uso e versão.
- `Infrastructure/Persistence/Configurations/EntityConfigurations.cs`: constraints e índices.
- `Infrastructure/Identity/IdentityGateway.cs`: login, sessão e usuários.
- `API/Program.cs`, Controllers e DatabaseTransactionFilter: pipeline e transações.
- `API/wwwroot/js/api.js`, `ui.js`, `pages/`: comunicação, DOM seguro e funcionalidades.
- `tests/AssetControl.IntegrationTests/ApiWorkflowTests.cs`: critérios HTTP/SQL a executar.

Consulte README para comandos, STUDY-GUIDE para ordem de estudo e PLANS.md para os critérios por fase. Os commits estão no histórico Git local; `git log --oneline` lista os identificadores reais. Os dois primeiros são `8672545` (arquitetura/regras) e `37cc5fa` (persistência/autenticação/API), seguidos por interface, testes/scripts e documentação. Nenhum commit foi enviado a um repositório remoto.
