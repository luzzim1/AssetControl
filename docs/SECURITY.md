# Segurança

## Auditoria de 14/12/2026

O [relatório atual](SECURITY-AUDIT.md), a [matriz de verificações](SECURITY-CHECKLIST.md) e o [modelo STRIDE](THREAT-MODEL.md) distinguem resultados reais de controles apenas presentes no código. O escopo final é a publicação de fontes de portfólio, sem implantação. Os registros de entrega mais antigos abaixo permanecem históricos.

Na auditoria anterior, restore/build Release e os testes passaram: 32 unitários, 22 integrações com SQL real e sete grupos no Chrome. Seis achados foram corrigidos e retestados. A última revisão repetiu os controles de publicação e o NuGet Audit, sem repetir testes funcionais ou atualizar o runtime local. Nenhum runtime/binário acompanha as fontes; use versões suportadas e corrigidas de .NET e ASP.NET Core para executar o projeto.

Foram corrigidos pacotes afetados, tratamento de deadlocks encapsulados, correlação da busca de auditoria, data de aquisição ausente, headers em respostas de erro e metadados privados na documentação. Foram adicionados regressões e guard de publicação. A aparência do frontend, Identity/JWT, roles, histórico e migrations foram preservados.

## Publicação do código-fonte

- Código-fonte: **apto com ressalvas**, no conjunto revisado e incorporado aos commits de entrega autorizados. A autoria existente foi verificada, origin aponta para luzzim1/AssetControl e main preserva o histórico. O push envia somente essa branch, após o guard final, sem force ou referências locais de ferramentas.
- Não há implantação prevista nem homologação de produção. A versão do runtime da máquina não é distribuída pelo Git e não bloqueia a publicação das fontes; continua sendo responsabilidade de cada pessoa manter seu ambiente corrigido.
- Para execução local, use .NET e ASP.NET Core **10.0.16 ou patch posterior suportado**, conforme os [downloads oficiais Microsoft](https://dotnet.microsoft.com/en-us/download/dotnet/10.0). Não há instaladores, runtimes, pacotes NuGet binários ou saídas de build no conteúdo público revisado.
- As recomendações históricas de SQL/TLS, permissões, logs e proxies são contexto para eventual execução, sem configurar serviços ou assumir implantação nesta etapa.
- A senha inicial eventualmente retida no User Secrets deve ser removida após a troca. A auditoria não alterou contas reais nem testou essa senha contra usuários reais.
- O rate limit é por IP/processo; múltiplas instâncias e proxy exigem revisão. Não há monitoramento centralizado ou política operacional de alertas fornecidos por este projeto; avalie autenticações malsucedidas/lockouts sem registrar credenciais ou dados pessoais desnecessários.
- O workflow e Dependabot estão preparados; a existência dos arquivos não comprova execução remota ou habilitação de serviços. Após o push autorizado, verifique Actions, alerts, Secret Scanning, Push Protection e comunicação privada de vulnerabilidades. CodeQL remoto não foi executado nesta auditoria. Por decisão do proprietário, não foi adicionada licença.
- O inventário de descontinuação marcou xUnit v2 como Legacy. Planeje uma migração revisada para v3; não é uma vulnerabilidade reportada no runtime da aplicação nem motivo para alterar assertions.

## Verificar localmente

```powershell
dotnet restore
dotnet build -c Release
$env:ASSETCONTROL_TEST_SQL = 'Server=localhost;Database=master;Integrated Security=True;Encrypt=True;TrustServerCertificate=True'
dotnet test -c Release
Remove-Item Env:ASSETCONTROL_TEST_SQL
dotnet package list --project AssetControl.sln --vulnerable --include-transitive
node scripts/check-publication.cjs --self-test
node scripts/check-publication.cjs --history
```

O fixture usa sempre um catálogo novo exclusivo, não o banco da aplicação. Evidências sensíveis e scripts específicos da máquina ficam somente em `.local/`. Gitleaks/ZAP não estavam disponíveis; a alternativa e suas limitações estão descritas no relatório. Nenhuma certificação OWASP/ASVS ou ausência absoluta de vulnerabilidades é declarada.

## Decisões implementadas

- Identity cuida dos hashes e da verificação de senha. Não há senha em entidade de domínio ou payload de auditoria.
- JWT exige algoritmo HS256, assinatura, emissor, audiência e validade. Security stamp é consultado no servidor e contas desativadas perdem acesso.
- Autorização por role e escopo individual no SQL protege a consulta dos equipamentos do colaborador.
- DTOs explícitos limitam campos alteráveis. Status, associações, hashes e campos de Identity não são recebidos livremente como entidades.
- EF usa parâmetros em LINQ; não há SQL concatenado a partir de entradas HTTP.
- Dados de usuários chegam ao DOM como nós de texto pelo helper `h`. O único innerHTML fica no helper de ícones com SVGs constantes, sem entrada do usuário.
- O JWT fica em cookie HttpOnly/Secure/SameSite=Strict com prefixo `__Host-`, sem Domain e com Path=/. Não é retornado em JSON nem armazenado por JavaScript. Não foi adicionado CORS.
- CSRF nativo do ASP.NET Core protege todas as escritas, inclusive login e logout. O request token obtido em `/api/auth/csrf` vai no cabeçalho `X-CSRF-TOKEN`; o cookie antiforgery também é HttpOnly/Secure/Strict. SameSite complementa a validação CSRF, sem substituí-la.
- HTTPS é o caminho de execução, com redirecionamento e HSTS em produção. Cabeçalhos nosniff, frame denial, Referrer-Policy e CSP são configurados no pipeline.
- CSP admite estilos inline para os gráficos; scripts são exclusivamente locais. Os gráficos usam valores numéricos provenientes dos DTOs e cores constantes.
- API responde Cache-Control: no-store. Senhas e tokens não são incluídos em auditoria. SensitiveDataLogging do EF não é habilitado.
- Falhas de entrada e negócio têm Problem Details. Erros inesperados são registrados com traceId e retornam mensagem genérica.
- Lockout do Identity e rate limiting reduzem tentativas de senha. Não há registro público.

## SQL e secrets

Use contas diferentes para migrations e aplicação. A primeira pode ter DDL apenas no contexto da operação. A segunda não deve ser sysadmin, db_owner ou sa. `runtime-permissions.sql` oferece uma role restrita ao banco: leitura/escrita de cadastros, somente inserção/leitura de auditoria e movimentações, DELETE apenas de associação de roles Identity para mudanças de perfil. Revise o script no banco novo e vincule um usuário dedicado. Não o execute automaticamente contra bases existentes.

Para SQL local, Encrypt=True com TrustServerCertificate=True permite o certificado local. Em outro ambiente exija um certificado válido e use TrustServerCertificate=False. Evite credenciais na linha de comando e em arquivos versionados. User Secrets é configuração local fora do Git, e não um cofre criptografado.

O primeiro administrador é provisionado por comando local com segredo fornecido no momento. O processo não instala componentes, não cria logins de servidor SQL e não altera políticas de segurança do Windows.

## Proteção da integridade

Rowversion, versões nos DTOs, índices únicos filtrados e transações impedem a maioria das corridas sobre um ativo. O filtro serializável protege entidades relacionadas durante validação/escrita. Deadlocks e conflitos retornam 409. O frontend não faz retry automático de POST/PUT. O histórico não tem endpoints de edição/exclusão; DbContext também recusa alterações de AuditLog e Movement rastreados. Permissões SQL podem fortalecer essa regra contra erros de aplicação.

## Verificações realizadas e pendentes

`dotnet list AssetControl.sln package --vulnerable --include-transitive` não apontou pacotes vulneráveis na execução desta entrega. A dependência transitiva System.Security.Cryptography.Pkcs foi fixada em 10.0.13 para corrigir os alertas observados ([advisory de alta gravidade](https://github.com/advisories/GHSA-846f-f764-76mx), [advisory de gravidade moderada](https://github.com/advisories/GHSA-2fmv-rv2c-59x7)). Isso não substitui auditorias futuras.

Checks SQL e testes de domínio foram executados. Testes HTTP, expiração real, lockout, revogação, isolamento entre perfis e snapshot/migrations permanecem pendentes por bloqueio de carregamento do Windows. Não foi feito pentest ou certificação de segurança. Resultados completos estão em VALIDATION.md.

Referências de implementação: [JWT Bearer no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/configure-jwt-bearer-authentication?view=aspnetcore-10.0), [índices no EF](https://learn.microsoft.com/en-us/ef/core/modeling/indexes), [rowversion no SQL Server](https://learn.microsoft.com/en-us/sql/t-sql/data-types/rowversion-transact-sql).
