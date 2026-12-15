# Autenticação e autorização

## Identidades

`ApplicationUser` herda `IdentityUser`. Nome, atividade e EmployeeId são campos adicionais; hashes, normalização, validação e concorrência de usuários pertencem ao Identity. `Employee` representa a pessoa na organização, independentemente de possuir acesso ao sistema. O vínculo é opcional para administradores/técnicos e obrigatório para o perfil Employee. Um colaborador não pode estar vinculado a duas identidades.

Perfis são Administrator, Technician e Employee. Os atributos Authorize limitam os endpoints, e os services verificam as permissões relevantes novamente. `AssetService.Scope` converte o vínculo do usuário em restrição SQL das consultas. Um Employee sem vínculo usa Guid.Empty, resultando em escopo vazio, e nunca consulta o inventário completo.

## Emissão e validação

1. O cliente obtém um request token em `GET /api/auth/csrf`, mantendo o cookie antiforgery, e envia `X-CSRF-TOKEN` no login.
2. `AuthController.Login` recebe e-mail/senha e chama AuthService.
3. `IdentityGateway.LoginAsync` verifica atividade, lockout e senha com UserManager.
4. Tentativas incorretas incrementam o lockout; cinco falhas bloqueiam a conta por 15 minutos.
5. O gateway emite JWT HS256 por 15 minutos, com subject, role, nome, jti, stamp de segurança e vínculo quando presente. Não há senha ou hash no token.
6. A API grava o JWT em `__Host-AssetControl.Session`, com **HttpOnly, Secure, SameSite=Strict, Path=/** e sem Domain. O JSON contém somente `{ expiresAt, user }`, nunca o JWT. O resultado interno `LoginResult` não é serializado pelo Controller.
7. `OnMessageReceived`, configurado na API, entrega o cookie ao JwtBearer. O frontend usa somente esse transporte. Sem cookie, o suporte nativo a `Authorization: Bearer` permanece para compatibilidade com clientes que já possuam um JWT; nenhuma rota passa a aceitar JWT em query string. A validação CSRF continua obrigatória em todas as escritas, independentemente do transporte.
8. JwtBearer continua validando algoritmo, assinatura, issuer, audience e expiração, com os 15 segundos de tolerância de relógio existentes. O cookie e a interface expiram no instante `exp` do JWT, sem usar essa tolerância para prolongar a sessão no navegador.
9. `OnTokenValidated` continua consultando se a conta está ativa e se o security stamp corresponde. Isso revoga sessões ao alterar acesso, senha ou realizar logout.

`Jwt:SigningKey` exige pelo menos 32 bytes de texto UTF-8. O script de configuração gera 48 bytes aleatórios em Base64. Em produção, armazene e faça rotação por mecanismo de secrets apropriado. Trocar a chave revoga todos os tokens assinados pela chave anterior.

## Ciclo de vida no frontend

**Causa raiz anterior:** `api.js` guardava o JWT em `let token = null`, preenchido no login por `auth.js`. `app.js` chamava `showLogin()` incondicionalmente ao iniciar. Um reload apagava o JWT e não executava uma verificação da sessão no servidor.

Agora o navegador envia o cookie em Fetch com `credentials: 'same-origin'`. No carregamento, `app.js` espera `restoreSession()`, que consulta `/api/auth/me`, antes de montar o shell e a rota atual. `/me` devolve usuário e a expiração original extraída da claim `exp`; não emite outro JWT nem estende a sessão. Isso mantém o login no reload e na navegação entre as telas existentes, que usam fragmentos de URL.

`auth.js` mantém apenas dados do usuário e um timer de expiração. `api.js` mantém apenas o request token CSRF em memória. Nenhum JWT é acessível ao JavaScript, localStorage ou sessionStorage. Respostas 401 durante a navegação encerram o estado visual da sessão. Uma indisponibilidade de rede ao restaurar a sessão mostra erro e opção de tentar novamente, sem presumir que a senha está incorreta.

O cookie usa `Expires` igual ao `exp` do JWT, com precisão de segundos; não há expiração deslizante, refresh token ou opção de lembrar login. Após os 15 minutos é necessário autenticar novamente. Abas que estavam suspensas podem exibir dados antigos até o timer ou a próxima resposta 401, mas o servidor continua validando cada requisição.

## Proteção CSRF nativa

`AddAntiforgery` usa o cabeçalho `X-CSRF-TOKEN` e o cookie `__Host-AssetControl.Antiforgery`, também HttpOnly/Secure/Strict, sem Domain e com Path=/. `GET /api/auth/csrf` chama `IAntiforgery.GetAndStoreTokens` e devolve somente o request token. O cabeçalho é combinado com o cookie e com a identidade autenticada pelo framework; um valor arbitrário ou um token de outra sessão não passa na validação.

O filtro global `AutoValidateAntiforgeryTokenAttribute` protege POST/PUT/PATCH/DELETE e demais métodos inseguros, incluindo **login, logout e alteração de senha**. GET/HEAD/OPTIONS/TRACE são considerados seguros pelo filtro e não devem modificar estado de negócio. `AddControllersWithViews` registra os filtros MVC nativos de antiforgery; o frontend continua sendo HTML/CSS/JavaScript estático, sem Razor ou novos pacotes.

Depois de login/logout ou mudança de senha, o frontend descarta o request token CSRF em memória. A próxima escrita obtém um novo token, agora vinculado à identidade atual. O cliente não repete automaticamente uma mutação que falhou. Falha de CSRF retorna 400 antes da ação; acesso anônimo a endpoint protegido retorna 401, e role insuficiente continua retornando 403.

`SameSite=Strict` é compatível com os fluxos atuais: login local e frontend/API na mesma origem, sem OAuth externo, iframes ou callbacks entre sites. Um futuro provedor externo exigirá revisão dessa escolha. SameSite é defesa adicional, não substitui o token CSRF. HttpOnly dificulta extrair o JWT, mas um XSS ainda pode realizar ações usando a sessão: CSP, escape de texto e prevenção de XSS continuam necessários.

## Logout e revogação

Logout continua alterando o **security stamp do Identity**, em transação com a auditoria, e só depois remove o cookie com o mesmo nome, Path, Secure e SameSite usados na criação. Alterar a senha também remove o cookie após sucesso. Desafios 401 removem cookies de autenticação inválidos ou revogados. O frontend não consegue e não precisa apagar diretamente um cookie HttpOnly.

A alteração do stamp revoga **todas as sessões daquele usuário**, inclusive outros navegadores e cópias do JWT. Não existe lista de `jti` revogados. A validade dessa revogação depende da consulta de atividade/stamp em **cada requisição**; apagar apenas o cookie não revogaria uma cópia do JWT antes de sua expiração. Se a chamada de logout falhar antes do commit, não há garantia de revogação; o frontend apresenta o erro. Requisições que já passaram pela validação antes do commit podem terminar. Outras abas descobrem a revogação na próxima chamada, e não por notificação em tempo real.

Essa estratégia preservada adiciona uma consulta SQL por requisição autenticada e requer disponibilidade do banco. O JWT não é completamente independente do servidor. Trocar a chave de assinatura continua invalidando todos os tokens assinados pela chave anterior.

## Fronteiras da arquitetura

Cookies, CSRF, expiração HTTP, Swagger e o DTO público `SessionResponse` pertencem à API. A geração e validação criptográfica do JWT e o acesso ao Identity permanecem em Infrastructure. Application/Domain não recebem dependências de HttpContext, cookies ou antiforgery. Roles, claims, filtros de recursos e serviços de aplicação foram preservados. Nenhuma migration é necessária.

## Senhas e primeiro acesso

Identity exige 12 caracteres, maiúscula, minúscula, número e símbolo. `ChangePasswordAsync` exige a senha atual e altera o stamp. O usuário entra novamente depois da mudança. Não há recuperação por e-mail, cadastro público ou redefinição administrativa de senha nesta versão.

`--provision-admin` é um comando local explícito. AdminProvisioner usa transação serializável, recusa um administrador inicial existente e cria as roles e conta com auditoria. `Provision-Administrator.ps1` lê a senha de forma oculta e remove variáveis temporárias. Não existem senhas iniciais versionadas.

## Limites e validação

O limite de login é 10 requisições/minuto por endereço remoto, sem fila. É mantido em memória no processo, adequado à execução local de uma instância. Não há confiança automática em cabeçalhos de proxy. Configurar proxy/rede ou escalar a aplicação exige revisar esse particionamento e TLS.

`CookieAuthenticationTests` cobre flags/expiração do cookie, JSON sem JWT, reload e navegação HTTP, CSRF ausente/inválido/de outra sessão/anterior ao login, logout, replay revogado, JWT expirado/adulterado e compatibilidade nativa Bearer. `ApiWorkflowTests` passou a enviar cookies e CSRF, preservando as assertions de roles, escopo, senha e desativação.

`scripts/test-authentication.cjs` usa os módulos reais do frontend em contextos JavaScript isolados, com Fetch/timers simulados: restauração após perder memória, CSRF nas mutações, logout, expiração e falha de rede. Não substitui um teste real de navegador ou de servidor. Execute:

```powershell
node --experimental-vm-modules --test scripts/test-authentication.cjs
$env:ASSETCONTROL_TEST_SQL = 'Server=localhost;Database=master;Integrated Security=True;Encrypt=True;TrustServerCertificate=True'
dotnet test tests/AssetControl.IntegrationTests -c Debug --filter 'FullyQualifiedName~CookieAuthenticationTests'
Remove-Item Env:ASSETCONTROL_TEST_SQL
```

O fixture sempre cria seu próprio banco `AssetControl_Tests_<GUID>`, recusa reutilizar um catálogo e remove somente o banco criado. Resultados e bloqueios reais desta alteração estão em PLANS.md e VALIDATION.md; uma compilação aprovada não equivale a aprovação dos cenários HTTP.

Referências: [CSRF nativo e renovação do request token após autenticar](https://learn.microsoft.com/aspnet/core/security/anti-request-forgery?view=aspnetcore-10.0) e [eventos do JwtBearer](https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.authentication.jwtbearer.jwtbearerevents?view=aspnetcore-10.0).
