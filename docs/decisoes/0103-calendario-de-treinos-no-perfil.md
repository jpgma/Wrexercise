# 0103 — Calendário de treinos no Perfil

**Status:** DECIDIDA. Substitui, na `0018-perfil-e-pagina-do-membro.md`, o gráfico das últimas 8 semanas do Perfil e o gráfico das semanas do desafio na página do membro. A página do desafio continua com o gráfico. A `0104-incentivos-dos-dias-seguidos.md` acrescenta o Descanso, que liga os dias seguidos no calendário do Perfil e da página do membro, e as recompensas dos dias seguidos; a regra `SequenciaDias` passa para `Usuarios/Contracts`.

## Contexto

O Perfil mostrava o gráfico de barras "Consistência semanal": quantos dias a pessoa treinou em cada uma das últimas 8 semanas. Ele não dizia *quais* dias, nem dava a sensação de sequência que faz voltar no dia seguinte. O mantenedor pediu um calendário estilizado que destaque os dias com treino e mostre os dias seguidos como uma sequência, com fogo no último dia.

## Alternativas consideradas

- **Formato.**
  - *Grade fixa das últimas 5 semanas (escolhida):* cabe no cartão do gráfico, sempre mostra a sequência recente inteira e repete o visual da faixa da semana da tela inicial. Sem navegação.
  - *Mês atual com setas:* mais familiar, mas no dia 1º fica quase vazio e corta a sequência na virada do mês. Descartada.
  - *Últimas 8 semanas:* o alcance do gráfico antigo, mas alto demais no celular. Descartada.
- **Que dias contam.**
  - *Verificado cheio, pendente mais claro, e os dois contam (escolhida):* o treino de hoje acende o fogo na hora, e a cor diz o que já foi confirmado.
  - *Só verificados:* o fogo só acenderia depois da avaliação do grupo. Descartada.
  - *Qualquer treino, sem distinção:* esconde o que ainda pode ser rejeitado. Descartada.
- **Sequência.**
  - *Faixa ligando os dias, fogo no último e o número no cabeçalho (escolhida).*
  - *Faixa também nas sequências antigas:* mais ruído. Descartada.
- **Escopo.**
  - *Perfil e página do membro (escolhida):* o mantenedor começou só pelo Perfil e, antes de publicar, pediu o mesmo calendário na página do membro. Os cartões "semanas seguidas" e "metas batidas" continuam lá, com a meta semanal do desafio.
  - *Também a página do desafio:* ela compara a meta de cada semana do desafio inteiro, o que o calendário não mostra. Descartada.
- **Treinos na página do membro.**
  - *Só os do grupo, no fuso dele (escolhida):* a página só mostra dados do grupo (`0018`), e quem vê pode não estar nos outros grupos da pessoa.
  - *Todos os grupos, como no Perfil:* revelaria treinos de grupos de que quem vê não faz parte. Descartada.

## Decisão

- `GET /api/usuarios/eu/perfil` troca `semanas` por `calendario`: `hoje`, `inicio` (a segunda-feira da primeira das 5 semanas), `diasSeguidos` e `dias` (só os dias com treino na grade, cada um com `data` e `verificado`).
- Hoje vem do fuso dos grupos da pessoa, como antes: com fusos diferentes, vale o primeiro a virar o dia; sem grupo, o UTC. O dia de cada atividade é o do fuso do grupo dela.
- Contam as atividades em qualquer situação menos `Rejeitada`, `Anulada` e `EmAndamento`. O dia é `verificado` quando tem pelo menos uma atividade `Verificada`.
- `diasSeguidos` (`SequenciaDias`, regra pura): os dias seguidos com treino, para trás a partir de hoje; se hoje ainda não teve treino, a partir de ontem. Pode começar antes da grade.
- Na interface: "Calendário de treinos", "N dias seguidos", "Sem sequência agora" e a legenda "Verificado", "Aguardando avaliação", "Dias seguidos". A faixa aparece a partir de 2 dias e fecha no fim de cada linha da semana; o fogo fica no último dia da sequência, mesmo com 1 dia. O pendente também tem a borda tracejada, para não depender só da cor, e um fundo opaco, para não sumir sobre a faixa. A faixa usa o token `streak`: o `warning-soft` no tema claro e um âmbar mais quente no escuro, onde o `warning-soft` ficava marrom-oliva.
- O cartão "melhor sequência de semanas" continua: é outra medida (semanas com a meta cumprida num desafio).
- `GET /api/grupos/{id}/membros/{usuarioId}/perfil` também devolve `calendario`, com as mesmas regras, mas só com as atividades do grupo e o hoje no fuso dele. O desafio do membro deixa de devolver `semanas`.

## Impacto

- Backend: `CalendarioTreinos` (a consulta, usada pelas duas rotas), `ObterMeuPerfil`, `ObterPerfilMembro`, `Respostas` (`CalendarioResponse`, `DiaCalendarioResponse`; saem `SemanaConsistenciaResponse` e `SemanaMembroResponse`) e `SequenciaDias`. Sem migração.
- Frontend: `CalendarioTreinos` na feature `usuarios`, no Perfil e na página do membro; o `HistoryChart` fica só na página do desafio.
- Documentação: `funcionalidades.md` §10.1 e §10.2, glossário (`Calendario`) e novidades (1.18.0).
