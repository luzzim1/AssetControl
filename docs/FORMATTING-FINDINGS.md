# Ocorrências registradas na revisão de formatação

Data: 09/12/2026, America/Sao_Paulo. Esta lista registra os resultados observados sem aplicar correções funcionais, alterar testes ou modificar políticas de segurança.

## 1. Bloqueio de carregamento pelo Windows

**Antes:** os seis testes de integração foram descobertos, mas falharam na inicialização de `SqlServerFixture`, ao carregar `AssetControl.Infrastructure.dll`. A mensagem informa bloqueio pelo Controle de Aplicativos, com FileLoadException e código `0x800711C7`.

**Depois:** o runner dos testes unitários foi impedido de carregar `AssetControl.UnitTests.dll` pelo mesmo mecanismo. O TRX final registra zero testes executados e resultado Failed. Antes da edição, os 31 casos unitários haviam passado.

Isso não representa aprovação dos testes finais nem demonstra mudança em uma regra de negócio. Não foi tentado contornar ou alterar a política do sistema.

## 2. Entrega concorrente retornando HTTP 500

Teste: `ApiWorkflowTests.Concurrent_assignment_requests_have_exactly_one_winner`.

Na execução final, as duas respostas foram **204 e 500**. O teste espera uma resposta 204 e outra 409, por isso a assertion que procura um 409 falhou. O resultado disponível não comprova a causa interna do 500; ela deve ser investigada com os logs do servidor em uma revisão funcional separada. As assertions, a concorrência das chamadas e os dados de teste não foram alterados.

Local: [ApiWorkflowTests.cs](../tests/AssetControl.IntegrationTests/ApiWorkflowTests.cs). Código relacionado a consultar em outra etapa: `DatabaseTransactionFilter`, `ExceptionHandler`, `AssetService.OperateAsync` e persistência do ativo. Nenhum desses componentes recebeu mudanças de comportamento nesta tarefa.

## 3. Consulta de dashboard retornando HTTP 500

Teste: `ApiWorkflowTests.Complete_workflow_persists_real_dashboard_history_and_audit`.

O cenário avançou pelas operações anteriores e falhou ao executar `GET /api/dashboard`, na chamada a `Get<DashboardDto>`. O helper de leitura lançou HttpRequestException porque a resposta foi 500. O relatório do runner não apresenta a exceção interna do endpoint; sua causa não foi presumida ou corrigida.

Local: [ApiWorkflowTests.cs](../tests/AssetControl.IntegrationTests/ApiWorkflowTests.cs). Código relacionado: `ReportsController.Dashboard`, `ReportService.DashboardAsync` e `HistoryRepository.DashboardAsync`.

## Limites da comparação

Os testes de integração anteriores estavam bloqueados antes de exercitar os endpoints, portanto não há um resultado funcional inicial desses dois cenários para comparar. A igualdade de tokens C#, árvores sintáticas JavaScript e arquivos SQL/configurações comprova que esta revisão não introduziu alterações semânticas no código-fonte. Os dois HTTP 500 foram expostos pela execução final e permanecem pendentes, sem atribuir uma causa não verificada.

Os outros quatro testes de integração passaram: autorização por recurso/logout; alteração de senha/desativação e revogação; requisições anônimas/inválidas; constraints e rowversion no SQL Server. Isso não equivale à aprovação de toda a suíte.

Evidências locais, ignoradas pelo Git: `.local/formatting-review/results/*.trx`, logs `baseline-*.log` e `final-*.log`. Nenhuma senha ou token foi copiado para este documento. O commit solicitado dependia da aprovação de todas as verificações aplicáveis e não foi criado.
