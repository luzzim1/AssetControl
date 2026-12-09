# Regras de negócio

## Estados

| Estado atual | Operação | Resultado |
|---|---|---|
| Available | Entrega a colaborador ativo | InUse, associação e movimentação |
| InUse | Devolução | Available, encerra associação |
| Available ou InUse | Abrir manutenção | InMaintenance, preserva associação existente |
| InMaintenance com responsável | Devolução | InMaintenance, encerra associação |
| InMaintenance | Concluir ou cancelar | InUse se houver associação ativa; Available caso contrário |
| Available | Baixa | Retired e movimentação permanente |
| Qualquer estado exceto Retired | Transferência a departamento ativo diferente | Mesmo status, novo departamento e registro da origem/destino |
| Retired | Edição ou movimentação | Rejeitada |

Não é possível atribuir `Status` pelo DTO. O backend só o altera pelos comportamentos de `Asset`. A baixa exige disponibilidade: devolva e encerre a manutenção primeiro. A transferência altera a localização patrimonial e preserva o departamento cadastral do colaborador; os dois conceitos não precisam coincidir.

## Integridade

- Code e SerialNumber são normalizados em maiúsculas. Code é obrigatório e único; série vazia vira null e possui índice único filtrado.
- Um Asset possui no máximo uma Assignment com ReturnedAt null e uma Maintenance com Status Open. Índices únicos filtrados protegem as duas regras no SQL.
- Não se entrega ativo baixado, em uso ou em manutenção. Não se entrega a colaborador inativo ou cujo departamento está inativo.
- Destino de transferência deve estar ativo. Novos cadastros de equipamento exigem categoria e departamento ativos.
- Categorias/departamentos/colaboradores são desativados, sem exclusão. Associações antigas, movimentações, manutenção e auditoria permanecem consultáveis.
- Custos são decimal(18,2), não negativos. Aquisição não pode estar no futuro. Conclusão não pode preceder abertura nem estar no futuro além de um minuto de tolerância.
- Uma manutenção encerrada não pode ser encerrada novamente. Manutenção só é concluída/cancelada para seu equipamento.
- Usuário e colaborador são entidades diferentes. O perfil Employee exige um vínculo único e consulta apenas suas associações ativas.
- O administrador não altera o próprio perfil/atividade pelo endpoint de administração, evitando remover seu próprio acesso acidentalmente.

## Concorrência e transações

DTOs retornam a versão Base64 do registro. `Concurrency.Check` compara essa versão antes da alteração; o UPDATE gerado pelo EF ainda inclui a versão original, protegendo a corrida entre leitura e escrita. Um conflito retorna 409, sem sobrescrever silenciosamente.

O filtro serializável conserva os locks das leituras que validam entidades relacionadas até o commit. Duas operações concorrentes podem gerar deadlock; SQL escolhe uma vítima e a API responde 409. O cliente não repete mutações automaticamente: atualiza e pede uma nova decisão.

`SaveAuditedAsync` e a transação abrangem ativo, associação/manutenção, movimentação e auditoria. Uma falha de índice ou FK desfaz tudo. Check constraints também protegem valores/datas em SQL. Coerência entre o status do ativo e tabelas relacionadas é mantida pelos casos de uso transacionais; acesso SQL arbitrário continua sendo uma responsabilidade operacional.

## Onde estudar

`Domain/Entities/Asset.cs`, `HistoryEntities.cs`; `Application/Services/AssetService.cs`, `MaintenanceService.cs`; `Infrastructure/Persistence/Configurations/EntityConfigurations.cs`; `tests/AssetControl.UnitTests/AssetRulesTests.cs`; `scripts/verify-schema.sql`.
