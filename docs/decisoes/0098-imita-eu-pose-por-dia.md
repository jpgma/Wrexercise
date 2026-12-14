# 0098 — IMITA EU!: uma pose por dia de treino

**Status:** DECIDIDA. Troca, na `0094-imita-eu.md`, a regra "todo treino precisa da pose" por "todo dia de treino precisa da pose". O resto da 0094 (foto da câmera, prazos da foto, "A pose vale?", refazer, álbum e melhor pose) não muda.

## Contexto

Com o IMITA EU! em uso, o mantenedor achou uma foto por treino demais: quem treina duas vezes no dia tinha de fazer a pose duas vezes, e esquecer uma delas fazia falhar. Ele pediu uma foto por dia com treino. Pediu também que a foto de quem joga a carta valha como a pose dele naquele dia, se ele treinar.

Ele relatou ainda um defeito na "Hora da pose!": o diálogo não fechava ao enviar, e a nova tentativa respondia "Esta foto já está nesta atividade.". O envio são duas chamadas (anexar a evidência e marcá-la como a pose). Quando a segunda falhava, a nova tentativa anexava a mesma foto de novo, e o servidor a recusava. A segunda falhava sempre que o diálogo abria para um treino fora do IMITA EU!: o treino que começou antes da Convocação, registrado depois dela.

## Alternativas consideradas

- **A pose só no primeiro treino do dia:** simples de explicar, mas esquecer nele faria falhar mesmo com outro treino depois. Descartada.
- **A foto a qualquer hora de um dia com treino:** a mais fácil para quem joga, mas a foto deixaria de mostrar que foi tirada no treino. Descartada: o prazo continua de 30 minutos depois do fim ou do registro de um treino.
- **Pose recusada só com o refazer no mesmo treino:** descartada. A pose de outro treino do mesmo dia também salva o dia.
- **A referência do anfitrião votada pelo grupo, como uma imitação:** não faz sentido julgar se a original imita a original. Descartada: no dia da Convocação, o anfitrião não manda foto e ninguém vota.
- **A falha no instante em que um treino fica sem pose (como antes):** com a regra por dia, outro treino ainda pode trazer a pose. Descartada: o dia só falha quando acaba.

## Decisão

**O dia.** O dia de um treino é a data do início dele no fuso do grupo, como na meta diária. A pose de um treino vale para todos os treinos do mesmo dia.

**Cada treino** continua com a sua situação da pose (0094), e ganha uma: `DiaComPose`, o treino sem foto num dia que já tem a pose em avaliação, aprovada ou a referência do anfitrião. Em `PoseFaltou`, enquanto o dia está aberto, `prazoEm` é o fim do dia: outro treino ainda pode trazer a pose.

**O dia falha** quando acaba (ou no prazo da Convocação, se vier antes) e nenhum treino dele ainda pode dar a pose: todos estão em `PoseFaltou` ou `Recusada`. A falha acontece no fim do dia, ou no instante em que o último treino ficou sem chance, se vier depois (a refeita que não veio, a recusa). Um treino registrado depois da falha do dia não entra: ele não desfaz a falha.

**O dia cumpre** com a pose aprovada num treino verificado. Os outros treinos do dia não precisam estar verificados.

**O anfitrião, no dia em que convocou,** já tem a pose: a foto de referência. Se ele treina nesse dia depois de convocar, o dia cumpre com um treino verificado, sem foto nova e sem voto. A referência não entra no álbum como a foto dele: ela já abre o álbum como a original. Nos outros dias, ele refaz a pose como todo mundo. O treino que começou antes da Convocação continua fora do IMITA EU!.

**Objetivo:** falha no primeiro dia que falha, e também quem chega ao prazo sem nenhum treino. Cumpre, no prazo, quem tem pelo menos 1 dia de treino e todos cumpridos.

**Na interface:**

- Os textos passam de "todo treino" para "todo dia de treino".
- No registro, com a pose do dia já enviada, o quadro vira o aviso "IMITA EU! 📸 · esse dia já tem a sua pose ✅ Não precisa de outra.", e a "Hora da pose!" não abre.
- A "Hora da pose!" só abre para o treino que entra no IMITA EU! (começou no prazo da Convocação). Ao tentar de novo depois de um erro, ela reusa a foto que já subiu e só repete a marcação; `POSE_JA_ENVIADA` nessa repetição conta como enviada.
- Na atividade, o selo "O dia já tem pose" e os textos "Falta a pose do dia: dá pra tirar nesse treino até …" e "A pose desse treino não veio. Outro treino até … ainda salva o dia.".
- O aviso da segunda recusa passa a dizer "Sua pose foi recusada de novo: nesse treino não dá mais 😕".
- Em "Convocar a galera": "Hoje, essa foto já é a sua pose.".

## Impacto

- Sem migração: o dia vem do `started_at` no `fuso_horario` do grupo, lido em `Convocacoes.LoadAsync` com o fim do dia e o dia da criação da Convocação.
- `AvaliacaoPose.AvaliarTreinos` agrupa os treinos por dia e devolve os treinos e os dias (`DiaPose`); `SituacaoConvocacao` decide a participação pelos dias.
- A resposta da Convocação ganha `diasComPose`: os dias em que quem consulta já tem a pose. O navegador calcula o dia do treino no fuso do grupo.
- As Convocações em andamento passam a valer pela regra nova, na leitura: quem tinha falhado por um treino sem pose num dia com outra pose deixa de ter falhado.
- `deploy/metricas.sql` continua aproximado, treino a treino.

## Casos de borda aceitos

- Quem treina de manhã sem a pose tem até o fim do dia para treinar de novo com ela; não dá para mandar a pose sozinha, fora dos 30 minutos de um treino.
- Se o treino que carrega a pose aprovada é rejeitado ou anulado, ele sai do IMITA EU!, e os outros treinos do dia ficam sem pose.
- Um treino com início perto da meia-noite conta no dia em que começou.
- O anfitrião que manda uma foto no dia da Convocação tem a foto avaliada, mas a recusa não faz o dia falhar.
