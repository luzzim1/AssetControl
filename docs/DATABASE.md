# Banco de dados

SQL Server é o único provedor da aplicação e dos testes relacionais. Datas de eventos são datetimeoffset UTC; aquisição é date; dinheiro é decimal(18,2). Chaves de domínio são GUIDs. Entidades mutáveis recebem rowversion.

```mermaid
erDiagram
    CATEGORY ||--o{ ASSET : categoriza
    DEPARTMENT ||--o{ ASSET : localiza
    DEPARTMENT ||--o{ EMPLOYEE : pertence
    ASSET ||--o{ ASSIGNMENT : possui
    EMPLOYEE ||--o{ ASSIGNMENT : recebe
    ASSET ||--o{ MAINTENANCE : recebe
    ASSET ||--o{ MOVEMENT : registra
    EMPLOYEE o|--o| APPLICATION_USER : vincula
```

`AppDbContext` herda IdentityDbContext e aplica configurações Fluent API. Restrict é aplicado aos relacionamentos para impedir cascatas que apaguem histórico. Category e Department usam TPC e tabelas independentes. AuditLog guarda actorId como identificador histórico, sem FK que acople retenção da auditoria à identidade.

## Índices e constraints

| Tabela | Proteção |
|---|---|
| Assets | Code único; SerialNumber único quando não nulo; índice por Status/CategoryId/DepartmentId; custo >= 0 e enum de status válido |
| Assignments | AssetId único quando ReturnedAt é null; devolução >= criação |
| Maintenances | AssetId único quando Status = Open; custo >= 0; datas/status coerentes e tipo válido |
| Employees | Email e Registration únicos; FK de departamento |
| Categories / Departments | Name único, atividade e versão |
| AspNetUsers | Email e vínculo EmployeeId únicos; chaves e índices do Identity |
| Movements / AuditLogs | Índice por CreatedAt/Id para histórico determinístico |

Includes filtrados carregam somente associações e manutenções ativas na escrita. Leituras usam AsNoTracking, Select a DTOs, filtros traduzidos em SQL e Skip/Take. O limite é 100 itens por página. Nome/Id ou CreatedAt/Id mantêm ordenação estável em empates; mudanças entre requisições podem alterar a composição das páginas por ser paginação por offset.

## Migrations

`Persistence/Migrations/20261209000000_InitialCreate.cs` aplica lotes de `InitialSchema.sql`, gerado com `dotnet ef dbcontext script`. `InitialCreate.Designer.cs` congela o modelo inicial; `AppDbContextModelSnapshot.cs` usa esse modelo como snapshot atual. Nenhuma classe de entidade de runtime é usada para construir o snapshot. Essa forma explícita foi preparada porque a varredura de tipos do scaffolder foi bloqueada pelo Windows neste host.

**Estado verificado:** o bloqueio do Controle de Aplicativos pertence aos registros iniciais de 09/12/2026. Na auditoria posterior de 14/12, `has-pending-model-changes` não encontrou diferenças e os 22 testes de integração passaram com `MigrateAsync` em SQL Server exclusivo. A evidência posterior substitui a descrição do bloqueio como impedimento atual; não comprova nem pressupõe mudança de políticas do Windows. Consulte [VALIDATION.md](VALIDATION.md).

Execute novamente `has-pending-model-changes` antes de aplicar alterações futuras. Se houver diferenças, reconcilie o snapshot antes de usar um banco persistente. Não suprima o aviso de modelo pendente.

```powershell
dotnet tool restore
dotnet ef migrations has-pending-model-changes --project src/AssetControl.Infrastructure --startup-project src/AssetControl.API
dotnet ef database update --project src/AssetControl.Infrastructure --startup-project src/AssetControl.API
# Para uma alteração futura, depois de ajustar entidades e mapeamentos:
dotnet ef migrations add NomeDescritivo --project src/AssetControl.Infrastructure --startup-project src/AssetControl.API --output-dir Persistence/Migrations
```

O contexto de design usa `ConnectionStrings__Default` e, sem ela, uma conexão local integrada ao banco AssetControl. Não existe auto migration no startup. Migrations devem ser executadas por uma identidade de operação, e o servidor web usa outra conta, com permissões limitadas. O rollback inicial remove todas as tabelas e não deve ser executado em um banco com histórico necessário.

## Testes exclusivos

`SqlServerFixture` cria um catálogo aleatório, recusa reutilização, aplica migrations e provisiona um administrador de teste com senha aleatória. A limpeza só remove o catálogo criado pelo fixture. `Verify-SqlSchema.ps1` faz uma verificação independente com sqlcmd, em outro catálogo aleatório, sempre usando `-I` para habilitar QUOTED_IDENTIFIER, necessário aos índices filtrados.

Os avisos de tamanho máximo nas chaves compostas padrão de Identity são conhecidos. Os IDs internos são GUIDs em texto; não existem endpoints de login externo/tokens de provedores. Para adicionar provedores externos, configure comprimentos e gere uma migration revisada antes de habilitá-los.
