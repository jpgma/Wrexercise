# 0092 — Feature flags para funcionalidades ainda não liberadas

**Status:** DECIDIDA. Primeira flag: `TodoMundo`, que esconde a carta Global e a Convocação (`0091-cartas-globais-todo-mundo.md`).

## Contexto

O trabalho vai direto para `main`, e cada implantação leva o que está lá. O TODO MUNDO ficou pronto no código antes de o mantenedor fechar as regras: ele ainda quer pensar mais antes de liberar a carta. Sem um jeito de desligar, a próxima implantação de qualquer outra coisa levaria o TODO MUNDO junto.

Até aqui, o único interruptor por ambiente era `IsDevelopment()` no cookie da sessão.

## Alternativas consideradas

- **Branch separada até liberar:** contraria a regra de trabalhar direto em `main` e acumula conflitos com as outras mudanças do Jogo. Descartada.
- **Flag guardada no banco, com tela para ligar:** exige migração, endpoint e tela para um caso que hoje só o mantenedor usa. Descartada por ora.
- **Flag por grupo (`FeatureFlags__TodoMundoGrupos=<ids>`):** deixaria testar a carta em produção só no grupo do mantenedor. Fica para quando houver essa necessidade; o desenho abaixo comporta a mudança.
- **Só esconder na interface:** quem chama a API direto, ou um aplicativo com a versão antiga em cache, ainda compraria a carta. Descartada: o servidor também bloqueia.

## Decisão

- **Configuração, não banco.** Cada flag é um `bool` em `FeatureFlagsOptions` (`Infrastructure/FeatureFlags/`), seção `FeatureFlags`. Em produção, liga com a variável de ambiente `FeatureFlags__<Nome>=true`.
- **Toda flag começa desligada.** O padrão no código é `false`. O `appsettings.Development.json` e os testes (`UseTestDefaults`) ligam. Esquecer de configurar produção nunca libera nada.
- **O servidor bloqueia.** Com a flag desligada, a funcionalidade some da API: rotas não são mapeadas (404), catálogos não listam e compras são recusadas.
- **A sessão conta para o frontend.** `SessaoResponse` traz `featureFlags`, a lista das flags ligadas. O hook `useFeatureFlag` esconde a interface. Nada de requisição extra.
- **Novidades só quando liga.** Os tópicos de uma funcionalidade atrás de flag não entram no `versoes.json` enquanto ela estiver desligada em produção. Voltam na versão que a liga.
- **Flag tem prazo.** Ao liberar de vez, apague a flag, os `if` e os testes da flag desligada. Flag morta ligada para sempre vira código morto.

### `TodoMundo`

- `CatalogoCartas.IsLiberada`: a Loja não lista o TODO MUNDO e `POST /api/jogo/cartas` responde 400 `CARTA_INVALIDA`. `Convocar` também recusa um TODO MUNDO já comprado (`CARTA_INVALIDA`).
- Desde o IMITA EU! (`0094-imita-eu.md`), a flag esconde só a carta: as rotas de `/convocacoes`, o painel da praça e a página da Convocação valem para as duas cartas Globais e ficam sempre ligados. Antes, as rotas não eram mapeadas (404) e o frontend escondia o painel e a página.
- A migração `047-create-convocacoes.sql` roda mesmo assim.

Tópicos guardados para a versão que ligar o TODO MUNDO (eram a entrada `1.11.0`):

- Nova carta TODO MUNDO: convoque a galera pra uma semana do mesmo treino 📣
- Cumpriu o TODO MUNDO? +30 EN, até pra quem convocou
- Convite do TODO MUNDO aparece na praça: "Tô dentro!" ou "Dessa vez não"
- Recusar ou não cumprir o TODO MUNDO dá FADIGA, como uma carta recebida
- Quem convoca recebe a carta de volta aos poucos; quem não cumpre devolve metade

## Impacto

- Novo `Infrastructure/FeatureFlags/FeatureFlagsOptions.cs`, registrado em `Program.cs`.
- `SessaoResponse` ganha `featureFlags` em todas as respostas que trazem a sessão.
- Testes: `TodoMundoFlagTests` cobre a flag desligada (a Loja sem o TODO MUNDO e a carta comprada recusada); os demais testes rodam com ela ligada.
- O `versoes.json` perde a entrada `1.11.0`; a versão volta a ser `1.10.0`.
- O número `1.11.0` não pode ser reaproveitado: os aparelhos que abriram a versão com o TODO MUNDO já guardaram `1.11.0` no cookie `wx_versao_vista` e não mostrariam as novidades de novo. A versão seguinte com novidades é a `1.12.0`. Ao retirar uma entrada já implantada, a próxima versão sempre pula o número dela.
- Para liberar o TODO MUNDO: apagar a flag (ou, para um teste em produção, exportar `FeatureFlags__TodoMundo=true` em `deploy/remote-termux.sh`) e devolver os tópicos acima ao `versoes.json`.
