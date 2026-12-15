# API REST

Base: `/api`, JSON, mesma origem do frontend. Swagger em `/swagger` no ambiente Development. Login e obtenção de CSRF são públicos. Não há cadastro público ou DELETE de patrimônio/histórico.

Autenticação usa JWT em cookie `__Host-AssetControl.Session` (HttpOnly, Secure, SameSite=Strict). O JSON nunca devolve JWT. Antes de POST/PUT/PATCH/DELETE, obtenha `requestToken` em `GET /api/auth/csrf` e envie `X-CSRF-TOKEN`, mantendo os cookies da mesma sessão HTTPS. Obtenha outro request token após login/logout, pois ele é vinculado à identidade autenticada. Ausência ou falha de CSRF retorna 400; ausência de autenticação em recurso protegido retorna 401.

No Swagger, execute `GET auth/csrf`, copie somente `requestToken` para o parâmetro `X-CSRF-TOKEN` de login e execute o login. O navegador recebe o cookie HttpOnly automaticamente. Execute novamente `GET auth/csrf` após autenticar e use o novo request token nas escritas. Não copie o JWT: o frontend usa somente cookie. A compatibilidade nativa Bearer é preservada no servidor para clientes existentes, sem devolver JWT no JSON e sem dispensar CSRF nas escritas.

## Convenções

- Identificadores de negócio: GUID. Usuários Identity: string.
- Enums em JSON: nomes em inglês, por exemplo `Available` e `Corrective`.
- Páginas: `{ items, total, pageNumber, pageSize }`. `page` começa em 1, `pageSize` padrão 12 e máximo 100. Ordenação determinística.
- Query string de ativos: `search`, `categoryId`, `departmentId`, `employeeId`, `status`, `page`, `pageSize`.
- Diretórios: `search`, `isActive`, paginação. Colaboradores aceitam também `departmentId`.
- Histórico: `search` e paginação. Manutenções aceitam `assetId` e `openOnly`.
- `version` é a versão retornada pela última leitura. É obrigatória nas alterações, entregas, devoluções, transferências e conclusão de manutenção. Nunca invente uma versão.
- `CancellationToken` acompanha requisições e consultas. Chamadas de UserManager usam a abstração do Identity, cujos métodos públicos não expõem esse token.

## Rotas e permissões

| Método / rota | Perfil | Resultado |
|---|---|---|
| GET auth/csrf | Público | `{ requestToken }` e cookie antiforgery |
| POST auth/login | Público, limitado, exige CSRF | Cookie HttpOnly e JSON `{ expiresAt, user }` |
| GET auth/me | Autenticado | `{ expiresAt, user }`; mesma expiração original, sem renovação |
| POST auth/logout | Autenticado | 204 e revogação de todas as sessões |
| PUT auth/password | Autenticado | 204 e revogação de todas as sessões |
| GET assets / assets/{id} | Autenticado | Página / ficha; Colaborador limitado ao vínculo |
| POST assets | Administrador/Técnico | 201 + Location e DTO |
| PUT assets/{id} | Administrador/Técnico | 200 + DTO atualizado |
| GET assets/{id}/movements | Autenticado | Histórico autorizado; Colaborador vê seus eventos |
| POST assets/{id}/assignments | Administrador/Técnico | 204 |
| POST assets/{id}/returns | Administrador/Técnico | 204 |
| POST assets/{id}/transfers | Administrador/Técnico | 204 |
| POST assets/{id}/retire | Administrador/Técnico | 204, sem exclusão |
| GET / POST categories | Administrador/Técnico | Página / 201 |
| PUT categories/{id} | Administrador/Técnico | DTO atualizado |
| GET / POST departments | Administrador/Técnico | Página / 201 |
| PUT departments/{id} | Administrador/Técnico | DTO atualizado |
| GET departments/{id}/assets | Administrador/Técnico | Página de equipamentos |
| GET / POST employees | Administrador/Técnico | Página / 201 |
| PUT employees/{id} | Administrador/Técnico | DTO atualizado |
| GET maintenances | Administrador/Técnico | Página |
| POST maintenances | Administrador/Técnico | 201 com id |
| POST maintenances/{id}/complete ou /cancel | Administrador/Técnico | 204 |
| GET dashboard | Administrador/Técnico | Indicadores e distribuições reais |
| GET movements | Administrador/Técnico | Página de movimentações |
| GET users / POST users | Administrador | Página / 201 |
| PUT users/{id} | Administrador | DTO, sessões do usuário revogadas |
| GET audit-logs | Administrador | Página somente leitura |

Consultar equipamentos de um colaborador: `GET /api/assets?employeeId=<GUID>`. A limitação do colaborador autenticado é aplicada adicionalmente, nunca substituída por esse filtro. Um ativo fora do escopo retorna 404 para evitar revelar sua existência.

## Corpos de requisição

Contrato de criação de equipamento (IDs reais criados antes na API):

```json
{
  "name": "Notebook de desenvolvimento",
  "code": "PAT-0001",
  "serialNumber": null,
  "categoryId": "<id da categoria>",
  "departmentId": "<id do departamento>",
  "manufacturer": "Dell",
  "model": "Latitude",
  "acquiredOn": "2026-12-01",
  "acquisitionCost": 4500.00,
  "description": "Estação de trabalho"
}
```

Edição usa o mesmo contrato com `version`. DepartmentId permanece igual; a mudança ocorre via transferência. O status é definido pelos casos de uso, não por esse corpo.

Entrega:

```json
{"version":"<versão da ficha>","employeeId":"<id do colaborador>","notes":"Entrega com carregador"}
```

Devolução e baixa usam `version` e `notes`; transferência inclui `departmentId`. Abrir manutenção usa `assetId`, `version`, `problem`, `type` (`Corrective` ou `Preventive`) e `technician`. Concluir/cancelar usa `version` do **ativo**, `cost`, `finishedAt` ISO 8601 com offset e `notes`.

Categoria/departamento: `name`, `description`, `isActive`, `version` na edição. Colaborador acrescenta `email`, `registration`, `jobTitle` e `departmentId`. Usuário novo: `name`, `email`, `password`, `role` e `employeeId` opcional (obrigatório para Employee). Atualização de usuário permite apenas `name`, `role`, `isActive`, `employeeId` e `version` do UserDto; não recebe hash, stamp de segurança ou campos internos.

## Falhas

| Status | Condição |
|---|---|
| 400 | Entrada inválida ou regra de negócio rejeitada |
| 401 | Login inválido, token ausente, expirado ou revogado |
| 403 | Perfil sem permissão |
| 404 | Registro ausente ou fora do escopo individual |
| 409 | Unicidade, registro alterado, associação concorrente, integridade ou deadlock |
| 429 | Limite de login excedido |
| 500 | Falha inesperada, sem detalhes internos no corpo |

Erros de validação usam `ValidationProblemDetails`. O handler global retorna `ProblemDetails` com `status`, `title`, `instance` e `traceId`; stack traces não são enviados. O tratamento padrão de status do ASP.NET cobre desafios 401/403. Não dependa do texto exato das mensagens para lógica de negócio.

## Exemplo operacional: sessão PowerShell

Execute somente contra sua instância local autorizada, depois de configurar o banco e provisionar a conta conforme [LOCAL-DEVELOPMENT.md](LOCAL-DEVELOPMENT.md). Use HTTPS com certificado confiável. Este exemplo não lê nem grava o JWT diretamente: a sessão HTTP mantém os cookies e cada escrita envia o request token antiforgery.

Não execute o exemplo em um terminal com transcrição compartilhada de dados de autenticação. Não imprima cookies, cabeçalhos de sessão, senhas ou o corpo de login.

```powershell
$credential = Get-Credential -Message 'Conta do AssetControl'
$browserSession = $null
$body = $null
$headers = $null
$csrf = $null

try {
    $body = @{
        email = $credential.UserName
        password = $credential.GetNetworkCredential().Password
    } | ConvertTo-Json

    $csrf = Invoke-RestMethod https://localhost:7178/api/auth/csrf -SessionVariable browserSession
    $headers = @{ 'X-CSRF-TOKEN' = $csrf.requestToken }
    $null = Invoke-RestMethod https://localhost:7178/api/auth/login -WebSession $browserSession -Method Post -ContentType application/json -Body $body -Headers $headers

    Invoke-RestMethod https://localhost:7178/api/auth/me -WebSession $browserSession
    Invoke-RestMethod https://localhost:7178/api/assets -WebSession $browserSession

    $csrf = Invoke-RestMethod https://localhost:7178/api/auth/csrf -WebSession $browserSession
    $headers = @{ 'X-CSRF-TOKEN' = $csrf.requestToken }
    $null = Invoke-RestMethod https://localhost:7178/api/auth/logout -WebSession $browserSession -Method Post -Headers $headers
} finally {
    $body = $null
    $credential = $null
    $browserSession = $null
    $headers = $null
    $csrf = $null
}
```

O request token é obtido novamente após o login porque a identidade mudou. Limpar referências ao terminar reduz sua retenção no script, mas não garante apagar imediatamente todos os dados da memória do processo. Não exporte a sessão nem seus cookies para arquivos.
