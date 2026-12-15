# Política de segurança

AssetControl será publicado como código-fonte de portfólio, sem implantação em produção. A auditoria local documenta um escopo e uma data; não é certificação de segurança nem autorização para disponibilizar uma instância na Internet.

## Comunicar uma vulnerabilidade

Quando disponível no repositório GitHub, use **Security → Report a vulnerability**, sem abrir uma issue pública com detalhes de exploração. Se o canal privado não estiver habilitado, solicite ao mantenedor um meio privado de comunicação sem publicar a vulnerabilidade.

Inclua componente/versão afetados, impacto, pré-condições e passos mínimos usando dados fictícios. Não envie senhas, tokens, chaves, dados pessoais, dumps ou arquivos de configuração reais. Combine com o mantenedor a divulgação após a análise e a correção. Não foi criado um endereço de contato fictício nem há promessa de prazo de resposta.

## Escopo e execução segura

- Teste apenas ambientes locais ou instâncias explicitamente autorizadas.
- Use banco exclusivo e contas fictícias. Não faça força bruta em escala, stress agressivo ou testes em produção sem autorização específica.
- Preserve histórico, auditoria e dados existentes. Mudanças globais de infraestrutura ou reescrita Git exigem autorização.
- Segredos pertencem a User Secrets no desenvolvimento e a um mecanismo protegido de configuração na implantação. Nunca ao Git ou ao JavaScript.

## Verificar antes de publicar o código-fonte

Execute restore/build/testes, NuGet Audit e `node scripts/check-publication.cjs --history`. O scanner é complementar e não detecta todo segredo possível. Revise também diff, arquivos ignorados, índice, referências e arquivos anteriormente removidos.

Para executar o projeto, use runtimes .NET e ASP.NET Core atualizados e suportados, obtidos das [fontes oficiais Microsoft](https://dotnet.microsoft.com/en-us/download/dotnet/10.0). Na revisão de 14/12/2026, o patch corrigido da linha 10 é 10.0.16; use patch posterior suportado quando disponível. Os pacotes corrigidos e o SDK selecionado por `global.json` não atualizam automaticamente o runtime instalado. O repositório distribui fontes, sem executáveis, assemblies compilados, instaladores ou runtimes.

Consulte [controles e configuração](docs/SECURITY.md), [modelo de ameaças](docs/THREAT-MODEL.md), [matriz de verificações](docs/SECURITY-CHECKLIST.md) e [relatório da auditoria](docs/SECURITY-AUDIT.md). O parecer atual se refere somente às fontes revisadas. Uma eventual hospedagem futura exigiria autorização e validação próprias.
