# 0100 — Uma carta aberta para cada colega

**Status:** DECIDIDA. Tira, de `gamificacao.md` §6.3, os limites de 2 Jogadas recebidas ativas e 2 enviadas ativas (`0035-cartas-e-jogadas.md`, mantidos na `0069-revide-limite-por-sentido.md` e na `0074-carta-jogada-nao-volta.md`). A vaga por sentido (`0069`), o intervalo de 24 horas, a Revanche e a FADIGA (`0089`) e as devoluções (`0087`, `0089`, `0091`) continuam as mesmas.

## Contexto

- O mantenedor notou que jogar cartas está lento e que a Energia se acumula.
- Produção em 14/12/2026: 1 grupo, 4 pessoas, todas no modo Jogo, 23 Jogadas em 4 semanas. As cartas compradas por semana foram de 22 (30/11) para 7 e depois 1.
- O limite de 2 enviadas ativas travou pelo menos 3 vezes: em 30/11 e em 04/12, três pessoas jogaram 2 cartas em um minuto e pararam. Cada Jogada fica aberta por cerca de 2 dias.
- A Energia das cartas: 2045 EN gastos; as Jogadas concluídas devolveram cerca de 725 EN a quem enviou e renderam cerca de 1100 EN a quem cumpriu. As devoluções das cartas não cumpridas e recusadas somam cerca de 340 EN.
- Com a vaga por sentido (`0069`), cada pessoa já tem, no máximo, uma Jogada ativa para cada colega e uma de cada colega.

## Alternativas consideradas

- **Reduzir as devoluções** (voltar à `0074`, ou um quarto do preço): foi o primeiro pedido. As devoluções são a menor parte da Energia das cartas, e o mantenedor preferiu não mexer nelas agora.
- **Teto igual ao número de membros do grupo menos 1, contado no envio:** dá o mesmo resultado que a vaga por sentido, com uma consulta e uma regra a mais. Descartada.
- **Tirar só o teto de enviadas e manter 2 recebidas:** o terceiro colega a jogar na mesma pessoa continuaria bloqueado, e parte da lentidão ficaria. Descartada.
- **Tirar os dois tetos:** escolhida. Menos regra e menos código.

## Decisão

- **Não há mais teto de Jogadas enviadas ativas nem de recebidas ativas.** Saem os erros `LIMITE_JOGADAS_ENVIADAS` e `LIMITE_JOGADAS_RECEBIDAS`.
- **O que limita:** 1 Jogada ativa de uma pessoa para outra, por sentido (`JOGADA_ATIVA_COM_PESSOA`), e 1 Jogada nova para a mesma pessoa a cada 24 horas (`JOGADA_RECENTE`), com a Revanche. Num grupo de N pessoas no modo Jogo, cada uma tem até N − 1 enviadas e N − 1 recebidas.
- **DESAFIO DUPLO:** não muda. A Jogada devolvida continua ocupando a vaga do sentido dela.
- **Devoluções, FADIGA e Convocações:** não mudam.

## Casos de borda aceitos

- **Várias cartas no mesmo treino:** as cartas aceitas valem no próximo treino (`0075`). Com 3 abertas, um treino só decide as 3, e as que ele não cumpre ficam `Falhou`. A falha com FADIGA ativa não soma cargas (`0089`), e a janela da carta (`0086`) tira do caminho o treino fora da hora.
- **Mais de um grupo:** os limites contam as Jogadas da pessoa em todos os grupos. Quem está em dois grupos pode ter uma carta aberta com cada colega de cada um.
- **Várias cartas na Chegada:** quem abre o app pode ter uma carta de cada colega para responder, uma depois da outra (`0076`).

## Impacto

- **Economia:** no grupo de produção, até 12 Jogadas abertas ao mesmo tempo, em vez de 8. Mais Energia sai na compra das cartas; mais Energia entra pelas cartas cumpridas.
- **Backend:** `LimitesJogada.Verificar` perde as duas contagens; `ErrosJogo.Limite` perde as duas mensagens. Sem migração.
- **Frontend:** sai `getLimiteEnvio` (`textosCartas.ts`); a Mão fora do Foco não apaga mais as cartas por limite, e o próximo passo sugere jogar sempre que há Provocação na Mão.
- **Várias cartas na Chegada** (revisão ao vivo com 3 cartas, `PainelChegada.tsx`): o painel da resposta mostra "+N na fila"; respondida a carta, o painel mostra "Faltam mais N cartas pra responder." e só o botão "Próxima carta", e "Registrar treino" e "Depois" ficam para a última. Antes, cada carta oferecia "Registrar treino", que levava à carta seguinte. Respondida a carta, a tela sobe até a praça para a animação e depois desce até o resultado: num celular baixo, os botões ficavam fora da tela. Com 2 ou mais cartas aceitas, a frase da Mão diz "Você tem N cartas valendo. Veja na Mesa o que cada uma pede.".
- **Testes:** `LimitesJogadaTests` e `JogadasRoutesTests`.
- Reavaliar com `metricas.bat` depois de duas semanas: Jogadas enviadas por semana, quantas falham juntas e a Energia gasta. Se a Energia continuar sobrando, olhar primeiro a recompensa de quem enviou e novos itens na Loja.
