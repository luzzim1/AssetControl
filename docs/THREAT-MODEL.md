# Modelo de ameaças do AssetControl

Escopo: aplicação monolítica .NET 10 com frontend estático e API na mesma origem, JWT em cookie, Identity e SQL Server. STRIDE orienta a análise; não se trata de certificação ASVS ou pentest externo. O navegador, IDs, filtros, JSON e cabeçalhos enviados pelo cliente são entradas não confiáveis.

## Ativos e fronteiras de confiança

- Navegador → HTTPS/API: credenciais, cookies, token CSRF, DTOs e identificadores manipuláveis.
- API → Application/Domain: autorização e transições de negócio; o menu não é controle de acesso.
- Infrastructure → SQL Server: conta de execução limitada, transações, rowversion, constraints e registros históricos.
- Operador → migrations/provisionamento: privilégios administrativos separados da execução cotidiana.
- Diretório local/histórico Git → repositório público: segredos, configurações privadas, evidências e metadados precisam permanecer fora da publicação.
- Dependências/build/CI → artefatos: restauração de pacotes, ferramentas locais e permissões de workflows.

Recursos protegidos: contas e hashes Identity, chave JWT, connection string, inventário, vínculos individuais, dados de colaboradores, histórico de movimentação/manutenção e auditoria. Logs não devem conter credenciais, JWT ou payloads sensíveis.

## Pontos de entrada

- Públicos: `POST /api/auth/login`, `GET /api/auth/csrf`, arquivos de `wwwroot`; Swagger somente em Development.
- Autenticados: `/api/auth/me`, logout, troca de senha, listagem/ficha/histórico de equipamentos.
- Operacionais: criação/edição, entrega/devolução/transferência/baixa, diretórios, manutenção e dashboard.
- Administrativos: usuários/roles e auditoria.
- Locais: scripts de configuração, provisionamento explícito, migrations e ferramentas de teste.

## Matriz de permissões

| Recurso/operação | Anônimo | Administrator | Technician | Employee |
|---|---|---|---|---|
| Login/CSRF/arquivos públicos | Permitido | Permitido | Permitido | Permitido |
| Conta atual, logout, senha | 401 | Própria conta | Própria conta | Própria conta |
| Equipamentos: lista/ficha | 401 | Todos | Todos | Somente associação ativa ao vínculo |
| Histórico de equipamento | 401 | Permitido | Permitido | Equipamento autorizado e eventos do vínculo |
| Escritas de patrimônio/manutenção/diretórios | 401 | Permitido | Permitido | 403 |
| Dashboard/movimentações globais | 401 | Permitido | Permitido | 403 |
| Usuários/alteração de acesso/auditoria | 401 | Permitido | 403 | 403 |

IDs fora do escopo individual retornam 404. Filtros do cliente são combinados com o escopo imposto no servidor. Todas as escritas exigem antiforgery, inclusive login/logout; métodos seguros não devem modificar estado de negócio.

## STRIDE e testes necessários

| Ameaça | Componente | Controle existente | Risco residual/limite | Teste |
|---|---|---|---|---|
| Spoofing: senha adivinhada/enumeração | Identity/login | Hash nativo, lockout, resposta genérica e rate limit | Limite por IP/processo; revisão necessária ao usar proxy/múltiplas instâncias | Falhas controladas, contador/lockout, 429 e mensagens |
| Spoofing: JWT adulterado/expirado | JwtBearer | HS256 permitido, assinatura/issuer/audience/expiração e stamp | Roubo de chave ou credencial local; JWT assinado não é criptografia | Assinatura/algoritmo/issuer/audience/expiração inválidos |
| Tampering: CSRF | Cookies/escritas | HttpOnly/Secure/Strict e antiforgery nativo | XSS pode fazer ações na origem; SameSite não substitui CSRF | Sem token, inválido, outra sessão e troca de identidade |
| Tampering: estado/IDs/propriedades | DTOs/services/domínio | DTOs explícitos, roles, escopo e métodos de domínio | Erro em novo endpoint ou propriedade exposta indevidamente | BOLA, mass assignment, valores/datas/estados inválidos |
| Tampering: corrida/replay | EF/SQL | Transações, rowversion e índices filtrados únicos | Deadlocks/conflitos devem ser 409 e manter estado consistente | Escritas simultâneas e contagem final de vínculos/histórico |
| Repudiation: omissão/edição de eventos | SaveAuditedAsync/SQL | SaveChanges atômico, histórico append-only e permissões SQL | Administrador SQL é fronteira de confiança; auditoria não é trilha externa inviolável | Rollback, persistência conjunta e tentativa de edição/exclusão |
| Information disclosure: XSS/dados internos | DOM/HTTP/erros | Construção por nós de texto, CSP, Problem Details e DTOs | SVG constante usa innerHTML; código futuro deve manter allowlist | Marcadores HTML/JS inofensivos em navegador real; erros/arquivos internos |
| Information disclosure: segredos publicados | Git/diretório local | User Secrets e .gitignore | Um arquivo ignorado já rastreado continua publicável; histórico exige inspeção | Working tree, índice, refs, blobs removidos e candidato à publicação |
| Denial of service: consumo de recursos | API/consultas/login | Paginação limitada, cancelamento, limites do host e login | Agregações globais e custo de hashing precisam dimensionamento real | Strings/JSON/paginação/corpo controlados; sem stress test |
| Elevation of privilege | Usuários/roles e SQL | Administração no backend, stamp e conta runtime separada | Conta administrativa/SQL comprometida; revisão de privilégios | Technician/Employee contra administração, troca de role e sessão antiga |
| Supply-chain tampering | NuGet/build/CI | Pacotes explícitos e build reproduzível | Advisory novo, ação remota ou pacote transitivo vulnerável | NuGet Audit, scripts/workflows e permissões mínimas |

## Decisões e limites

Sem refresh token, registro público, upload, integração externa, pagamento, webhook ou IA na aplicação atual. A existência de cada funcionalidade deve ser reconfirmada durante a auditoria. Novos módulos exigem nova análise; não são adicionados para preencher cenários de teste.

Logout troca o security stamp e revoga todas as sessões na próxima requisição; chamadas já validadas podem terminar. Cookie expira junto com o JWT, sem renovação deslizante. HttpOnly não torna XSS inofensivo. O banco é necessário para validar atividade/stamp; indisponibilidade não pode conceder acesso.

Referências: [OWASP Top 10:2025](https://top10.owasp.org/2025/), [OWASP API Top 10:2023](https://owasp.org/API-Security/editions/2023/en/0x11-t10/), [ASVS 5.0.0](https://asvs.owasp.org/) e [OWASP .NET Security Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/DotNet_Security_Cheat_Sheet.html). Resultados de testes e riscos confirmados pertencem a SECURITY-CHECKLIST.md e ao relatório da auditoria; esta matriz não declara controles aprovados por mera presença no código.
