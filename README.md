# AssetControl

![C#](https://img.shields.io/badge/C%23-512BD4?logo=dotnet&logoColor=white)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-10-512BD4)
![SQL Server](https://img.shields.io/badge/SQL_Server-CC2927)
![JavaScript](https://img.shields.io/badge/JavaScript-ES_Modules-F7DF1E?logo=javascript&logoColor=black)
![xUnit](https://img.shields.io/badge/xUnit-testes-5C2D91)

Sistema de gestão de ativos de TI desenvolvido com C#, ASP.NET Core e SQL Server. Centraliza o cadastro de equipamentos, o vínculo com colaboradores e o histórico de movimentações e manutenções.

O projeto trata um problema comum no controle patrimonial por planilhas: identificar onde um equipamento está, quem é responsável por ele e quais operações ocorreram ao longo de seu ciclo de vida. Entregas, devoluções, transferências e baixas preservam esse histórico.

**Projeto de portfólio profissional, publicado como código-fonte. Não há implantação em produção prevista ou homologada.**

## Demonstração

As screenshots reais ainda serão adicionadas. A [pasta de capturas](docs/screenshots/README.md) contém os nomes previstos, o enquadramento de cada tela e as orientações para proteger os dados exibidos.

| Tela | Conteúdo a demonstrar |
|---|---|
| Dashboard | Indicadores do inventário e distribuições por categoria e departamento |
| Equipamentos | Listagem, filtros, situação e identificação patrimonial |
| Colaboradores | Cadastro, departamento e situação dos colaboradores |
| Ficha de equipamento | Dados do ativo, responsável, ações e histórico |
| Movimentações | Entregas, devoluções, transferências e baixas registradas |
| Manutenções | Atendimentos, situação, técnico e custos |

Não há imagens de exemplo ou links para arquivos que ainda não existem.

## Funcionalidades

| Módulo | Recursos implementados |
|---|---|
| Dashboard | Totais por situação, valor de aquisição do inventário e distribuições por categoria e departamento |
| Equipamentos | Cadastro, edição, pesquisa, filtros, paginação, ficha detalhada e baixa patrimonial |
| Colaboradores | Cadastro, edição, vínculo com departamento e ativação/desativação |
| Categorias e departamentos | Organização do inventário, edição e ativação/desativação dos cadastros |
| Movimentações | Entrega, devolução e transferência de equipamentos, com responsável pela operação e histórico |
| Manutenções | Abertura preventiva/corretiva, conclusão, cancelamento, técnico responsável e custos |
| Usuários e acesso | Administração de contas, perfis Administrador/Técnico/Colaborador, alteração de senha e logout |
| Auditoria | Consulta administrativa de operações, autor, entidade e data, sem endpoints de edição do histórico |

O perfil Colaborador consulta somente os equipamentos associados ao seu vínculo ativo. Administrador e Técnico operam o patrimônio; a administração de usuários e a auditoria são restritas ao Administrador. O inventário inicial é vazio e não existe cadastro público de contas.

## Stack tecnológica

| Tecnologia | Finalidade |
|---|---|
| C# e .NET 10 | Domínio, serviços de aplicação e backend |
| ASP.NET Core Controllers | Endpoints REST, autorização, injeção de dependência e pipeline HTTP |
| Entity Framework Core 10 | Consultas, mapeamentos, migrations e persistência |
| SQL Server | Dados relacionais, transações, constraints, índices filtrados e `rowversion` |
| ASP.NET Core Identity | Contas, perfis, hashes de senha e bloqueio por tentativas inválidas |
| JWT Bearer | Validação de tokens assinados, expiração e identidade da sessão |
| HTML, CSS e JavaScript nativo | Interface responsiva, ES Modules, Fetch e navegação no navegador |
| Swashbuckle / OpenAPI | Documentação interativa da API em Development |
| xUnit e WebApplicationFactory | Testes unitários e integração HTTP com SQL Server real |

## Arquitetura

A solução segue Clean Architecture, com regras de domínio independentes das tecnologias de persistência e HTTP.

| Camada | Responsabilidade |
|---|---|
| **Domain** | Entidades, invariantes e transições do ciclo de vida dos ativos. Sem dependências externas ou referências a outros projetos. |
| **Application** | Casos de uso, validações de contexto, DTOs e contratos de serviços e repositories. Depende somente de Domain. |
| **Infrastructure** | Implementações dos contratos, EF Core, SQL Server, migrations, Identity e emissão/validação JWT. |
| **API** | Controllers, autorização HTTP, tratamento de erros, composição das dependências e frontend estático em `wwwroot`. |

As setas abaixo representam as referências **diretas de compilação**, conferidas nos arquivos `.csproj` dos quatro projetos:

```mermaid
flowchart LR
    API["AssetControl.API"] --> Infrastructure["AssetControl.Infrastructure"]
    Infrastructure --> Application["AssetControl.Application"]
    Application --> Domain["AssetControl.Domain"]
```

A API referencia Infrastructure para compor os serviços; os tipos de Application e Domain também ficam disponíveis por referências transitivas. O fluxo de uma requisição é diferente do diagrama de dependências: Controllers chamam serviços de Application, que usam contratos de repositories implementados em Infrastructure. Os detalhes estão em [Arquitetura](docs/ARCHITECTURE.md).

## Diferenciais técnicos

| Decisão | Aplicação no projeto |
|---|---|
| Clean Architecture | Mantém regras de negócio separadas de HTTP, Identity e persistência. |
| Encapsulamento e invariantes | Métodos de domínio controlam entrega, devolução, manutenção e baixa; o cliente não define livremente o estado de um ativo. |
| Injeção de dependência | A composição ocorre na API, com serviços, repositories e contexto EF no escopo da requisição. |
| Repositories específicos | Contratos para ativos, diretórios e histórico expressam as consultas necessárias a cada caso de uso. |
| Transações de banco | Escritas patrimoniais usam uma fronteira transacional que protege validações e evita persistência parcial. |
| Concorrência com `rowversion` | Versões de registros e índices únicos protegem atualizações e associações simultâneas; conflitos retornam HTTP 409. |
| ASP.NET Core Identity | Usa os mecanismos nativos de hash de senha, perfis e lockout, sem implementação própria de criptografia. |
| Autenticação JWT | Valida assinatura, emissor, audiência e validade antes de aceitar a identidade da requisição. |
| Security Stamp | Logout, alteração de senha e mudanças de acesso revogam sessões antigas na próxima requisição. |
| Cookies HttpOnly | O JWT permanece em cookie Secure/SameSite=Strict, sem retorno ao JavaScript ou armazenamento em localStorage/sessionStorage. |
| Proteção CSRF | Antiforgery nativo valida o cabeçalho das escritas, inclusive login e logout. |
| Rate Limiting | O login limita tentativas por IP, complementando o bloqueio de conta do Identity. |
| Auditoria de operações | Alterações e eventos de auditoria são persistidos juntos; movimentações e auditoria não podem ser editadas ou apagadas pelo contexto. |
| Testes relacionais reais | A integração verifica HTTP, autorização, concorrência e estado final do SQL Server em bancos exclusivos e descartáveis. |

## Segurança e qualidade

As evidências têm dois momentos distintos, ambos registrados em 14/12/2026:

| Verificação | Auditoria anterior | Preparação da publicação |
|---|---|---|
| Build Release | Aprovado, sem avisos ou erros | Repetido e aprovado, sem avisos ou erros |
| Testes unitários | 32 aprovados | 32 aprovados novamente |
| Integração com SQL Server | 22 aprovados, sem testes ignorados | Não repetida |
| Navegador real | Sete grupos de cenários aprovados no Chrome | Não repetidos |
| JavaScript | Cinco testes auxiliares e nove módulos analisados | Verificações repetidas e aprovadas |
| Dependências e publicação | Auditoria NuGet, revisão de segredos, histórico e artefatos | Restore com auditoria estrita e guard de publicação aprovados |

Os testes auxiliares de JavaScript usam Fetch e timers simulados; não substituem os testes de navegador ou SQL. A auditoria também verificou autorização por perfil e recurso, cookies, CSRF, revogação, XSS, concorrência e rollback.

O parecer é **apto com ressalvas para publicação do código-fonte**, dentro do escopo validado. Isso não constitui certificação de segurança ou aprovação para produção. O runtime local antigo não foi atualizado e não é distribuído pelo repositório; o xUnit v2 possui recomendação de manutenção. Resultados remotos de CI não são presumidos a partir da presença de um workflow.

- [Relatório da auditoria](docs/SECURITY-AUDIT.md)
- [Matriz de verificações e limitações](docs/SECURITY-CHECKLIST.md)
- [Política de segurança e comunicação de vulnerabilidades](SECURITY.md)

## Execução local

### Pré-requisitos

- SDK .NET 10 compatível com `global.json`, que define `10.0.401` com `rollForward: latestFeature`.
- Runtimes .NET e ASP.NET Core atualizados e suportados. Na auditoria de 14/12/2026, o patch corrigido da linha 10 é **10.0.16**; consulte os [downloads oficiais Microsoft](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) para patches posteriores. Escolher um SDK não atualiza o runtime instalado.
- SQL Server de desenvolvimento, banco exclusivo do projeto e identidades separadas para migrations e execução.
- Certificado HTTPS de desenvolvimento confiável. Não ignore falhas de validação TLS.
- Node.js somente para as verificações auxiliares de JavaScript e publicação; `sqlcmd` é opcional para a verificação independente do esquema.

### Passos essenciais

```powershell
git clone https://github.com/luzzim1/AssetControl.git
cd AssetControl
dotnet restore
dotnet tool restore
dotnet build
```

Antes de iniciar a API, siga o [guia de desenvolvimento local](docs/LOCAL-DEVELOPMENT.md) para criar o banco, aplicar migrations, configurar User Secrets e provisionar o primeiro administrador. A aplicação não cria o banco nem o administrador automaticamente ao iniciar.

Com a configuração concluída:

```powershell
dotnet run --project src/AssetControl.API --launch-profile https
```

Acesse [https://localhost:7178](https://localhost:7178) e entre com a conta provisionada. No Visual Studio, abra `AssetControl.sln`, defina `AssetControl.API` como projeto de inicialização, selecione o perfil **https** e pressione **F5**. Swagger está disponível em `/swagger` somente em Development.

Frontend e API usam a mesma origem. O reload restaura a sessão por `/api/auth/me` até a expiração original do JWT. Nunca versione connection strings com credenciais, senhas ou chaves; não use uma conta SQL administrativa no runtime da aplicação. Migrations e testes devem usar apenas bancos autorizados.

## Documentação técnica

| Finalidade | Documento |
|---|---|
| Arquitetura e decisões | [Camadas, dependências e fluxo de execução](docs/ARCHITECTURE.md) |
| Regras de negócio | [Estados, invariantes e operações patrimoniais](docs/BUSINESS-RULES.md) |
| Banco de dados | [Modelo relacional, índices, constraints e migrations](docs/DATABASE.md) |
| API | [Rotas, contratos, permissões e exemplos operacionais](docs/API.md) |
| Autenticação | [JWT, cookies, CSRF e revogação](docs/AUTHENTICATION.md) |
| Segurança | [Controles](docs/SECURITY.md), [auditoria](docs/SECURITY-AUDIT.md), [checklist](docs/SECURITY-CHECKLIST.md) e [política](SECURITY.md) |
| Desenvolvimento local | [Configuração SQL, secrets, provisionamento e F5](docs/LOCAL-DEVELOPMENT.md) |
| Testes | [Como executar as verificações](docs/TESTING.md) e [resultados e cronologia](docs/VALIDATION.md) |
| Guia de estudos | [Trilha e exercícios](docs/STUDY-GUIDE.md) e [preparação para entrevistas](docs/INTERVIEW-GUIDE.md) |

## Limitações conhecidas

- O bloqueio `0x800711C7` do Controle de Aplicativos do Windows foi registrado nas etapas iniciais de 09/12/2026. As execuções posteriores de 14/12 aprovaram as integrações SQL e os testes de navegador. A descrição antiga de um bloqueio permanente estava desatualizada; esses resultados não comprovam nem pressupõem alteração de políticas do Windows. Consulte a [cronologia de validação](docs/VALIDATION.md).
- O runtime local anterior ao patch de segurança continua como requisito pendente do ambiente de execução. Não é distribuído pelo Git e não foi declarado corrigido.
- Não há refresh token: após a expiração é necessário novo login. O rate limit atual é por IP e processo, sem coordenação entre instâncias.
- Não foram executados testes agressivos de carga, pentest externo ou homologação de produção. A auditoria não representa cobertura integral de ASVS.
- Não há upload de fotos, importação, exportação CSV/PDF, fornecedores, garantias ou notificações externas. A auditoria registra operações, sem um diff detalhado de todos os campos alterados.
- As chaves compostas padrão do Identity têm avisos de tamanho máximo documentados para SQL Server. Os IDs internos são GUIDs em texto; login externo não é exposto. A manutenção do xUnit v2 está registrada no relatório de segurança.
- As seis screenshots reais da seção de demonstração ainda precisam ser fornecidas.

## Autor

**Gabriel Luzzim Barbosa Vidal**

[GitHub](https://github.com/luzzim1) · [LinkedIn](https://www.linkedin.com/in/gabriel-luzzim/)
