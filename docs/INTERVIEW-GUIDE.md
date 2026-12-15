# Entrevista técnica: perguntas

Responda primeiro sem consultar o gabarito. Use o código como evidência e diferencie uma garantia implementada de uma verificação realmente executada.

## Conceitos e arquitetura

1. Quais dependências entre os quatro projetos são permitidas? Por que Application não referencia Entity Framework?
2. Qual é a diferença entre a regra implementada em Asset.Assign e a validação feita em AssetService.OperateAsync?
3. Por que Employee é diferente de ApplicationUser?
4. Por que não foi criado Generic Repository ou outro Unit of Work?
5. O que torna DbContext inadequado para singleton? Por que não executar consultas paralelas no mesmo contexto?
6. Em que situações usar AsNoTracking? Por que FindAsync e DetailAsync seguem estratégias diferentes?
7. Como a projeção do responsável evita consultas N+1?
8. Por que decimal, DateTimeOffset e DateOnly foram escolhidos?

## Persistência e concorrência

9. Duas requisições validam que não existe associação ativa. Qual mecanismo impede dois INSERTs válidos?
10. Por que verificar a versão em Application não substitui o rowversion no UPDATE do EF?
11. Qual é a diferença entre atomicidade de SaveChanges e a transação serializável do filtro MVC?
12. Como a manutenção restaura o status depois de uma devolução durante seu atendimento?
13. O que aconteceria se uma entidade relacionada fosse excluída em cascata?
14. Por que uma CHECK constraint precisa de `FinishedAt IS NOT NULL`, além de comparar datas?
15. Qual é o risco de um snapshot que constrói seu modelo a partir das entidades atuais de runtime?
16. Como confirmar que os testes de integração não atingem a base de desenvolvimento?

## Segurança e HTTP

17. JWT é criptografado? Quais informações não devem aparecer em claims?
18. Como o logout revoga um JWT antes da expiração nesta implementação? Qual é o custo dessa decisão?
19. Ocultar o menu de equipamentos para um colaborador seria uma autorização suficiente?
20. Quando retornar 400, 401, 403, 404 e 409 neste sistema?
21. Por que o token não é gravado em localStorage? Qual é a consequência de recarregar a página?
22. O que protege contra SQL Injection, XSS e mass assignment aqui?

## Troubleshooting

23. Build passou, mas a aplicação falhou com FileLoadException e 0x800711C7. Isso comprova falha de domínio? Como relatar?
24. O browser recebe 401 após um administrador mudar o perfil do usuário. Onde investigar?
25. Uma entrega concorrente retornou 409 e o frontend tentou de novo automaticamente. Por que esse retry é uma má ideia?
26. O SQL de criação falha ao criar índice filtrado em sqlcmd. Qual opção de sessão conferir?
27. O dashboard mostra contagem correta, mas uma página perde itens entre duas leituras. O que a paginação por offset garante e o que não garante?

## Exercícios de implementação

28. Acrescente um teste de aquisição futura, sem banco.
29. Desenhe a API de um filtro por fabricante sem alterar a entidade.
30. Planeje exportação CSV preservando o escopo do colaborador, sem implementá-la por completo.
31. Crie um teste SQL de versão antiga com dois DbContexts independentes e explique o resultado esperado.
32. Proponha a mudança para refresh tokens e liste os novos riscos e controles necessários.

---

# Gabarito comentado

1. Domain é independente; Application depende de Domain; Infrastructure implementa contratos e referencia ambas; API compõe Application/Infrastructure. O domínio do caso de uso não precisa dos detalhes de um ORM. Confira os csproj.
2. Assign protege disponibilidade e atividade da entidade recebida; o service consulta se o colaborador/departamento existe, valida o contexto/versão e persiste. A entidade não consulta SQL nem HttpContext.
3. Um colaborador pode existir sem conta. A identidade trata acesso e senha; o vínculo explícito atende ao escopo individual e possui índice único.
4. EF já possui tracking, SaveChanges e transações. Repositories específicos expressam as consultas úteis; abstrações genéricas extras apenas repetiriam esses mecanismos sem proteger melhor este domínio.
5. DbContext não é thread-safe e rastreia um conjunto de alterações. O escopo de requisição evita compartilhar estado entre usuários. Consultas paralelas precisam de contextos independentes ou ser sequenciais.
6. Leituras sem edição usam AsNoTracking e projeção para DTO. FindAsync carrega entidades rastreadas e relacionamentos ativos para aplicar comportamentos; DetailAsync entrega apenas dados da ficha.
7. O nome é parte do Select traduzido para SQL. Não há foreach disparando uma consulta por ativo. AsSplitQuery nas escritas é outra decisão: divide uma consulta de agregado com coleções para evitar expansão cartesiana.
8. Decimal representa dinheiro com escala definida; DateTimeOffset guarda um instante/offset e a estratégia é UTC; DateOnly representa aquisição sem inventar um horário. O browser formata eventos em America/Sao_Paulo.
9. O índice único filtrado por ReturnedAt IS NULL, junto com transação e controle de concorrência do ativo. A consulta prévia sozinha tem uma janela de corrida.
10. Outro escritor pode modificar o ativo depois da comparação na aplicação. O predicado SQL com a versão original detecta essa corrida e o EF lança DbUpdateConcurrencyException.
11. SaveChanges confirma/desfaz os comandos daquela gravação. O filtro também protege as leituras de validação relacionadas até o commit e evita uma desativação interveniente. Ele faz commit antes de escrever o resultado MVC.
12. Return encerra a associação e mantém InMaintenance. FinishMaintenance consulta se ainda há associação ativa; restaura Available quando não há, inclusive no cancelamento.
13. Histórico de patrimônio e relacionamentos poderia sumir. Restrict e desativação evitam perda acidental; não há endpoints de hard delete.
14. SQL CHECK aceita resultado desconhecido, causado por NULL em uma comparação. Exigir NOT NULL impede que uma manutenção encerrada sem data passe pela constraint.
15. Ao adicionar uma propriedade no runtime, o suposto snapshot antigo também a descobriria por convenção. Isso ocultaria uma mudança necessária. O modelo congelado usa metadados explícitos/shadow e deve ser comparado com o atual antes da aplicação.
16. O fixture gera InitialCatalog AssetControl_Tests_<GUID>, recusa reutilizar um catálogo conectável e só remove a base que criou. Não usa o catálogo fornecido na conexão como destino dos testes.
17. JWT assinado normalmente é legível, não criptografado. Não inclua senhas, hashes, chaves ou connection strings. As claims representam apenas identidade/perfil/vínculo e metadados de sessão.
18. Logout altera SecurityStamp e o JwtBearer consulta atividade/stamp a cada requisição. Há uma consulta ao SQL por chamada autenticada e a revogação encerra todas as sessões daquele usuário.
19. Não. O backend limita os endpoints por role e aplica o filtro individual no repository. Um ID fora do escopo retorna 404. O menu é apenas experiência de uso.
20. 400: entrada/regra inválida; 401: sessão ausente/inválida; 403: perfil insuficiente; 404: ausente/fora do escopo; 409: unicidade, versão, operação ativa concorrente ou integridade. Não transforme toda falha em 500.
21. localStorage/sessionStorage expõem a credencial ao JavaScript. O cookie HttpOnly/Secure/Strict permite manter a sessão no reload sem devolver o JWT ao código cliente; `/api/auth/me` restaura a conta. Cookies exigem CSRF nas escritas. HttpOnly limita a extração do token, mas não impede que um XSS faça requisições autenticadas: CSP e prevenção de XSS continuam necessárias.
22. LINQ parametrizado; h cria nós de texto; innerHTML só recebe ícones constantes; DTOs explícitos impedem alterar entidades/Identity livremente. HTTPS e autorização continuam necessários.
23. É um bloqueio ambiental do carregamento de binários pelo Windows; não demonstra sucesso nem falha das regras não executadas. Registre o comando, resultado de build e quais testes foram impedidos. Não altere a política sem autorização nem declare aprovação.
24. Verifique o stamp no token e a validação OnTokenValidated, atividade da conta e perfil atualizado. A revogação após UpdateAsync é comportamento esperado; o cliente deve abrir o login.
25. O estado pode ter mudado e a intenção original pode não ser mais válida. Releia a ficha, mostre a situação e obtenha uma decisão atual. Repetir POST cegamente pode duplicar uma ação em operações não idempotentes.
26. QUOTED_IDENTIFIER deve estar ON; o script usa sqlcmd -I. Confira também as demais opções exigidas por índices filtrados. Não remova o índice para ocultar o problema.
27. A ordenação por campo/Id resolve empates; não congela o conjunto entre requisições. Inserções/alterações podem deslocar offsets. Keyset pagination seria uma evolução quando esse comportamento/volume justificar.
28. Crie um Asset com DateOnly UTC de amanhã e confirme BusinessException; verifique que a validação é independente de HTTP.
29. Inclua fabricante em PageQuery com tamanho máximo, valide e aplique Where no IQueryable antes de Count/Skip/Take. Não acrescente uma coluna, pois Manufacturer já existe. Teste filtro, paginação e escopo.
30. Defina formato UTF-8, cabeçalho e escaping; preserve filtros e escopo; proteja contra fórmulas; planeje streaming e limites. Os critérios completos estão no STUDY-GUIDE, e o recurso permanece como desafio.
31. Leia o mesmo ativo nos dois contextos; altere/salve no primeiro; tente salvar o segundo com a versão antiga. Espere DbUpdateConcurrencyException e mantenha o resultado do primeiro. O cenário está em Unique_constraints_and_rowversion_are_enforced_by_sql_server.
32. Exigiria armazenamento seguro/hasheado de refresh tokens, rotação, revogação, detecção de reutilização, expiração, cookie HttpOnly/Secure/SameSite apropriado e proteção CSRF. Revise o modelo de múltiplas sessões e adicione testes de replay antes de usar.
