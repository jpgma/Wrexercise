# 0096 — Treino ao vivo em andamento quando a carta chega

**Status:** DECIDIDA. Amplia a `0076-chegada-da-carta-e-treino-antes-do-aceite.md`. A regra do próximo treino (`0075`) e a janela da carta (`0086`) não mudam.

## Contexto

Em 05/12/2026, um participante começou um treino ao vivo (Caminhada, 07:19) para cumprir uma Fusão ANTES DAS 8 + FIM DE SEMANA que já tinha aceitado. Às 07:22, outro membro jogou nele a mesma Fusão, e ele aceitou às 07:23. A Caminhada terminou às 07:50, num sábado, e cumpria as duas cartas. Só a primeira foi cumprida.

Uma atividade só podia cumprir uma Jogada se começasse depois do envio (`started_at >= enviada_em`). A Caminhada começou 2 minutos e 41 segundos antes da segunda carta e ficou invisível para ela. O treino seguinte (Musculação às 07:54, até 09:45) virou o próximo treino: estava na janela, terminou depois das 8h, e a carta ficou `Falhou`, com FADIGA. O mantenedor considera que as duas cartas deviam pagar: quem joga uma carta em alguém que já está treinando assume o risco.

## Alternativas consideradas

- **Qualquer treino que termina depois do envio**, também o "Já treinei": cobre mais casos, mas um treino registrado depois do aceite pode ter o início e a duração escolhidos para cobrir o envio. Descartada.
- **Só daqui para frente**, com uma data de corte como `ObjetivoCarta.InicioProximoTreino`: o caso que motivou a decisão continuaria errado e precisaria de correção manual no banco. Descartada.
- **Escolhida:** só o treino ao vivo que estava em andamento quando a carta chegou, com efeito também nas Jogadas passadas.

## Decisão

- Uma atividade `ao_vivo` que começou antes do envio e terminou depois dele (`submitted_at > enviada_em`) é candidata da Jogada, além das que começam entre o envio e o prazo.
- Ela começou antes do aceite, então vale como treino de antes do aceite (0076): conta se cumpre o objetivo e nunca faz a Jogada falhar. Na Fusão e nas cartas de duração, as regras de antes do aceite valem do mesmo jeito.
- O treino ao vivo que terminou antes de a carta chegar continua sem contar.
- **Cálculo:** `Jogadas.NaJanelaDaJogadaSql` concentra o filtro, usado em `Jogadas.LoadAtividadesAsync` e em `JogadasConcluidas` (o aviso `JogadaConcluida` para quem enviou).
- **Interface:** em "Terminar treino", o aviso de cada carta aceita trata o treino que começou antes da carta como de antes do aceite ("Esse treino é de antes do aceite e cumpre a carta de …"), e não mais como "fora do prazo".
- **Interface da Chegada:** com um treino ao vivo no grupo da carta, começado antes de ela chegar, o painel avisa "Seu treino ao vivo de {tipo} já vale pra essa carta: se ele cumprir, ela é sua.", e a nota do "Responder depois do treino" vira "O treino que você já começou não faz a carta falhar. O prazo não muda.". Depois do aceite, se a carta ainda não está cumprida, o painel diz "Seu treino ao vivo de {tipo} vale pra carta de {nome}. Termine cumprindo o objetivo e ela é sua." e tem só o botão "Continuar treino", no lugar de "Registrar treino" e "Depois". Quem joga a carta não vê esse aviso: o treino ao vivo já aparece na praça.
- **Efeito retroativo:** a situação da Jogada é calculada na leitura, então a regra vale também para as Jogadas passadas. Em produção, na data da decisão, duas Jogadas tinham um treino assim. Na de 05/12 a carta passa de `Falhou` para `AguardandoVerificacao` (depois `Concluida`): a FADIGA some, quem recebeu ganha a recompensa e quem enviou perde a devolução de metade. Na outra, de 04/12, o treino não cumpre a carta e nada muda.

## Casos de borda aceitos

- **O aviso `CartaNaoCumprida` já gravado** para quem enviou a carta do caso de 05/12 continua na lista de notificações, com a devolução que não vale mais. A Energia é recalculada na leitura e fica certa. O aviso pode ser apagado à mão.
- **Um treino ao vivo que cumpre duas cartas** cumpre as duas: uma mesma atividade pode concluir mais de uma Jogada (já era assim).

## Impacto

- Sem migração. `Jogadas.NaJanelaDaJogadaSql`, `Jogadas.LoadAtividadesAsync`, `JogadasConcluidas.NotificarAsync`.
- Interface: `objetivoJogada.ts` (`aoTerminar`), `AvisoCartaNoTreino`, `TreinoPage`, `PainelChegada`, versão 1.13.1.
- Testes: `JogadasRoutesTests` (treino ao vivo em andamento quando a carta chega cumpre, e o próximo treino não faz falhar; treino ao vivo terminado antes da carta não conta).
