# Arquitetura

## Dependências

```mermaid
flowchart LR
 API --> Infrastructure
 Infrastructure --> Application
 Application --> Domain
```

As setas representam somente `ProjectReference` diretas, conferidas nos quatro arquivos `.csproj`. As referências a Application/Domain usadas na API e a Domain usada em Infrastructure também são disponibilizadas transitivamente. O diagrama não representa a sequência de chamadas HTTP ou de repositories.

Projetos e responsabilidades:

| Projeto | Entrada principal | Responsabilidade |
|---|---|---|
| Domain | `Entities/Asset.cs` | Estados e comportamentos, sem EF ou ASP.NET |
| Application | `Services/AssetService.cs` | Validar contexto e orquestrar casos de uso |
| Infrastructure | `DependencyInjection.cs` | Persistir contratos e implementar Identity/JWT |
| API | `Program.cs` | HTTP, políticas, composição e arquivos estáticos |

O Controller recebe DTOs e CancellationToken, chama um service e traduz sucesso em status HTTP. O service valida o contexto, carrega o agregado pelo repository, chama o comportamento do domínio e persiste com auditoria. Projeções de leitura mapeiam diretamente a DTOs, sem retornar entidades EF ao cliente.

## Agregado e persistência

`Asset` mantém as associações ativas e manutenções abertas necessárias às decisões de estado. `AssetRepository.FindAsync` usa Includes filtrados e `AsSplitQuery`; não carrega todo o histórico em cada operação. Movimentações e auditoria têm consultas próprias e paginação.

Os repositories são separados por necessidade: ativos, diretórios e histórico/indicadores. A implementação de `SaveAsync` delega a `AppDbContext.SaveAuditedAsync`. Mudanças no ativo, filhos e registro de auditoria são salvas juntos. Nenhuma interface genérica espelha o DbSet.

`DirectoryEntry` compartilha nome, descrição, atividade e versão entre Category e Department. TPC cria duas tabelas físicas independentes. Esse uso restrito de herança evita uma tabela polimórfica no banco; não há uma hierarquia de tipos de equipamentos.

## Fronteira transacional

`API/Middlewares/DatabaseTransactionFilter.cs` contém um filtro de ação MVC. Ele envolve POST/PUT de ativos, diretórios e manutenção em uma transação SQL serializável. O commit ocorre antes de a resposta MVC ser escrita. Falhas desfazem a operação. Isso protege a janela entre ler um colaborador/departamento ativo e registrar a associação.

Identity usa transações explícitas no gateway quando uma operação envolve múltiplas chamadas de UserManager e auditoria. Não há transação aninhada do filtro nessas rotas. Login usa lockout e auditoria; expiração e stamp são verificados por JwtBearer.

## Pipeline

`Program.cs`: tratamento de exceções → status codes → HSTS em produção → redirecionamento HTTPS → cabeçalhos → estáticos → roteamento → limite de tentativas → autenticação → autorização → Controllers/filtros MVC. Swagger só em Development.

Os serviços de aplicação, repositories, contexto EF e usuário atual têm lifetime scoped, coerente com uma requisição. O cliente HTTP do browser usa cookies da mesma origem e guarda apenas o request token CSRF em memória. O JWT permanece no cookie HttpOnly. A API adapta o resultado interno de login para `{ expiresAt, user }` e escreve o cookie; Application e Domain não dependem de cookies ou antiforgery.

## Decisões e alternativas

- Controllers favorecem leitura e contratos documentados. Minimal APIs seriam viáveis, mas não atendem à stack solicitada.
- Métodos de domínio centralizam transições; setters públicos facilitariam estados incoerentes.
- Projeções explícitas substituem mapeamento mágico e deixam os joins visíveis.
- `rowversion` protege atualizações simultâneas; índices únicos completam a proteção de associações/manutenções ativas.
- Não há refresh token: a renovação exige novo login, reduzindo a superfície de armazenamento e revogação.
- A migration inicial contém SQL capturado do modelo EF e um modelo shadow congelado. A checagem de diferenças passou na auditoria de 14/12/2026, e os testes de integração aplicaram migrations em SQL Server exclusivo. Repita essas verificações após mudanças no modelo. Migrations futuras podem ser geradas pelo CLI padrão; o modelo inicial não depende de classes de entidade mutáveis.

## Estender

Para adicionar uma regra, comece pelo domínio e seu teste. Amplie DTO e service apenas se a entrada do caso de uso mudar. Adicione mapeamento EF/migration quando houver alteração persistente. Exponha o caso por Controller e depois por um módulo de página. Atualize documentação e teste os cenários de falha e autorização, além do caminho de sucesso.
