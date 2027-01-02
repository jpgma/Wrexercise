# 0104 — Incentivos dos dias seguidos

**Status:** DECIDIDA. Complementa a `0103-calendario-de-treinos-no-perfil.md` (os dias seguidos ganham Descanso, Energia, conquistas, aviso e visibilidade) e acrescenta marcos à tabela de Energia da `0033-regras-de-energia-e-jogadas.md`.

## Contexto

Os dias seguidos (`SequenciaDias`) só apareciam no calendário do Perfil e da página do membro, sem recompensa nem aviso. O mantenedor quer incentivar a sequência diária. O risco é o contrário do objetivo do app: a rotina é medida por semana (3 ou 4 dias, em geral), e uma sequência diária rígida empurra a pessoa a treinar doente ou a registrar treinos mínimos só para não perder o número.

## Alternativas consideradas

- **Dias sem treino.**
  - *Descanso que se ganha ou se compra, no máximo 1 usado por semana (escolhida):* o dia de folga não apaga o esforço, mas precisa ser planejado, e a regra de 1 por semana impede que a sequência vire só Descansos.
  - *Sequência diária rígida:* simples, mas premia o excesso. Descartada.
  - *1 dia de folga automático por semana:* sem custo nem decisão, sem nada para o Jogo. Descartada.
- **Como se obtém o Descanso.**
  - *Na Loja, por 60 EN, e 1 grátis nos marcos de 7 e 30 dias (escolhida).* Guarda-se no máximo 1.
  - *Só grátis, toda semana:* sem gasto de Energia. Descartada.
  - *Mais barato (30 ou 40 EN), ou guardar 2:* o mantenedor preferiu o preço alto e só 1 guardado.
- **Quem tem o Descanso.**
  - *Só o modo Jogo (escolhida):* a Loja é do Jogo, e o Jogo é que dá ferramentas. No modo App, um dia sem treino sempre quebra a sequência.
  - *Todos, com a compra só no Jogo:* descartada pelo mantenedor.
- **Que dias rendem recompensa.**
  - *Só os verificados (escolhida):* como toda a Energia (`docs/gamificacao.md` §5.3), o crédito não depende de algo que ainda pode ser rejeitado. O calendário continua contando os pendentes.
  - *Verificados e com a duração mínima:* mais regra para explicar. Descartada.
  - *Os mesmos do calendário:* uma rejeição tiraria uma recompensa já mostrada. Descartada.
- **Escopo da sequência.**
  - *Global por pessoa (escolhida):* como a Energia e o Perfil; estar em dois grupos não paga os marcos duas vezes. Nas telas do grupo aparece só o número, sem datas nem treinos dos outros grupos.
  - *Por grupo:* o número do grupo, mas com marcos repetidos por grupo. Descartada.
- **Marcos.**
  - *7, 14 e 30 dias, com 15, 30 e 60 EN, uma vez por pessoa (escolhida):* no máximo 105 EN, menos que os marcos de semanas (175 EN).
  - *+10 EN a cada 7 dias, sempre:* uma renda fixa nova para balancear. Descartada.
  - *3, 7, 14, 30 e 60 dias:* marcos demais. Descartada.
- **Conquistas e Enfeites.** *7, 30 e 100 dias, numa família que evolui (escolhida):* a fogueirinha, a fogueira e o braseiro, como a planta e o kettlebell. Descartados: a tocha, a lanterna e o farol; os troféus de bronze, prata e ouro.
- **Aviso.** *Às 20:00 no fuso do grupo (escolhida).* Descartados: 18:00 e um horário escolhido nas Configurações.
- **Marco no feed.** *Um selo no treino que bate o marco (escolhido):* o "Dar moral" já funciona nele. Descartado: um item novo no feed, com reações próprias.

## Decisão

- **Regra (`SequenciaDias`, em `Usuarios/Contracts`):**
  - Um Descanso cobre o dia D sem treino quando:
    - a sequência até D-1 tem pelo menos 3 dias com treino;
    - a semana de D (segunda a domingo) ainda não usou um Descanso;
    - a pessoa já tinha o Descanso até o fim de D+1 (dá para comprar hoje e salvar ontem);
    - D+1 tem treino ou é hoje.
  - Dois dias seguidos sem treino quebram a sequência, e o Descanso de D volta.
  - O dia do Descanso liga a sequência, mas não soma.
  - Hoje sem treino continua sem quebrar.
- **Cálculo na leitura, como a FADIGA:**
  - A tabela `descansos` guarda só a obtenção: `origem` `Compra`, `Marco7` ou `Marco30`, `preco` e `created_at`. O uso é calculado na leitura, sobre os dias do calendário.
  - A sequência verificada usa os mesmos Descansos e só os dias com treino `Verificada`. Um dia só com treino pendente a quebra até ser verificado.
- **Energia:**
  - A melhor sequência verificada da história paga 15, 30 e 60 EN aos 7, 14 e 30 dias, uma vez por pessoa.
  - O saldo desconta o preço dos Descansos comprados.
  - Exceção à Energia que só cresce: se um treino pendente é rejeitado, o Descanso pode passar a cobrir outro dia, e uma sequência verificada antiga pode encolher. Uma rejeição chega em até 24 horas, e o Descanso só cobre um dia de cada vez, então o caso é raro. Ele fica como a correção da duração (`0068`).
- **Conquistas:**
  - `DiasSeguidos7`, `DiasSeguidos30` e `DiasSeguidos100`, pela melhor sequência verificada.
  - A família de Enfeites é `fogueira`: Fogueirinha, Fogueira e Braseiro, desenhados por código (`pixel-art/enfeites/desenhados.py`).
- **Descanso na Loja:**
  - Só no modo Jogo, por 60 EN, e só sem um Descanso guardado.
  - Os Descansos grátis dos marcos de 7 e 30 dias são gravados quando a pessoa abre o Jogo (a Loja ou a Energia). Isso só acontece no modo Jogo, uma vez por marco, e só sem um Descanso guardado: sem vaga, o marco espera, e o Descanso chega quando a vaga abrir.
  - `POST /api/jogo/descansos` compra (erros `MODO_JOGO_NECESSARIO`, `DESCANSO_JA_GUARDADO`, `SALDO_INSUFICIENTE`). `GET /api/jogo/loja` devolve `descanso`: `preco`, `guardados`, `maxGuardados`, `usadoEstaSemana` e `modoJogo`.
- **Visibilidade:**
  - o calendário do Perfil e o da página do membro mostram o dia do Descanso. Na página do membro, o uso é o calculado com todos os grupos, mas só aparece e liga a sequência o Descanso com treino do grupo na véspera e, no dia seguinte, treino do grupo ou hoje: assim, ele não revela treinos de outros grupos. (Revisto em 2027-01-01: antes, a página do membro não usava Descansos, e a sequência dela quebrava onde o resto do app a mantinha);
  - o Início mostra "🔥 N";
  - a praça mostra o fogo e o número ao lado do nome a partir de 3 dias (a bateria da FADIGA tem prioridade), e o Foco "N dias seguidos" a partir de 2;
  - a classificação mostra "N dias seguidos" embaixo do nome, em texto, sem mudar a ordem (o ícone do fogo, ali, já é das semanas seguidas);
  - depois de registrar ou terminar o treino, o fogo e "N dias seguidos!" na própria tela de conclusão (não um toast), relidos do resumo do grupo; nos marcos, o lembrete de que a Energia chega com a verificação;
  - o treino verificado que bate 7, 14 ou 30 dias pela primeira vez ganha o selo "🔥 N dias seguidos" no feed e na página dele: `marcoDiasSeguidos`, calculado na leitura, no primeiro treino verificado do dia do marco.
- **Aviso:**
  - Às 20:00 no fuso do grupo, uma vez por dia, para quem tem 3 ou mais dias seguidos e ainda não treinou hoje (pendente vale).
  - Notificação `SequenciaEmRisco`, com push: "Seus N dias seguidos acabam hoje 🔥", ou, com um Descanso guardado e a semana ainda sem Descanso, "Sem treino hoje, o seu Descanso segura os N dias 😴" (`situacao` `Descanso`, `total` N). Abre o registro de treino.
  - O "hoje" e as 20h são os do fuso dos dias seguidos (o primeiro grupo a virar o dia). Quem está num treino ao vivo não recebe. A tabela `avisos_sequencia (usuario_id, dia)` garante um aviso por dia; a varredura (`AvisoSequenciaBackgroundService`) roda a cada 5 minutos.
  - A notificação fala de todos os grupos e não aponta para nenhum item: a migração 054 libera, só para esse tipo, a regra de "exatamente uma referência". O grupo dela é o do treino mais recente.

## Impacto

- **Backend:**
  - `Usuarios/Contracts` (`SequenciaDias`, `DiasSeguidosDoUsuario`), `CalendarioTreinos`, `ConquistasUsuario` e `ConquistasDoUsuario`;
  - `Jogo` (`CalculoEnergia`, `EstadoJogo`, `Enfeites`, a compra e os Descansos grátis, a cena);
  - `Progresso` (classificação), `Atividades` (selo do marco) e `Notificacoes` (aviso das 20h);
  - migração `053-create-descansos.sql`.
- **Frontend:** calendário, Loja, Início, praça e Foco, classificação, feed, página do treino e mensagem depois do registro. Arte: 3 linhas novas no atlas dos Enfeites.
- **Documentação:**
  - `gamificacao.md` §5, §6.7 e §9;
  - `funcionalidades.md`;
  - `modelo-dados.md`;
  - glossário (`Descanso`, `Calendario`);
  - novidades (1.18.0).
