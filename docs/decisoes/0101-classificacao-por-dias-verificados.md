# 0101 — Classificação por dias verificados

**Status:** DECIDIDA. Troca os dois primeiros critérios da `0090-classificacao-clara-e-justa.md`. O resto da 0090 permanece: sequência, tempo, atividades, posição dividida, adesão tardia e a unidade "dia".

## Contexto

A classificação punha na frente quem cumpriu a meta em mais semanas. Quem treinava em mais dias, mas fechava menos semanas, ficava atrás. O mantenedor pediu para inverter esses dois critérios: o que ganha o desafio passa a ser o total de dias verificados.

A quantidade de atividades continua por último. Dividir um treino em dois inflaria esse número, e a 0090 já descartou subi-lo.

## Alternativas consideradas

- **Quantidade de atividades no lugar dos dias.** Descarta a 0090: um treino partido em dois passaria quem treinou em mais dias. Descartada.
- **Manter as semanas na frente e só mudar o texto.** Não era o pedido. Descartada.
- **Trocar também a disputa, para falar só de dias.** Quando os dias empatam, a semana ainda é o que separa as pessoas. A frase da linha diz isso. A disputa pede dias quando há diferença de dias, e a meta ou as semanas só no empate de dias.

## Decisão

Ordem da classificação:

1. Dias verificados no desafio (inclusive além da meta e em semanas não cumpridas). Dois treinos no mesmo dia contam um dia.
2. Semanas com a meta cumprida.
3. Sequência atual de semanas cumpridas.
4. Tempo verificado.
5. Atividades verificadas.

Quem empata nos 5 critérios divide a posição. O nome só ordena a lista dentro do empate.

**Linha.** O número grande é o de dias. A linha menor mostra as semanas ("X de Y semanas" para quem entrou no meio) e a sequência 🔥.

**Disputa.**

- `Lider`: a quantidade é a vantagem em dias sobre o segundo. Zero quando os dias empatam.
- `Treinos`: quem está acima tem mais dias, ou os dias empatam e outro critério decide. A quantidade é a diferença de dias mais 1 (no mínimo 1).
- `Meta` e `Semanas` deixam de existir. Com os dias empatados, um dia a mais já passa quem está acima, e a semana a mais dele não muda isso: "Feche a semana" e "N semanas a mais" davam uma dica pior que "falta 1 dia". O tipo `Treinos` cobre os dois casos.

## Impacto

- `ClassificacaoDesafio` muda a ordem e o `GetProximo`. Não há migração.
- Frontend: `vantagem.ts`, `ListaClassificacao.tsx`, `ComoFuncionaClassificacao.tsx`, `RegrasDesafio.tsx`.
- `funcionalidades.md` §3.3.2 e §9.3; `arquitetura.md` §8.5; versão 1.16.0.
