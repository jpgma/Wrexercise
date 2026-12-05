# 0095 — FADIGA: o dia com FADIGA não rende Energia

**Status:** DECIDIDA. Muda o efeito por dia da `0059-fadiga.md` (metade da base) e o item "FADIGA também nos bônus: descartada" da `0089-fadiga-visivel-e-recusa-com-peso.md`. Cargas, acúmulo, redenção, bloqueio de Provocações e Revanche não mudam.

## Contexto

Com a regra da 0059, um dia com FADIGA rendia 5 EN em vez de 10, e os bônus do treino (ao vivo, antes das 6, tipo novo, Parceria…, até 10 EN) continuavam inteiros. Um treino cansado podia render até 15 EN, quase o mesmo que um treino normal, e a FADIGA pesava pouco. O mantenedor pediu que quem está com FADIGA ganhe 0 EN.

## Alternativas consideradas

- **Só a base em 0:** a mudança mais simples (o desconto passa de 5 para 10). Mas os bônus continuariam pagando até 10 EN, então o treino não ficaria em 0 EN, e a interface teria de dizer "sem a base". Descartada.
- **Nenhuma Energia enquanto houver cargas:** zera também a meta semanal, as sequências, os desafios, as cartas cumpridas e as Convocações. Pesa demais e tira a recompensa de cumprir uma carta, que é o jeito de sair da FADIGA. Descartada.
- **Menos cargas (2 / 1 / teto 4), para compensar:** o mantenedor preferiu manter 3 / 2 / 5 e mudar só o efeito.
- **Escolhida:** o dia com FADIGA não rende nada do treino, nem a base nem os bônus; o resto continua.

## Decisão

- Um dia com FADIGA (o mesmo par grupo e dia da 0059) não rende a base de 10 EN nem os bônus das atividades desse dia nesse grupo.
- As atividades do dia continuam ocupando a posição delas nos bônus (primeira da semana, dia novo, tipo novo, cedo, fim de semana): uma atividade em outro grupo ou dia não toma o bônus. Assim, nenhuma Energia já paga muda de lugar.
- Continuam rendendo: meta semanal, sequências, desafios concluídos, recompensas de Jogada (inclusive a carta cumprida que tira a carga), Rival, Despertador, devoluções e Convocações. O treino conta normalmente no desafio e na classificação.
- **Cálculo:** `Fadiga.Calcular` devolve também os dias que gastaram uma carga (`ResultadoFadiga.Dias`). `CalculoEnergia` calcula o bônus de cada atividade e, para cada dia com FADIGA, desconta a base e os bônus das atividades desse dia no grupo. `detalhamento.bonus` continua bruto, e `detalhamento.fadiga` mostra tudo o que a FADIGA deixou de render.
- **Transição:** um dia verificado antes de `Fadiga.InicioRegras3` (05/12/2026, -03) segue a regra antiga, com desconto de 5 EN (`Fadiga.DescontoAntigo`). Implantando antes dessa data, nenhum dia já pago perde Energia.
- **Interface:** "treinos com −50% EN" vira "treinos sem EN" no botão de recusar, nos avisos, no selo e no Perfil. A explicação da FADIGA diz que a meta, as cartas cumpridas e as Convocações continuam rendendo.

## Casos de borda aceitos

- **A Energia já ganha não diminui**, com as mesmas exceções da 0059. Um bônus só é pago quando a atividade é verificada, e o dia só tem FADIGA se a primeira verificação dele veio depois do gatilho. Então nenhuma leitura anterior pagou o bônus de um dia com FADIGA.
- **Implantação depois de 05/12/2026:** um dia com FADIGA verificado entre essa data e a implantação já rendeu 5 EN e os bônus, e passa a render 0. Nesse caso, ajuste `InicioRegras3` para o dia da implantação.
- **Dois grupos no mesmo dia:** se a primeira atividade do dia fica no grupo com FADIGA, o bônus "dia novo" dela se perde e não passa para a atividade do outro grupo.

## Impacto

- Sem migração. `ResultadoFadiga.Dias`, `Fadiga.InicioRegras3`, `Fadiga.DescontoAntigo` (antes `Desconto`) e `CalculoEnergia.GetDescontoFadiga`.
- Interface: `SaldoEnergia` (`FadigaExplicada`, `SeloFadiga`, Perfil), `RespostaCarta`, `useEnergia`, versão 1.13.0.
- Testes: `FadigaTests` (dias com FADIGA, regra antiga, base e bônus zerados, cartas ainda rendem) e `FadigaRoutesTests` (treino com FADIGA rende 0, dia anulado).
