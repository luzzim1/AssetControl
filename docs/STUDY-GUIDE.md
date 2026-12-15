# Trilha de estudo baseada no código

Leia na ordem. Para cada tópico, localize o arquivo, explique o fluxo em voz alta e faça o exercício em um branch próprio. Os caminhos abaixo são relativos à raiz do repositório. Não comece pelos arquivos gerados de migrations.

## 1. Organização da solução e responsabilidades

**Conceito:** camadas separam regras de negócio, casos de uso, mecanismos de persistência e transporte HTTP.

**Motivo:** uma mudança no SQL ou na interface não deve exigir reescrever a regra de entrega de equipamento.

**Local:** os quatro `.csproj` em `src/`, `AssetControl.sln` e `docs/ARCHITECTURE.md`.

**Na prática:** Domain não possui referências de projetos; Application referencia apenas Domain; Infrastructure implementa interfaces; API monta a aplicação.

**Alternativa:** um único projeto pode atender sistemas menores, mas dificulta demonstrar e verificar essas fronteiras conforme o produto cresce.

**Exercício:** desenhe o caminho de uma entrega, do clique até o banco, e marque em que projeto cada etapa está.

## 2. Entidades e invariantes

**Conceito:** entidade tem identidade e comportamentos que mantêm seu estado válido.

**Motivo:** um setter público de Status permitiria declarar Available enquanto existe uma manutenção aberta.

**Local:** `src/AssetControl.Domain/Entities/Asset.cs`, métodos Assign, Return, Transfer, OpenMaintenance, FinishMaintenance e Retire.

**Na prática:** Assign cria a associação, muda o status e registra a movimentação. Retire só aceita Available. Não há setters públicos para o cliente escolher estados arbitrários.

**Alternativa:** regras em serviços com entidades anêmicas; viável em CRUD simples, mas centralizar o comportamento protege os vários pontos de entrada deste domínio.

**Exercício:** adicione um teste que prove que Transfer para o próprio departamento não gera movimentação.

## 3. Program.cs e composição

**Conceito:** o ponto de entrada registra serviços, configura o servidor e ordena o pipeline.

**Motivo:** a aplicação precisa saber qual implementação usar para cada contrato sem que Domain conheça ASP.NET.

**Local:** `src/AssetControl.API/Program.cs`, `Infrastructure/DependencyInjection.cs` e `AdminProvisioner.cs`.

**Na prática:** AddInfrastructure registra SQL/Identity/JWT; AddScoped registra services; MapControllers publica rotas; `--provision-admin` executa uma operação local e termina sem iniciar o servidor.

**Alternativa:** distribuir tudo em extensões separadas por módulo; pode ajudar em um produto maior, mas esconderia o fluxo inicial deste projeto didático.

**Exercício:** acrescente uma mensagem de startup com o ambiente, sem imprimir connection string, chave ou credenciais.

## 4. Pipeline e filtros MVC

**Conceito:** middleware envolve requisições; filtros MVC envolvem etapas específicas da execução de uma ação.

**Motivo:** autenticação deve ocorrer antes da autorização; o commit transacional deve ocorrer antes da serialização da resposta de sucesso.

**Local:** `Program.cs`, `API/Middlewares/ExceptionHandler.cs` e `DatabaseTransactionFilter.cs`.

**Na prática:** UseExceptionHandler captura erros de execução. DatabaseTransactionFilter abre a transação antes da ação de escrita e faz commit somente quando não há exceção.

**Alternativa:** transações dentro de cada método de service, com um contrato específico de execução; seria independente de HTTP, porém adicionaria coordenação e repetição ao escopo atual.

**Exercício:** use o debugger para observar a ordem de entrada e saída dos componentes em uma entrega que retorna 409.

## 5. Injeção de dependência e lifetimes

**Conceito:** DI fornece dependências pelo construtor; singleton, scoped e transient definem sua duração.

**Motivo:** services e repositories de uma requisição precisam compartilhar o mesmo DbContext e transação.

**Local:** `DependencyInjection.AddInfrastructure`, registros AddScoped em `Program.cs`, construtor de `AssetService`.

**Na prática:** a requisição cria um escopo; AssetService e AssetRepository recebem o contexto daquele escopo. DbContext não é thread-safe e não é compartilhado como singleton.

**Alternativa:** construir dependências com `new` nos Controllers; aumenta acoplamento e torna testes isolados difíceis.

**Exercício:** explique por que Task.WhenAll em duas consultas do mesmo DbContext seria incorreto, enquanto é apropriado em duas requisições Fetch independentes.

## 6. Controllers e status HTTP

**Conceito:** um Controller recebe entradas HTTP e delega o caso de uso.

**Motivo:** separar transporte e regras permite testar o service sem simular HttpContext.

**Local:** `API/Controllers/AssetsController.cs`, especialmente Create, Update e Operate.

**Na prática:** Create chama CreateAsync e retorna CreatedAtAction com Location; as movimentações retornam 204. Controllers não consultam DbContext nem repositories.

**Alternativa:** colocar LINQ e alterações EF diretamente no Controller; isso mistura persistência com transporte e multiplica validações.

**Exercício:** documente qual resposta deve ocorrer para um ativo ausente, fora do escopo, alterado por outro usuário e cadastrado com código repetido.

## 7. Services e casos de uso

**Conceito:** service de aplicação orquestra uma operação com contexto de usuário e entidades relacionadas.

**Motivo:** saber se o departamento existe/está ativo exige persistência; isso não pertence à entidade isolada.

**Local:** `Application/Services/AssetService.cs`, ValidateDirectory e OperateAsync; `MaintenanceService.cs`.

**Na prática:** o service verifica permissão, carrega entidades, compara versão, chama a regra de domínio e persiste com auditoria.

**Alternativa:** handlers CQRS/MediatR; não foram usados porque os casos de uso cabem em services explícitos sem infraestrutura de despacho.

**Exercício:** escreva um teste de service que rejeite a transferência para um departamento inexistente usando um fake mínimo do contrato.

## 8. Interfaces e inversão de dependência

**Conceito:** a camada de aplicação define os contratos de que precisa; a infraestrutura os implementa.

**Motivo:** Application não precisa conhecer EF para pedir a ficha ou salvar uma mudança auditada.

**Local:** `Application/Interfaces/Repositories/Repositories.cs` e `Interfaces/Services/ServiceContracts.cs`.

**Na prática:** ICurrentUser fornece identidade sem HttpContext; IIdentityGateway implementa a fronteira de Identity; AuthService mantém regras de aplicação sobre esse contrato.

**Alternativa:** criar interface para cada classe, mesmo sem fronteira ou substituição útil; isso não acrescentaria proteção aqui. Os services de patrimônio são tipos concretos injetados diretamente.

**Exercício:** encontre quais contratos conhecem CancellationToken e justifique por que Entity não conhece ICurrentUser.

## 9. Repositories específicos

**Conceito:** repository oferece operações adequadas ao domínio em vez de reproduzir todo o DbSet.

**Motivo:** carregar um ativo para movimentação precisa de associações ativas; uma ficha de leitura precisa de uma projeção.

**Local:** `Infrastructure/Repositories/AssetRepository.cs`, FindAsync, DetailAsync, ListAsync e SaveAsync.

**Na prática:** FindAsync mantém tracking e inclui o estado ativo; DetailAsync usa AsNoTracking e Select. SaveAsync grava o evento de auditoria na mesma unidade transacional do EF.

**Alternativa:** Generic Repository e Unit of Work adicionais; repetiriam EF sem simplificar essas consultas.

**Exercício:** compare as consultas SQL de FindAsync e DetailAsync usando logging local sem habilitar dados sensíveis.

## 10. DTOs, validação e mapeamento

**Conceito:** DTO é um contrato de entrada/saída, distinto do modelo persistente.

**Motivo:** o consumidor não pode alterar setters internos, security stamp ou status diretamente.

**Local:** `Application/DTOs/Contracts.cs`, `Domain/Common/Entity.cs` (Guard), `AssetRepository.Projection`.

**Na prática:** DataAnnotations valida formato/tamanho na API; PageQuery.Validate protege os services; Guard e métodos de entidade validam invariantes independentemente do browser. O mapeamento para DTO é explícito.

**Alternativa:** enviar entidades EF ou confiar exclusivamente em validação JavaScript; isso permitiria mass assignment e requisições inválidas por outros clientes.

**Exercício:** envie um campo `status` extra na criação e verifique que ele não altera o estado inicial definido pelo domínio.

## 11. Entity Framework Core e tracking

**Conceito:** EF mapeia entidades a tabelas e acompanha alterações para gerar SQL.

**Motivo:** persistir alterações relacionadas com controle de versão e transações sem escrever cada comando manualmente.

**Local:** `Infrastructure/Persistence/AppDbContext.cs`, configurações Fluent API e `AssetRepository.FindAsync`.

**Na prática:** um ativo rastreado é alterado pelo domínio; SaveChanges detecta alterações e novos filhos. AsNoTracking evita custo de rastreamento nas listagens que não serão salvas.

**Alternativa:** ADO.NET ou Dapper; seriam viáveis, mas exigiriam SQL e coordenação explícita das escritas, além de não atenderem ao requisito de EF/migrations.

**Exercício:** observe ChangeTracker.Entries antes/depois de Assign e identifique Asset modificado, Assignment nova, Movement nova e AuditLog novo.

## 12. LINQ, projeções e N+1

**Conceito:** IQueryable compõe expressões traduzidas em SQL; IEnumerable processa objetos em memória.

**Motivo:** filtrar, contar, agregar e paginar no servidor evita transferir todo o inventário.

**Local:** `AssetRepository.ListAsync`, `HistoryRepository.DashboardAsync` e `DirectoryRepository.EmployeesAsync`.

**Na prática:** Where e Select precedem ToListAsync; GroupBy calcula distribuições; nomes relacionados são projetados com joins/subconsultas em vez de uma consulta por linha.

**Alternativa:** materializar tudo e usar foreach consultando relações; causaria memória excessiva e N+1.

**Exercício:** obtenha o SQL da consulta com ToQueryString em um experimento local e localize OFFSET/FETCH e a busca por série.

## 13. Migrations e modelo congelado

**Conceito:** migration descreve uma evolução de esquema; snapshot representa o último modelo persistente.

**Motivo:** banco e código precisam evoluir de forma revisável e reproduzível.

**Local:** `Infrastructure/Persistence/Migrations/`, `API/Extensions/DesignTimeDbContextFactory.cs` e `scripts/schema.sql`.

**Na prática:** a migration inicial aplica o SQL capturado do modelo EF. O Designer mantém metadados shadow congelados; o snapshot atual os reutiliza. Antes de aplicar, has-pending-model-changes deve confirmar equivalência. Essa checagem está pendente neste host por bloqueio do Windows.

**Alternativa:** EnsureCreated dispensa histórico de migrations, mas não é estratégia de evolução para este sistema. Não substitua MigrateAsync por ele nos testes para mascarar diferenças.

**Exercício:** em ambiente autorizado e banco descartável, aplique a migration, confira __EFMigrationsHistory e gere uma alteração de coluna; revise o diff antes de aplicar.

## 14. Relacionamentos SQL e índices

**Conceito:** FKs preservam referências; índices únicos e checks garantem restrições mesmo sob concorrência.

**Motivo:** uma consulta prévia em memória não impede que outra requisição insira a mesma associação.

**Local:** `Persistence/Configurations/EntityConfigurations.cs`, AssignmentConfiguration e MaintenanceConfiguration.

**Na prática:** índice único em AssetId WHERE ReturnedAt IS NULL permite vários históricos encerrados e apenas uma associação ativa. Restrict impede excluir departamento referenciado.

**Alternativa:** validar apenas com AnyAsync; duas requisições poderiam obter false simultaneamente.

**Exercício:** execute Verify-SqlSchema.ps1 e explique por que múltiplas séries null são permitidas, mas duas séries informadas iguais são rejeitadas.

## 15. Transações e atomicidade

**Conceito:** uma transação garante que alterações relacionadas sejam confirmadas ou desfeitas em conjunto.

**Motivo:** não pode existir ativo InUse sem associação por falha entre dois INSERT/UPDATE.

**Local:** `DatabaseTransactionFilter.OnActionExecutionAsync`, `AppDbContext.SaveAuditedAsync`, `IdentityGateway.CreateAsync`.

**Na prática:** o filtro envolve validação/leitura/escrita do patrimônio em isolamento serializável; Identity usa transações próprias nas operações que exigem várias chamadas. O commit antecede o envio do resultado.

**Alternativa:** SaveChanges isolado já oferece atomicidade de seus comandos, mas não protege a janela de validação de um departamento que pode ser desativado simultaneamente.

**Exercício:** force uma FK inválida em um teste SQL exclusivo e comprove que nenhuma parte da operação e nenhum evento de sucesso foi persistido.

## 16. Concorrência otimista e deadlocks

**Conceito:** rowversion detecta gravação baseada em uma leitura antiga; isolamento/locks coordenam transações simultâneas.

**Motivo:** duas abas não devem sobrescrever edições ou entregar o mesmo ativo silenciosamente.

**Local:** `Application/Common/Concurrency.cs`, Mapping.Base, handler de DbUpdateConcurrencyException e teste Concurrent_assignment_requests_have_exactly_one_winner.

**Na prática:** o DTO traz a versão da leitura; o service compara; o UPDATE ainda usa a versão original no WHERE. A versão muda no SQL, não é um relógio do frontend. Deadlock gera 409 e exige nova leitura.

**Alternativa:** último escritor vence; perderia atualizações. Lock pessimista em todo o agregado pode reduzir corridas, mas não elimina o risco de deadlock nem substitui índices.

**Exercício:** abra a mesma ficha em duas sessões, altere em uma e tente salvar na outra. Confirme 409 e ausência de sobrescrita.

## 17. JWT e Identity

**Conceito:** Identity gerencia usuários/senhas; JWT transporta claims assinadas de uma sessão curta.

**Motivo:** manter hashing e validação em componentes conhecidos, com contratos claros para a API.

**Local:** `Infrastructure/Identity/IdentityGateway.cs`, `Authentication/JwtSettings.cs`, AddInfrastructure.

**Na prática:** login usa CheckPasswordAsync e emite token HS256 de 15 minutos. JwtBearer verifica emissor, audiência, algoritmo, assinatura e tempo. O stamp é verificado no SQL em cada requisição.

**Transporte:** o JWT continua assinado e validado por JwtBearer, mas viaja em cookie HttpOnly/Secure/Strict. Cookie é o transporte; JWT é o formato da credencial. A API configura OnMessageReceived e CSRF nativo; Identity continua responsável pelas contas e senhas.

**Exercício:** altere um caractere de um token de teste e confirme 401; nunca envie tokens reais a decodificadores públicos.

## 18. Autorização por perfil e recurso

**Conceito:** autenticação determina quem é a pessoa; autorização decide o que ela pode fazer e sobre quais registros.

**Motivo:** ocultar menus não impede uma chamada Fetch manual a um equipamento de outra pessoa.

**Local:** atributos Authorize dos Controllers, `AssetService.Scope`, `CurrentUser`, testes Employee_resource_scope_roles_and_revocation_are_enforced.

**Na prática:** Employee recebe filtro de associação ativa; um ID fora do escopo retorna 404. Técnico não administra usuários nem auditoria.

**Alternativa:** checar apenas a role no Controller; deixaria recursos individuais expostos.

**Exercício:** crie dois colaboradores de teste com identidades distintas e comprove que cada um vê somente seu próprio equipamento.

## 19. Fetch API e cliente HTTP

**Conceito:** Fetch envia requisições; um cliente central trata cabeçalhos, erros e sessão.

**Motivo:** evitar repetir a montagem do bearer e o tratamento de 401 em cada tela.

**Local:** `API/wwwroot/js/api.js`, funções api, query e options.

**Na prática:** api serializa JSON, aplica timeout, verifica response.ok e lê Problem Details; options percorre páginas para não truncar seletores em 100 registros. O JWT não chega ao JavaScript. As escritas incluem o request token CSRF em memória; no carregamento, `/api/auth/me` restaura usuário e expiração.

**Alternativa:** Axios ou armazenamento em localStorage; não são necessários para esta stack e a persistência do token aumentaria o risco em XSS.

**Exercício:** desconecte temporariamente o servidor e confirme que um formulário mantém os valores e exibe erro sem fechar o modal.

## 20. Async/await e cancelamento

**Conceito:** async aguarda I/O sem manter uma thread bloqueada; CancellationToken permite interromper trabalho desnecessário.

**Motivo:** SQL e rede têm latência; bloquear com Result/Wait reduz a capacidade do servidor.

**Local:** métodos Async dos services/repositories, token de ação nos Controllers, fetch com AbortSignal.timeout.

**Na prática:** o token de requisição passa a ToListAsync, SaveChangesAsync, BeginTransactionAsync e CommitAsync. UserManager não possui o mesmo parâmetro público; o gateway verifica cancelamento na fronteira e nas operações EF que controla.

**Alternativa:** chamadas síncronas bloqueantes ou Task.Run para I/O; Task.Run não melhora I/O já assíncrono.

**Exercício:** coloque um breakpoint no repository e acompanhe o token ao cancelar uma requisição pelo navegador.

## 21. DOM seguro, acessibilidade e responsividade

**Conceito:** texto não confiável deve ser tratado como texto; controles semânticos ajudam teclado e tecnologias assistivas.

**Motivo:** um nome contendo HTML não pode executar script ao aparecer em uma tabela.

**Local:** `wwwroot/js/ui.js`, h, inputField, dialog e formDialog; `css/layout.css`; `index.html`.

**Na prática:** h cria nós e adiciona strings como texto. Modais usam dialog/showModal, labels envolvem os inputs, mensagens têm role alert/status, há foco visível e breakpoint móvel.

**Alternativa:** concatenar HTML com dados de usuário; seria vulnerável sem escaping correto e consistente.

**Exercício:** cadastre uma categoria de teste contendo `<b>texto</b>` e confirme que os sinais aparecem como texto. Teste Tab, Escape e o link de pular para o conteúdo.

## 22. Exceções e Problem Details

**Conceito:** falhas de negócio e de infraestrutura devem produzir respostas consistentes sem detalhes internos.

**Motivo:** clientes precisam diferenciar 400, 404 e 409, enquanto stack traces ficam no servidor.

**Local:** `Domain/Exceptions/BusinessException.cs`, `API/Middlewares/ExceptionHandler.cs`, `js/api.js`.

**Na prática:** ConflictException vira 409; índice duplicado SQL também; erro inesperado gera mensagem genérica e traceId. DataAnnotations usa a resposta padrão de validação do ApiController.

**Alternativa:** try/catch em cada Controller; duplicaria regras e poderia expor mensagens SQL acidentalmente.

**Exercício:** crie dois ativos com o mesmo patrimônio e compare o corpo de erro com uma entrada de formulário inválida.

## 23. Testes unitários

**Conceito:** testar uma regra isolada com entradas e resultados observáveis.

**Motivo:** detectar regressões no fluxo de estados sem depender de SQL para cada cenário.

**Local:** `tests/AssetControl.UnitTests/AssetRulesTests.cs` e `ApplicationTests.cs`.

**Na prática:** testes de domínio criam entidades reais; o fake AssetReader captura o escopo solicitado pelo service, sem simular detalhes do EF. Theory combina manutenção com/sem associação e conclusão/cancelamento.

**Alternativa:** mockar toda propriedade do domínio; isso testaria a configuração de mocks, em vez da regra implementada.

**Exercício:** acrescente um teste para aquisição futura e um para enum de manutenção inválido, verificando que nada foi persistido/criado.

## 24. Testes de integração e limites da evidência

**Conceito:** testar componentes reais juntos, incluindo o provedor relacional usado em produção.

**Motivo:** InMemory não valida índices filtrados, FKs, rowversion ou transações do SQL Server.

**Local:** `tests/AssetControl.IntegrationTests/SqlServerFixture.cs`, `ApiWorkflowTests.cs`, `scripts/Verify-SqlSchema.ps1`.

**Na prática:** fixture cria base aleatória exclusiva, aplica migrations, provisiona conta aleatória e hospeda API com WebApplicationFactory. Os testes verificam estados HTTP, persistência, acesso individual, unicidade, rollback e corrida de entrega.

**Alternativa:** usar o banco de desenvolvimento ou um fake relacional; o primeiro arrisca dados e o segundo não comprova o comportamento específico do SQL Server.

**Exercício:** em ambiente autorizado, execute os testes com ASSETCONTROL_TEST_SQL e confira a remoção da base. Se falhar antes da execução por política do SO, registre como bloqueado, nunca como aprovado ou falha de regra de negócio.

## Desafios independentes, fora da implementação inicial

### Exportar equipamentos para CSV

Requisitos: autorização equivalente à listagem, filtros preservados, paginação/streaming e escape de delimitadores, aspas e linhas. Evitar fórmulas executáveis ao abrir em planilha. Aceitação: colaborador não exporta ativos de terceiros; conteúdo confere com a consulta; nomes com acentos/aspas/linhas abrem corretamente; volume grande não exige carregar tudo em memória.

### Cadastro de fornecedores

Requisitos: entidade própria com nome, documento empresarial e contato; vínculo opcional com ativo; unicidade adequada e desativação preservando histórico. Aceitação: migrations revisadas, DTOs/rotas/tela e testes para duplicação e fornecedor inativo; nenhuma quebra em equipamentos sem fornecedor.

### Garantias

Requisitos: início/fim de garantia e prestador opcional; término não antecede início; consulta de vencimentos. Aceitação: datas válidas no servidor/banco, filtro por vencimento, testes de fronteira e ficha mostrando equipamentos sem garantia sem erro.

### Custo de manutenção por departamento

Requisitos: definir se considera departamento no momento da manutenção ou atual, período, somente custos confirmados e moeda/precisão coerentes. Aceitação: explique o critério histórico, teste transferência entre departamentos, agregação feita no SQL e acesso limitado a perfis de gestão.

### Histórico detalhado de alterações cadastrais

Requisitos: campos alterados, antes/depois, autor e horário, com allowlist de campos não sensíveis; acesso somente leitura. Aceitação: gravação atômica, cobertura de alterações concorrentes, nenhum hash/senha/token/stamp/connection string registrado, paginação e política de retenção documentadas.

Esses desafios não precisam ser implementados para utilizar os módulos principais. Não existe implementação oculta ou parcial deles no código atual.
