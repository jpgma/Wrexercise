# 0105 — Enfeites explicados e a Vitrine inteira de quem vê

**Status:** DECIDIDA. Muda, na `0050-enfeites-no-chao.md`, o orçamento de Enfeites pelo tamanho do grupo e o que acontece quando falta chão no cantinho do dono. O resto da 0050 continua valendo.

## Contexto

Duas queixas do mantenedor, num grupo de 4 pessoas:

- **A lista não explica.** Na Vitrine (no próprio Foco e em `/perfil/avatar`), o Enfeite liberado mostrava só o desenho e o nome. Só o bloqueado dizia o que faltava, e os níveis seguintes dos que evoluem (planta, kettlebell, fogueira) não apareciam em lugar nenhum.
- **Só um Enfeite na praça.** A regra dava 2 por pessoa com 4 ou 5 membros, mas quem vê ficava com 1. Uma simulação com Vitrines sorteadas mostrou a causa: desde que o Enfeite não pode ficar sobre o selo debaixo dos pés (medalha, dias seguidos, FADIGA, Rival), as vagas de quem está na frente quase nunca têm chão, e a conta só tentava um lado do dono. Com 4 pessoas, quem vê ficava com 1,1 Enfeite em média; com 10, com nenhum. O Enfeite sumia sem aviso.

## Alternativas consideradas

- **Lista.**
  - *Linhas, uma por Enfeite, com a explicação (escolhida):* o desenho, o nome, a conquista e como se ganha ("Corredor · 10 treinos verificados de corrida"). Tocar na linha abre os detalhes e os níveis; o botão da ponta põe e tira da Vitrine.
  - *Manter a grade e explicar só na janela:* a explicação ficaria escondida atrás de um toque, e o toque no Enfeite liberado já é o de pôr na Vitrine.
  - *Cada nível como um item:* 29 itens, e quem tem o kettlebell de bronze veria dois kettlebells bloqueados. Os níveis ficam na janela do Enfeite.
- **Praça.**
  - *3 por pessoa até 4 membros, e a Vitrine inteira de quem vê (escolhida).*
  - *Manter 2 e só consertar:* resolve o defeito, mas um grupo de 4 tem chão para os 3.
  - *Sempre 3 para todos:* num grupo de 8 a 10 não há chão, e muitos Enfeites sumiriam.

## Decisão

- **Lista:** toda linha diz como se ganha o Enfeite. O liberado mostra a conquista do nível que a pessoa tem e, se houver, o próximo nível com o progresso. O bloqueado mostra a conquista do primeiro nível, o que falta e o progresso. A janela do Enfeite ("Como você ganhou" ou "Como ganhar") lista os níveis. A janela da Vitrine no Foco (a própria e a de um colega) usa a mesma explicação em cada linha; a conquista e a descrição são iguais para todos, então vêm dos `niveis` de quem vê, sem expor o progresso do colega.
- **API:** `GET /api/jogo/avatar` devolve `niveis` em cada item de `liberados` e de `bloqueados`: `conquista`, `nome`, `tituloConquista`, `descricao`, `atual`, `alvo`, `liberada` e `falta`. A descrição é a mesma do Perfil.
- **Orçamento:** até 4 membros, 3 Enfeites por pessoa; 5 ou 6, 2; 7 ou mais, 1. Quem vê tem sempre a própria Vitrine inteira no chão, em qualquer tamanho de grupo; os colegas veem dele o que o orçamento dá.
- **Chão:** sem chão livre no cantinho, o Enfeite procura em volta do dono, da direção do cantinho até o lado oposto, cada vez mais longe (até 44 px além do afastamento). Só some quando não há mesmo chão por perto. As regras da 0050 (miolo, selo, corpos, objetos, porta) não mudam, e entra mais uma, vista na conferência ao vivo: um Enfeite nunca esconde mais da metade de outro (o troféu ficava quase todo atrás da árvore).

## Impacto

- A data em que a pessoa ganhou o Enfeite não aparece: as conquistas são calculadas na leitura e não guardam data.
- No treino ao vivo, o Enfeite do tipo conta quando está no chão para quem vê; com a Vitrine inteira, quem vê pode ver o próprio Avatar treinar num Enfeite que os colegas não veem.
- Na simulação (3.000 praças por tamanho, Vitrines sorteadas), as vagas dos colegas acham chão em todos os casos até 5 membros; com 10, em 82% das primeiras vagas (antes, 42%). Quem vê fica, em média, com 2,9 dos seus 3 Enfeites num grupo de 4, 2,6 num de 5 e 1,4 num de 8.
