# 0097 — +10 MIN e +20 MIN seguem o mínimo por tipo

**Status:** DECIDIDA. Substitui o item 2 de `0035-cartas-e-jogadas.md` no que fala da duração-alvo, e a frase "as Jogadas +10 MIN e +20 MIN continuam sem metas por tipo" de `0043-metas-por-tipo.md` e `0045-metas-proporcionais.md`. A soma do dia (`0040`), a Fusão (`0070`), o próximo treino (`0075`) e a janela da carta (`0086`) não mudam.

## Contexto

A +10 MIN e a +20 MIN fixavam no envio um alvo só: a duração mínima do desafio mais os minutos da carta. Os mínimos por tipo (`0045`) ficavam de fora, de propósito: a carta era "um desafio extra de volume".

Na prática, a carta pedia mais do que o nome diz. Num desafio de 60 min com Yoga a 30 min, quem só faz Yoga cumpre a meta do dia com 30 min, mas a +20 MIN pedia 1h20: 50 minutos a mais, e não 20. Uma sessão de 50 min de Yoga não cumpria a carta.

## Alternativas consideradas

- **Dia misto:**
  - *Meta do dia + minutos extras de qualquer tipo:* mais permissiva (30 min de Yoga + 20 min de caminhada), mas é uma segunda regra para explicar e calcular.
  - *Só um tipo por vez:* simples, mas 25 min de Yoga + 40 min de musculação não cumpririam.
  - *Proporcional, como a meta diária:* a escolhida. É a regra que o grupo já conhece.
- **Tipo com mínimo maior que o do desafio:** valer o menor entre o alvo do tipo e o geral ("só facilita") deixaria o pedal cumprir a carta sem cumprir a meta do dia. Descartada: a carta é sempre "a sua meta e mais um pouco".
- **Como guardar os mínimos na Jogada:** uma cópia dos alvos em JSON ou numa tabela nova. Descartada: as metas por tipo não mudam depois de criadas, então basta guardar o desafio.
- **Cartas já em jogo:** manter todas na regra antiga. Descartada pelo mantenedor: a regra nova vale também para as abertas, com a ressalva abaixo.

## Decisão

1. **Alvo por tipo.** O alvo de um treino é o mínimo do tipo dele (o da meta por tipo que o inclui ou, sem meta, a duração mínima do desafio) mais os minutos da carta. Exemplo, com 60 min no geral, Yoga a 30 min e Ciclismo a 90 min: a +20 MIN pede 50 min de Yoga, 1h50 de Ciclismo e 1h20 dos outros tipos.
2. **Dia proporcional.** Fora da Fusão, cada treino do dia preenche `duracao_segundos / alvo do tipo`, e o dia cumpre a carta quando as partes somam 1, com o arredondamento a 9 casas da `0045`. 25 min de Yoga (50%) + 40 min de musculação (50%) cumprem a +20 MIN.
3. **Nos dois sentidos.** Um tipo com mínimo maior que o do desafio pede mais que antes: a +10 MIN com Ciclismo a 90 min pede 1h40, e não 1h10.
4. **Fusão.** Vale um treino só, como na `0070`: ele precisa durar pelo menos o alvo do tipo dele. +10 MIN com +20 MIN pede o mínimo do tipo + 30 minutos.
5. **O que fica gravado.** A Jogada guarda o desafio de onde saiu o alvo (`jogadas.desafio_id`), além de `duracao_alvo_segundos`, que continua sendo o alvo geral. O DESAFIO DUPLO copia os dois; a MUDANÇA DE PLANOS grava os do desafio ativo no aceite, ou os limpa quando o objetivo novo não é de duração.
6. **Jogadas sem desafio gravado** (`desafio_id` nulo) seguem a regra antiga, com o alvo único.
7. **Cartas em jogo na implantação.** A migração grava o desafio nas cartas de duração abertas (sem resposta ou aceitas, dentro do prazo) em que quem recebeu ainda não tem treino desde o envio. As que já têm treino ficam na regra antiga: a situação é calculada na leitura, e trocar a regra poderia desfazer uma carta já cumprida (70 min de pedal, por exemplo) e mexer em Energia e FADIGA já dadas.
8. **Interface.** A Jogada e a prévia trazem `alvosPorTipo`, um item por meta por tipo do desafio. O objetivo mostra o alvo geral e os próprios: "Somar 1h 20min ou mais num mesmo dia (Yoga: 50 min)"; na Fusão, "Um mesmo treino de 1h 20min ou mais (Yoga: 50 min) e …". Com a VOCÊ VAI DE… na Fusão, só o alvo do tipo escolhido. No formulário e ao começar o treino ao vivo, o aviso usa o alvo do tipo do treino: "até o fim desse dia, os treinos precisam somar 50 min de Yoga".

## Casos de borda aceitos

- **O aviso do formulário** olha só o treino que está sendo registrado, como antes: num dia misto, ele diz o alvo do tipo, e o servidor soma as partes.
- **Uma Jogada aberta com treino na implantação** fica na regra antiga até o fim, mesmo que a regra nova fosse melhor para quem recebeu.

## Impacto

- Migração `051-add-desafio-da-jogada.sql`: coluna `jogadas.desafio_id` e o preenchimento das cartas abertas sem treino.
- `ObjetivoCarta.GetAlvo` e a soma das partes em `SituacaoJogada.cs`; `Jogadas.JoinMinimoDoTipoSql` (reusa `ContagensAtividadeDesafio.JoinMetaDoTipoSql`), usado em `Jogadas.LoadAtividadesAsync` e em `JogadasConcluidas`; `Jogadas.FixarObjetivoAsync`, `ResponderJogada`, `ListarJogadas`, `PreverJogada`.
- Interface: `textosCartas.ts`, `objetivoJogada.ts`, `useCartas.ts`; versão 1.14.0.
- Testes: `ProximoTreinoTests` (alvo por tipo, dia misto, mínimo maior, Fusão, falha no fim do dia, Jogada sem mínimo) e `JogadasRoutesTests` (prévia, conclusão com Yoga, tipo sem mínimo, Jogada sem desafio, DESAFIO DUPLO, MUDANÇA DE PLANOS).
