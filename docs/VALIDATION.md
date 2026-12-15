# Validação e relatório da entrega

Registro da sessão iniciada em 08/12/2026, horário de São Paulo. Este documento distingue verificações executadas, bloqueios históricos e limitações que permanecem. Os resultados posteriores não são atribuídos retroativamente às tentativas impedidas.

## Resultado atual — auditoria de 14/12/2026

| Etapa | Evidência disponível | Interpretação |
|---|---|---|
| Etapas iniciais, incluindo 09/12/2026 | FileLoadException 0x800711C7 e fixtures impedidos de iniciar | Houve bloqueio real; testes não executados não foram aprovados |
| Auditoria posterior, 14/12/2026 | TRX finais com 32 unitários e 22 integrações aprovados, sem skips; sete grupos Chrome aprovados; modelo EF sem diferenças | Execução posterior comprovada, incluindo migrations em SQL Server exclusivo |
| Preparação da publicação | Restore auditado/build, 32 unitários, cinco testes auxiliares e nove módulos JavaScript aprovados | Integrações SQL e navegador não foram repetidos nessa etapa |

A inconsistência do README anterior era temporal: um bloqueio inicial continuava descrito como permanente apesar das execuções posteriores. Os registros não permitem concluir que políticas do Windows foram alteradas; a revisão documental não altera o ambiente nem reexecuta esses testes. O runtime local anterior ao patch continua uma ressalva separada.

Na entrega autorizada para GitHub, o restore com auditoria estrita, build Release, 32 testes unitários, cinco testes auxiliares de autenticação e análise dos nove módulos JavaScript passaram. As correções foram incorporadas a commits Conventional Commits, com autoria existente verificada e main preservando o histórico original. Nenhum teste SQL/navegador foi repetido nessa entrega e nenhuma licença foi adicionada. O push é realizado após o guard do HEAD final; configuração de CI não equivale a execução remota aprovada.

Os bloqueios de execução descritos nas seções históricas abaixo não impediram esta auditoria. O estado inicial tinha build Release sem avisos/erros, 31 unitários aprovados e duas falhas entre dez integrações. Após correções localizadas: build aprovado, 32 unitários e 22 integrações SQL aprovados, sem skips; sete grupos reais de Chrome aprovados, além dos cinco testes auxiliares JavaScript.

Na auditoria, o NuGet Audit não apontou vulnerabilidades conhecidas nos pacotes resolvidos após as correções. Foram revisados diretório/histórico/candidatos à publicação, adicionados testes de regressão e guard de publicação e preparados arquivos de CI com validação local. Essa etapa não realizou push, reescrita Git ou mudança global de segurança. O runtime local antigo não foi atualizado por ela.

Uma revisão de fontes anterior à autorização dos commits repetiu a varredura de arquivos/histórico, a inspeção de binários e o NuGet Audit direto/transitivo, sem novos testes funcionais. A preparação efetiva da publicação depois repetiu build, unitários e JavaScript, conforme o primeiro parágrafo; SQL e navegador não foram repetidos. Nenhum binário/runtime foi identificado no conjunto público ou nos blobs Git examinados. O escopo permaneceu restrito a fontes de portfólio, sem implantação ou atualização administrativa do runtime.

Consulte [SECURITY-AUDIT.md](SECURITY-AUDIT.md) para achados, limites, evidências sanitizadas e o parecer exclusivo de publicação. A [matriz](SECURITY-CHECKLIST.md) inclui também cenários não executados e não aplicáveis; eles não foram contados como aprovados. A recomendação de manutenção de xUnit v2 Legacy também permanece documentada.

## Histórico: atualização de autenticação por cookie — 09/12/2026

Esta seção preserva as tentativas e impedimentos daquela etapa. As expressões de pendência abaixo descrevem o estado de 09/12, não o resultado posterior de 14/12 apresentado acima. O setup SQL e o procedimento de F5 estão em [LOCAL-DEVELOPMENT.md](LOCAL-DEVELOPMENT.md).

### Login, reload e navegação

A causa raiz em api.js/auth.js/app.js foi confirmada antes das alterações. A nova implementação restaura `/api/auth/me`, mantendo apenas usuário/expiração em memória. O teste JavaScript de nova memória de página passou. Os cenários HTTP de login, documento recarregado e navegação foram adicionados, mas o Windows bloqueou o servidor antes de executá-los. Reload em navegador real ainda está pendente.

### Cookie e expiração do JWT

Implementados cookie HttpOnly/Secure/Strict com prefixo `__Host-`, Path=/ e expiração igual ao `exp` do JWT, e JSON público sem token. Testes cobrem essas flags e a recusa de JWT expirado/adulterado; suas assertions não foram executadas devido ao bloqueio. O timer de expiração do frontend passou em teste com relógio/timer simulado. Não houve espera real de 15 minutos nem alegação de aprovação desse cenário.

### Proteção CSRF

Implementados antiforgery nativo, filtro MVC global e request token em cabeçalho. O teste do cliente que envia CSRF em mutações passou. Os testes de servidor para CSRF ausente, inválido, de outra sessão e anterior ao login permanecem bloqueados; isso não é evidência de aprovação ou falha da proteção.

### Logout, revogação e acesso não autorizado

Preservada a verificação de atividade/security stamp por requisição. Cookie é removido após logout ou troca de senha bem-sucedidos e em desafios 401. O teste JavaScript de logout/estado local e o de navegação não autorizada passaram. Os testes SQL de replay, revogação, roles, senha e desativação foram adaptados para cookies/CSRF; a execução real continua pendente.

### Compilação e JavaScript

Compilação da solução Debug: zero avisos/erros. Cinco testes de comportamento do frontend aprovados, usando módulos reais com Fetch/timers simulados; nove módulos JavaScript passaram na checagem sintática. Esses checks não são um navegador real nem substituem a integração.

### Bloqueio observado nessa etapa

Release: assembly de testes bloqueado antes da descoberta. Debug: quatro cenários de cookie reportados como falha na inicialização do fixture por Infrastructure.dll bloqueada, sem executar as assertions. Unitários: assembly bloqueado antes da descoberta. F5 no Visual Studio: FileLoadException em Infrastructure.dll antes de abrir as portas. Evento 3077 confirmou 0x800711C7 e a política [policy identifier retained only in ignored evidence].

Nenhuma política do Windows foi alterada ou contornada por essa execução. Naquela etapa foi solicitada a liberação pelo responsável e ficou pendente a reexecução. Os resultados posteriores de integração e navegador estão registrados na tabela atual; não são resultados desta tentativa impedida.

## Registros da entrega inicial

As subseções seguintes preservam o estado inicial. Para o resultado posterior de build, migrations, testes e navegador, use a cronologia no início deste documento.

### Implementação

Solução com Domain, Application, Infrastructure e API; projetos xUnit unitário e integração; frontend em wwwroot com nove ES Modules, HTML e dois arquivos CSS; script SQL inicial, migration explícita e snapshot congelado; scripts de secrets, provisionamento e validação SQL. As funcionalidades e rotas estão em README e API.md.

Regras principais implementadas: unicidade de patrimônio/série, associação e manutenção abertas únicas, devolução preservando histórico, restauração de status após manutenção, baixa sem movimentação posterior, colaboradores/departamentos ativos, custos não negativos, datas válidas, concorrência com rowversion, autorização individual e revogação de sessões.

### Resultados observados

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

### Bloqueio ambiental

O Windows retornou FileLoadException, erro `0x800711C7`, informando que uma política de Controle de Aplicativo bloqueou binários compilados localmente. O problema ocorreu em Application, assemblies de testes, API e artefato auxiliar. O executável da API também foi bloqueado. Compilar não exige que o Windows permita executar cada assembly resultante.

Não foram desabilitadas políticas, alterado antivírus, alterados bancos existentes ou instalados componentes com privilégios administrativos. Nenhuma credencial administrativa, senha inicial ou chave JWT foi gravada no repositório. Os únicos bancos criados foram os descartáveis dos checks SQL, com nomes novos e remoção limitada ao catálogo criado pela própria execução.

### Pendências registradas na entrega inicial

1. Executar em um ambiente .NET autorizado pelo responsável pela máquina, que permita os binários do projeto, sem contornar políticas por automação.
2. Rodar build e todos os testes unitários; investigar qualquer falha de regra que apareça após o carregamento funcionar.
3. Executar has-pending-model-changes e reconciliar qualquer diferença entre modelo e snapshot inicial. A migration inicial foi preparada a partir do SQL EF com metadados explícitos; sua equivalência ainda não está comprovada.
4. Aplicar e validar migrations por EF em base SQL exclusiva; rodar os seis cenários de integração, incluindo corrida de entrega, autorização por recurso, mudança de senha e desativação.
5. Homologar login real, lockout, expiração, alteração de senha, desativação e revogação de tokens, com usuário de execução limitado.
6. Inspecionar dashboard e todas as telas autenticadas em desktop/celular com dados cadastrados pelo backend real, incluindo estados vazios, erro, edição e conflitos.

Na entrega inicial, esses itens impediam declarar a homologação concluída. As verificações posteriores de modelo EF, SQL e navegador estão registradas no início deste documento e na auditoria. Elas não equivalem a homologação completa de todos os layouts, dispositivos, cenários de carga ou produção. O frontend não recebeu mocks para contornar o bloqueio.

## Arquivos para revisão

- `Domain/Entities/Asset.cs`: transições e histórico.
- `Application/Services/AssetService.cs` e `MaintenanceService.cs`: casos de uso e versão.
- `Infrastructure/Persistence/Configurations/EntityConfigurations.cs`: constraints e índices.
- `Infrastructure/Identity/IdentityGateway.cs`: login, sessão e usuários.
- `API/Program.cs`, Controllers e DatabaseTransactionFilter: pipeline e transações.
- `API/wwwroot/js/api.js`, `ui.js`, `pages/`: comunicação, DOM seguro e funcionalidades.
- `tests/AssetControl.IntegrationTests/ApiWorkflowTests.cs`: critérios HTTP/SQL a executar.

Consulte [TESTING.md](TESTING.md) para comandos, [STUDY-GUIDE.md](STUDY-GUIDE.md) para ordem de estudo e PLANS.md para os critérios por fase. A ausência de publicação era verdadeira na entrega inicial; a publicação posterior preservou esses commits e acrescentou os commits de correção, CI e documentação. `git log --oneline` lista os identificadores reais, sem reescrita do histórico.
