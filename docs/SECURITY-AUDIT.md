# Auditoria de segurança — 14/12/2026

## Resumo executivo

A auditoria combinou revisão estática, STRIDE, testes xUnit com SQL Server real, Chrome real, análise de dependências e varredura do diretório/histórico Git. O escopo final definido pelo proprietário é **publicação exclusiva de código-fonte de portfólio no GitHub, sem implantação em produção**. A entrega posterior foi autorizada para commits e push, sem reescrever os cinco commits originais, instalar runtimes ou alterar Windows/SQL Server.

Foram registrados **oito achados: zero críticos, dois altos, cinco baixos e um informativo**. **Seis foram corrigidos e retestados**; permanecem um achado alto de plataforma (runtime anterior ao patch exigido) e uma recomendação informativa de manutenção do framework de testes. A gravidade dos advisories é a do fornecedor; não foi executada exploração de DoS nem se afirma que todos os vetores de um pacote estão expostos pela aplicação.

| Gravidade | Achados | Corrigidos e retestados | Pendentes |
|---|---:|---:|---:|
| Crítica | 0 | 0 | 0 |
| Alta | 2 | 1 | 1 |
| Média | 0 | 0 | 0 |
| Baixa | 5 | 5 | 0 |
| Informativa | 1 | 0 | 1 |

Advisories individuais não são somados novamente como se cada ocorrência transitiva fosse um achado diferente. Essa contagem preserva os resultados da auditoria anterior. F-02 é uma pendência do ambiente de execução, não um runtime incluído no repositório; não bloqueia a publicação das fontes e não foi declarado corrigido. A recomendação informativa sobre xUnit permanece. Melhorias preventivas e ressalvas de publicação constam separadamente.

## Revisão final para publicação de fontes

### Entrega autorizada

Repositório: [luzzim1/AssetControl](https://github.com/luzzim1/AssetControl). O remoto estava vazio na inspeção; origin foi configurado e a branch local passou de master para main, preservando os commits. A autoria configurada foi comparada aos cinco commits existentes e preservada, sem reproduzir e-mails nos relatórios.

As correções foram incorporadas em `3ef619a` (`fix(security): secure sessions and preserve asset integrity`) e os controles de publicação em `a74ce5a` (`ci(security): guard source publication and audit dependencies`). O commit de documentação reúne os guias técnicos e resultados. O push autorizado envia somente main, sem force/mirror ou referências locais de ferramentas; sua confirmação remota ocorre após as verificações, sem antecipar sucesso neste registro de preparação.

O restore com auditoria NuGet estrita e o build Release passaram sem avisos/erros; foram repetidos os 32 unitários, cinco testes auxiliares de autenticação e a análise sintática dos nove módulos JavaScript. Nenhum teste SQL ou navegador foi repetido nesta entrega; os resultados anteriores de 22 integrações SQL e sete grupos Chrome permanecem evidências históricas. Nenhum banco ou runtime local foi alterado.

O proprietário determinou **não adicionar licença**. Nenhum arquivo LICENSE ou concessão de direitos foi acrescentado; o parecer trata da segurança da publicação das fontes, sem atribuir uma licença open source por presunção. Veja a [orientação do GitHub sobre licenciamento](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/customizing-your-repository/licensing-a-repository).

### Snapshot anterior aos commits de entrega

| Verificação executada | Resultado |
|---|---|
| Candidatos públicos | 109 arquivos; 91 entradas no índice e zero alterações em staging |
| Histórico e referências | Cinco commits na branch master; 202 blobs e 207 objetos de conteúdo/mensagens examinados, incluindo objetos locais fora da branch |
| Segredos | Zero correspondências de credenciais reais conhecidas ou padrões de segredo confirmados no escopo examinado; valores nunca publicados |
| Privacidade | Zero correspondências de metadados privados da máquina nos candidatos públicos ou na história alcançável de master; autoria Git preservada |
| Binários/runtimes | Zero binários, executáveis ou arquivos compactados identificados nos candidatos e blobs examinados, por extensão e conteúdo |
| Artefatos locais | bin/obj, .vs, .local, evidências, certificados privados e instaladores não estão no índice; instaladores preparados permanecem ignorados |
| Dependências atuais | Nova consulta NuGet Audit com transitivos, seis projetos, zero problemas de consulta e zero pacotes vulneráveis resolvidos apontados |
| Configurações | appsettings sem conexão/senha/chave JWT preenchida; launchSettings com URLs locais de desenvolvimento; segredos externos ao Git; workflow com permissões mínimas e sem credenciais |
| Prevenção | Guard de publicação com canários e análise de histórico aprovado; .gitignore e guard reforçados para rejeitar executáveis, assemblies e pacotes binários |
| Execução | Build, SQL e navegador da auditoria anterior não foram repetidos nesta etapa; não houve mudança na lógica da aplicação |

O snapshot acima foi obtido antes dos commits de entrega autorizados; suas correções agora integram o histórico de main. Commits antigos conservam manifestos de dependências anteriores aos patches; não representam a versão atual aprovada e não foram reescritos. Nenhum desses manifestos contém um runtime ou pacote binário incorporado.

O Git mantém nomes/e-mails de autoria como metadados. Os valores foram verificados e não foram reproduzidos nem alterados nos relatórios. Referências locais de ferramentas não devem ser enviadas por push indiscriminado ou --mirror.

## Escopo e linha de base

O estado inicial da auditoria continha alterações preexistentes, preservadas. Foram registrados status, índice, referências, commits e hashes dos arquivos antes das correções. Os registros abaixo precedem a entrega autorizada; nenhum histórico ou autoria foi reescrito.

| Verificação | Antes | Depois |
|---|---|---|
| Restore | Aprovado | Aprovado com pacotes corrigidos |
| Build Release | Zero avisos/erros | Zero avisos/erros |
| Unitários | 31 aprovados | 32 aprovados |
| Integração | 8 aprovados; 2 falhas | 22 aprovados; zero falhas/skips |
| Navegador | Sem homologação anterior desta auditoria | Sete grupos de cenários reais no Chrome aprovados |
| Frontend auxiliar | Suite existente disponível | Cinco testes de módulos e nove módulos parseados |
| NuGet Audit | Três advisories distintos | Nenhum pacote vulnerável resolvido apontado |
| Analisadores nativos de segurança | Build inicial registrado | Nenhum diagnóstico emitido na execução selecionada |

Os testes relacionais usaram apenas bases exclusivas. A sequência preparada para CI também foi validada no LocalDB de usuário; a instância criada automaticamente para essa verificação foi removida após confirmar ausência de bancos e sessões de usuário. O serviço SQL global e os dados da aplicação foram preservados.

## Achados e correções

### F-01 — Pacotes com advisories conhecidos — Alta — CORRIGIDO E RETESTADO

O inventário inicial identificou pacotes diretos/transitivos afetados. A atualização foi restrita à cadeia necessária: Identity/EF Core e ferramenta EF em 10.0.16, com pin explícito de `Microsoft.Bcl.Cryptography` 10.0.16. Não foram atualizados indiscriminadamente xUnit, Swashbuckle ou demais pacotes.

| Advisory | Gravidade do fornecedor | Condição descrita | Versão corrigida na linha .NET 10 |
|---|---|---|---|
| [CVE-2026-128145 / GHSA-jhxf-6qff-p2jg](https://github.com/advisories/GHSA-jhxf-6qff-p2jg) | Alta | Consumo excessivo de CPU ao validar JSON/CBOR preparado | 10.0.16 |
| [CVE-2026-133289 / GHSA-fq9x-gv3c-8fxr](https://github.com/advisories/GHSA-fq9x-gv3c-8fxr) | Alta | Normalização Unicode custosa no Identity | 10.0.16 |
| [CVE-2026-136581 / GHSA-47j5-f64q-w7xc](https://github.com/advisories/GHSA-47j5-f64q-w7xc) | Moderada | Verificação de limites em processamento de passkeys | 10.0.16 |

Passkeys não fazem parte dos fluxos atuais, mas o pacote afetado foi corrigido. O reteste de pacotes diretos/transitivos ficou sem ocorrências e os testes funcionais/de segurança passaram. Isso não atualiza o runtime compartilhado, tratado no F-02.

### F-02 — Runtime compartilhado anterior ao patch de segurança — Alta — AMBIENTE LOCAL, NÃO DISTRIBUÍDO

O inventário local encontrou .NET/ASP.NET Core 10.0.12, anterior ao 10.0.16 indicado pelos advisories. A entrega de componentes pelo runtime é independente do inventário de pacotes NuGet: um NuGet Audit limpo não prova que o host está corrigido.

Para executar o projeto, é necessário utilizar versões atualizadas e suportadas dos runtimes .NET e ASP.NET Core. Na revisão de 14/12/2026, o patch corrigido da linha 10 é 10.0.16; patches posteriores devem ser verificados nos [downloads oficiais Microsoft](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) e [metadados oficiais](https://builds.dotnet.microsoft.com/dotnet/release-metadata/10.0/releases.json). O global.json seleciona SDK, não instala nem atualiza runtimes. Não foi executado payload de exaustão de CPU.

**Escopo final:** a atualização administrativa foi retirada do trabalho solicitado. Nenhum instalador será executado e não haverá nova solicitação de elevação nesta etapa. O runtime local não foi atualizado nem declarado corrigido. Não há binário de runtime ou instalador no candidato público ou nos blobs Git examinados; cada colaborador é responsável por preparar um ambiente suportado antes da execução local. Evidências e instaladores preparados permanecem somente em pasta ignorada.

### F-03 — Deadlock encapsulado retornava 500 — Baixa — CORRIGIDO E RETESTADO

O teste concorrente reproduziu SQL 1205 dentro de `DbUpdateException`/`InvalidOperationException`. O handler reconhecia apenas `SqlException` diretamente. A operação perdedora retornava 500, apesar de o banco preservar um único vencedor.

`ExceptionHandler` agora procura especificamente SQL 1205 na cadeia de causas e retorna 409, sem devolver detalhes internos nem repetir automaticamente a escrita. Associação e manutenção concorrentes foram retestadas, verificando também o estado final SQL.

### F-04 — Busca de auditoria não correlacionava manutenção ao equipamento — Baixa — CORRIGIDO E RETESTADO

Os eventos existiam, mas os de manutenção usam o ID da manutenção. Pesquisar somente o ID do equipamento omitia esses eventos da visão consultada. Não foi constatada perda de gravação dos eventos.

`HistoryRepository.AuditAsync` passou a incluir manutenções vinculadas quando o filtro é um ID de equipamento, por consulta parametrizada. Nenhum histórico foi reescrito e a permissão de auditoria permanece administrativa. O workflow anterior passou com suas assertions preservadas.

### F-05 — Data de aquisição ausente persistia o valor default — Baixa — CORRIGIDO E RETESTADO

A propriedade não anulável recebia a data inicial do tipo quando omitida no JSON. A validação verificava apenas datas futuras. O teste reproduziu criação 201 sem data.

O domínio agora rejeita data default, protegendo também consumidores fora da API. Teste unitário e chamada HTTP confirmaram rejeição 400 sem persistência.

### F-06 — Cabeçalhos de segurança ausentes em erros tratados — Baixa — CORRIGIDO E RETESTADO

O tratamento de exceções limpava os headers definidos antes da falha. A resposta 500 preservava o erro genérico, mas perdia CSP/nosniff/proteção de frame.

Os headers passaram a ser aplicados em `Response.OnStarting`. Uma falha controlada confirmou o erro genérico, ausência do canário interno, headers presentes e `no-store`. A política visual/CSP existente foi preservada.

### F-07 — Metadados da máquina em documento publicável — Baixa — CORRIGIDO E RETESTADO

O guia local continha identificação/configuração específica da máquina. Ele foi substituído por instruções genéricas; o original e sua reversão específica foram preservados somente na pasta ignorada de evidências. Identificadores de políticas foram retirados dos relatórios públicos.

Objetos Git locais contendo metadados foram identificados fora da história alcançável por `master`. Nenhuma credencial real foi identificada nesses objetos. Não houve reescrita ou limpeza automática de referências. O proprietário deve revisar a autoria pretendida e publicar apenas a branch escolhida, evitando `push --mirror` ou envio indiscriminado de referências locais.

### F-08 — xUnit v2 marcado como Legacy — Informativa — MANUTENÇÃO PENDENTE

O inventário `--deprecated --include-transitive` identificou [`xunit` 2.9.3](https://www.nuget.org/packages/xunit/2.9.3) e quatro componentes transitivos v2 marcados como Legacy, repetidos nos dois projetos de testes. Não se trata de dez vulnerabilidades distintas nem de dependências da aplicação em produção; NuGet Audit não apontou advisory para esses pacotes.

A alternativa indicada pelo produtor é a família `xunit.v3`. A troca envolve fixtures/lifetimes e deve ser uma migração de testes revisada separadamente, sem alterar assertions para obter aprovação artificial. O framework existente foi preservado nesta auditoria; não houve atualização indiscriminada ou migração de infraestrutura de testes não solicitada.

## Segredos e histórico

A varredura leu os arquivos do diretório, incluindo ocultos, ignorados e artefatos binários, excetuando a pasta de evidências criada nesta auditoria. Comparou em memória três valores locais sensíveis, sem imprimi-los, e examinou padrões de credenciais. Também inspecionou todos os blobs, commits e tags disponíveis, inclusive objetos não alcançáveis pela branch de publicação, além de índice, reflogs e referências.

No snapshot da revisão final, foram lidos 2.321 arquivos e 207 objetos Git de conteúdo/mensagens, sem arquivo ilegível. Os candidatos foram triados: versões de assemblies confundidas com endereços privados, caminhos de diagnóstico, referências a variáveis de senha em testes e metadados locais. Nenhum valor real dos segredos comparados foi encontrado em arquivo candidato à publicação ou histórico inspecionado. Não houve indicação de revogação obrigatória por vazamento encontrado nesta auditoria.

Gitleaks não estava instalado. A alternativa complementar faz comparação exata e padrões conhecidos; não tem a mesma cobertura de todo detector de entropia, arquivo compactado/cifrado ou formato proprietário. Não se afirma que todo segredo possível foi detectado. O guard público adiciona canários, varredura de histórico e bloqueio de arquivos locais sensíveis; ele complementa a revisão humana e o Secret Scanning do GitHub.

Uma cópia de senha inicial ainda pode existir no User Secrets local. Sua validade não foi testada contra uma conta real; não se usaram dados pessoais ou contas reais nos testes de autenticação. Depois da troca da senha inicial, o proprietário deve remover a cópia, conforme o guia local. User Secrets não é cofre criptografado.

## Testes dinâmicos e SQL

- Roles, escopo individual/IDOR, mass assignment, JWT inválido, lockout, 429, CSRF, troca de senha/role, desativação, revogação e rollback foram exercitados por testes de integração com SQL real.
- Chrome executou login, reload e navegação, inspecionou cookies/armazenamentos, dados XSS inofensivos em nomes/descrições/notas/manutenção/pesquisa, CSP, arquivos internos, CSRF e logout/replay. TLS e sandbox foram mantidos. O processo Node recebeu somente o certificado público de desenvolvimento para validar TLS; não foi exportada chave privada nem alterada a confiança global do Windows.
- O `Expires` enviado pelo servidor coincide exatamente com a expiração informada por `/me`; a validação do JWT também é testada no servidor. O Chrome ajusta o instante interno do cookie conforme o header HTTP `Date`, de precisão limitada, por isso esse ajuste de relógio foi medido separadamente. Não foi feita uma espera real de 15 minutos.
- HSTS foi verificado no pipeline Production com hostname não excluído. O framework exclui localhost por padrão; a ausência ali não foi classificada como falha. A implantação futura ainda precisa de certificado e domínio reais.
- A conta real de execução não possui `sysadmin`, `db_owner`, DDL ou permissão de editar/excluir histórico; a conexão está criptografada. A recusa de acesso a outro catálogo foi verificada usando um banco novo exclusivo de auditoria, sem ler dados de negócio existentes.
- `TrustServerCertificate=True` continua sendo exceção de desenvolvimento local. Produção deve usar certificado SQL confiável e validação de cadeia/nome.

## DevSecOps preparado

- Workflow com pins oficiais de ações mantidas, credencial de checkout não persistida, `contents: read`, restore/audit, build, testes SQL e JS e guard de publicação. Os avisos NuGet de vulnerabilidade NU1901–NU1904 fazem a restauração falhar; o comando com essa política foi validado localmente.
- YAML validado e passos de teste exercitados localmente, incluindo LocalDB. Isso não equivale a uma execução remota do GitHub Actions.
- Dependabot semanal para NuGet e ações. Nenhum serviço remoto foi declarado habilitado: não havia remote configurado e não houve push.
- Após publicar, o proprietário deve verificar Actions, Dependabot alerts/security updates, Secret Scanning, Push Protection e canal privado de vulnerabilidades. CodeQL pode ser ativado pelo setup padrão compatível com C#; sua execução está **NÃO EXECUTADA** nesta auditoria. Não foram introduzidos serviços pagos ou credenciais de CI.

## Limites e riscos residuais

- F-02 permanece como requisito do ambiente local de execução. O projeto publica fontes, sem distribuir o runtime vulnerável. Instalação administrativa e qualquer implantação estão fora do escopo final.
- Rate limit atual é por IP e processo. Proxy e múltiplas instâncias exigem revisão de confiança e coordenação, sem aceitar cabeçalhos encaminhados arbitrários.
- Hashing e relatórios globais consomem recursos; volume real e capacidade não foram medidos por stress. O limite do host não substitui dimensionamento e monitoramento de produção.
- Logout revoga todas as sessões por security stamp na próxima requisição; chamadas já autorizadas podem terminar. HttpOnly não impede ações de um XSS na mesma origem.
- Não há refresh token, MFA, recuperação por e-mail ou provedor externo nesta versão. Adicionar esses fluxos exige novo modelo de ameaças e autorização; não foram implementados para ampliar artificialmente o escopo.
- Upload, exportação CSV, pagamentos, cupons, IA, webhooks e integrações externas/SSRF foram classificados como não aplicáveis ao inventário atual.
- Não houve pentest externo, análise de rede em produção, exploração destrutiva ou certificação de conformidade OWASP/ASVS.

## Parecer final — publicação exclusiva de código-fonte

**Publicação pública do código no GitHub: Apto com ressalvas, no escopo validado.** Os 109 candidatos públicos e os blobs Git inspecionados não apresentaram credenciais reais identificadas, binários ou runtimes incorporados. O inventário atual de dependências ficou sem alertas conhecidos. A instalação local antiga não é parte da distribuição e não impede publicar as fontes.

As correções foram incorporadas por commits autorizados e a autoria existente foi verificada. As ressalvas são manter os controles de publicação e revisão de segredos, publicar somente main e verificar separadamente os serviços remotos. Secret Scanning/Push Protection e sucesso de CI remoto não são declarados apenas porque os arquivos de configuração existem. A revisão e o scanner complementar não garantem ausência absoluta de segredos ou vulnerabilidades futuras. A ausência de licença foi uma decisão explícita do proprietário.

Não há parecer de aptidão para produção nesta etapa: implantação não está prevista nem foi homologada. A autorização de commit/push veio expressamente do proprietário e não se estende a alterações administrativas.

## Arquivos e evidências

Correções de aplicação: `Asset.cs`, `ExceptionHandler.cs`, `Program.cs`, `HistoryRepository.cs`; patches: projetos API/Infrastructure e manifesto EF. Regressões: `SecurityAuditTests.cs` e um teste adicional de domínio. Prevenção: `.gitignore`, `check-publication.cjs`, arquivos `.github` e AGENTS.md. A documentação de segurança foi atualizada sem modificar a aparência do frontend ou migrations.

| Grupo | Arquivos desta auditoria |
|---|---|
| Aplicação | `src/AssetControl.Domain/Entities/Asset.cs`; `src/AssetControl.API/Middlewares/ExceptionHandler.cs`; `src/AssetControl.API/Program.cs`; `src/AssetControl.Infrastructure/Repositories/HistoryRepository.cs` |
| Dependências | `src/AssetControl.API/AssetControl.API.csproj`; `src/AssetControl.Infrastructure/AssetControl.Infrastructure.csproj`; `dotnet-tools.json` |
| Regressões | `tests/AssetControl.IntegrationTests/SecurityAuditTests.cs`; `tests/AssetControl.UnitTests/AssetRulesTests.cs` |
| Prevenção | `.gitignore`; `scripts/check-publication.cjs`; `.github/workflows/security.yml`; `.github/dependabot.yml`; `AGENTS.md` |
| Documentação | `SECURITY.md`; `README.md`; `PLANS.md`; `docs/SECURITY.md`; `docs/THREAT-MODEL.md`; `docs/SECURITY-CHECKLIST.md`; `docs/SECURITY-AUDIT.md`; `docs/LOCAL-DEVELOPMENT.md`; `docs/VALIDATION.md` |

O diff geral contém também alterações de formatação e autenticação anteriores à auditoria. A comparação com os hashes iniciais distingue essas alterações preservadas das correções acima. A última suíte completa, após a revisão de legibilidade dos novos testes, confirmou novamente 32 unitários e 22 integrações sem skips. O guard final avaliou 109 candidatos; a consulta final de metadados encontrou zero bancos exclusivos de teste/auditoria remanescentes.

A [matriz completa](SECURITY-CHECKLIST.md) registra procedimentos, evidências sanitizadas e os cinco estados de resultado. O [modelo STRIDE](THREAT-MODEL.md) e a [política de comunicação](../SECURITY.md) complementam o relatório. Logs, TRX, inventários privados, scripts locais de auditoria e screenshots estão somente na pasta ignorada de evidências.

Referências de método: [OWASP Top 10:2025](https://top10.owasp.org/2025/), [API Top 10:2023](https://owasp.org/API-Security/editions/2023/en/0x11-t10/), [ASVS 5.0.0](https://asvs.owasp.org/), [OWASP .NET Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/DotNet_Security_Cheat_Sheet.html) e [segurança ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/security/). A seleção de referências não implica cobertura integral de todos os requisitos.
