# Autenticação e autorização

## Identidades

`ApplicationUser` herda `IdentityUser`. Nome, atividade e EmployeeId são campos adicionais; hashes, normalização, validação e concorrência de usuários pertencem ao Identity. `Employee` representa a pessoa na organização, independentemente de possuir acesso ao sistema. O vínculo é opcional para administradores/técnicos e obrigatório para o perfil Employee. Um colaborador não pode estar vinculado a duas identidades.

Perfis são Administrator, Technician e Employee. Os atributos Authorize limitam os endpoints, e os services verificam as permissões relevantes novamente. `AssetService.Scope` converte o vínculo do usuário em restrição SQL das consultas. Um Employee sem vínculo usa Guid.Empty, resultando em escopo vazio, e nunca consulta o inventário completo.

## Emissão e validação

1. `AuthController.Login` recebe e-mail/senha e chama AuthService.
2. `IdentityGateway.LoginAsync` verifica atividade, lockout e senha com UserManager.
3. Tentativas incorretas incrementam o lockout; cinco falhas bloqueiam a conta por 15 minutos.
4. O gateway emite JWT HS256 por 15 minutos, com subject, role, nome, jti, stamp de segurança e vínculo quando presente. Não há senha ou hash no token.
5. JwtBearer valida algoritmo, assinatura, issuer, audience e expiração (15 segundos de tolerância de relógio).
6. `OnTokenValidated` consulta se a conta está ativa e se o security stamp ainda corresponde. Isso revoga sessões imediatamente ao alterar acesso, senha ou realizar logout.

`Jwt:SigningKey` exige pelo menos 32 bytes de texto UTF-8. O script de configuração gera 48 bytes aleatórios em Base64. Em produção, armazene e faça rotação por mecanismo de secrets apropriado. Trocar a chave revoga todos os tokens assinados pela chave anterior.

## Ciclo de vida no frontend

`js/api.js` mantém o access token em variável privada. Não há localStorage, sessionStorage, cookie de autenticação ou refresh token. `auth.js` guarda o usuário e agenda expiração. Ao recarregar, a memória é perdida e o login é solicitado. Respostas 401 limpam a sessão e abrem o login; mutações não são repetidas automaticamente.

Logout revoga todas as sessões do usuário, não apenas o token daquela aba, por alterar o security stamp. Essa escolha adiciona uma consulta ao banco por requisição autenticada; o JWT não é completamente independente do estado do servidor. Não existe lista crescente de tokens revogados. A expiração curta continua útil como defesa adicional.

## Senhas e primeiro acesso

Identity exige 12 caracteres, maiúscula, minúscula, número e símbolo. `ChangePasswordAsync` exige a senha atual e altera o stamp. O usuário entra novamente depois da mudança. Não há recuperação por e-mail, cadastro público ou redefinição administrativa de senha nesta versão.

`--provision-admin` é um comando local explícito. AdminProvisioner usa transação serializável, recusa um administrador inicial existente e cria as roles e conta com auditoria. `Provision-Administrator.ps1` lê a senha de forma oculta e remove variáveis temporárias. Não existem senhas iniciais versionadas.

## Limites e validação

O limite de login é 10 requisições/minuto por endereço remoto, sem fila. É mantido em memória no processo, adequado à execução local de uma instância. Não há confiança automática em cabeçalhos de proxy. Configurar proxy/rede ou escalar a aplicação exige revisar esse particionamento e TLS.

Os testes de autorização e revogação estão em `ApiWorkflowTests.Employee_resource_scope_roles_and_revocation_are_enforced`. A execução real deles neste host foi bloqueada pelo Windows; não confunda implementação com homologação. Consulte VALIDATION.md.
