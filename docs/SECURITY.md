# Segurança

## Decisões implementadas

- Identity cuida dos hashes e da verificação de senha. Não há senha em entidade de domínio ou payload de auditoria.
- JWT exige algoritmo HS256, assinatura, emissor, audiência e validade. Security stamp é consultado no servidor e contas desativadas perdem acesso.
- Autorização por role e escopo individual no SQL protege a consulta dos equipamentos do colaborador.
- DTOs explícitos limitam campos alteráveis. Status, associações, hashes e campos de Identity não são recebidos livremente como entidades.
- EF usa parâmetros em LINQ; não há SQL concatenado a partir de entradas HTTP.
- Dados de usuários chegam ao DOM como nós de texto pelo helper `h`. O único innerHTML fica no helper de ícones com SVGs constantes, sem entrada do usuário.
- Não há token em armazenamento persistente do navegador. A aplicação não usa cookies de autenticação; o bearer precisa ser enviado explicitamente. Não foi adicionado CORS.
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
