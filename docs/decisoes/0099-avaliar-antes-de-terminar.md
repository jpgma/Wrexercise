# 0099 — Avaliar antes de terminar o treino ao vivo

**Status:** DECIDIDA. Estende a `0041-avaliar-antes-de-registrar.md` e a `0047-fila-antes-do-formulario.md` ao "Terminar treino" da `0078-treino-ao-vivo.md`. Ajusta, nas `0041` e `0047`, o lugar do cartão do passo seguinte na tela de avaliação.

## Contexto

A fila de avaliação trava o registro e o começo do treino ao vivo (`409 AVALIACOES_PENDENTES`). Mas um treino ao vivo dura: os colegas registram treinos enquanto a pessoa treina, e ela terminava o dela sem avaliar nenhum. O treino ao vivo virou um jeito de registrar sem passar pela fila. O mantenedor pediu que quem treina ao vivo avalie o que chegou antes de terminar, também no treino começado pelo Movr.

Na mesma revisão de interface, ao vivo e em tela de celular, apareceram três defeitos na tela de avaliação:

- O cartão "Indo para a próxima…" nascia no fim da página, abaixo dos comentários e da pose do IMITA EU!. Fora da tela, ninguém o via: três segundos depois, a tela trocava de treino sem aviso.
- A tela seguinte abria com a rolagem da anterior. A pessoa caía no meio do treino seguinte, sem ver o comprovante nem o "Avaliação X de N". O aplicativo inteiro tinha o mesmo defeito ao trocar de tela.
- O treino sem comprovante ocupava um quadro vazio de 4:3, que empurrava os botões de reação para fora da tela.

## Alternativas consideradas

- **Travar só no aplicativo.** Simples, mas a regra da fila mora no servidor (`0041`), e uma tela antiga ou outra aba terminaria o treino sem avaliar.
- **Terminar e cobrar a fila depois**, no próximo registro. Já é o que acontecia, e é o furo que o pedido fecha.
- **Travar também o "Cancelar treino".** Cancelar apaga o treino e não rende nada: não há o que proteger.
- **Parar o cronômetro durante a fila.** Exigiria um estado novo no servidor ("pausado"). O instante do toque em "Terminar treino" resolve no aplicativo: a duração sugerida parte dele.
- **Rolar a tela até o cartão do passo seguinte**, deixando-o no fim da página. Tira a pessoa de perto dos comentários e move a tela inteira a cada reação.

## Decisão

1. **`POST /api/atividades/{id}/terminar` responde `409 AVALIACOES_PENDENTES`** enquanto a fila de avaliação de quem termina, naquele grupo, não estiver vazia. É a mesma consulta do registro (`ConsultasAtividade.ExistemParaAvaliarAsync`). O treino continua `EmAndamento`.
2. **Vale para o treino começado por um app** (`0081`): o Movr só informa o fim como sugestão, e quem termina é a pessoa, por essa mesma rota. As rotas do app não mudam.
3. **"Cancelar treino" não passa pela fila.** A expiração em 24 horas também não muda.
4. **No cronômetro, "Terminar treino" com fila mostra o aviso da fila** no lugar do formulário: o mesmo cartão do registro ("N treinos esperam sua avaliação", agora o componente `AvisoFila` de `features/atividades`), com "Primeiro você confere os treinos da galera, depois termina o seu. O tempo do seu treino para de contar aqui." e "Continuar treinando". "Começar avaliação" abre a fila com `?depois=terminar&total=N&fim=<instante do toque>`.
5. **O tempo gasto na fila não entra no treino.** O instante do toque em "Terminar treino" segue na URL (`fim`). No fim da fila, "Liberado!" mostra "Terminar meu treino", que volta ao cronômetro com `?terminar=1&fim=…` e abre o formulário já com a duração daquele instante. A pessoa ainda pode diminuí-la. O servidor não conhece `fim`: ele só garante, como antes, que a duração não passa do tempo decorrido.
6. **Na fila vinda do cronômetro, voltar leva ao cronômetro**, não ao início. Se chegar um treino com o formulário aberto, o `409` atualiza a fila e o aviso toma o lugar do formulário.
7. **O passo seguinte fica onde o dedo está.** Na tela de avaliação, a pose do IMITA EU!, "Indo para a próxima…", "Liberado!" e "Tudo em dia" aparecem logo abaixo dos botões de reação, acima dos comentários (`ReacoesAtividade` ganha o espaço `depois`). Se ainda assim nascem fora da tela, ela rola até eles. Quando a reação destrava "A pose vale?", os botões do voto sobem para a tela.
8. **Toda tela nova começa do alto** (`useComecarDoAlto` no `AppLayout`): a troca de caminho por um toque zera a rolagem; voltar mantém a do navegador; a busca da URL (o Foco) não mexe nela.
9. **O treino sem comprovante mostra uma faixa curta** "Sem comprovante anexado", na avaliação e na página da atividade.

10. **Convenções de interface da mesma revisão.** O botão voltar fica no alto, à esquerda (`PageHeader`); a Loja, as Notificações e a página da Convocação, que abrem de vários lugares, voltam para a tela anterior (`back="anterior"`). O `ConfirmDialog` fecha com "Voltar" em vez de "Cancelar", porque várias confirmações são de cancelar algo ("Cancelar treino" ao lado de "Cancelar"). Links e ícones pequenos ganham a área de toque de 44 px (`alvo-toque`). O gráfico de semanas não alarga mais a página.

11. **O passo seguinte do Jogo fica à vista.** No Foco, com a carta pronta, a Mão mostra o texto inteiro da jogada (objetivo, prêmio, prazo e devolução) acima de um botão de largura total; antes, o texto era cortado em 3 linhas ao lado do botão, e a pessoa arremessava sem ler o que apostava. Na Loja, a carta comprada mostra "Na sua Mão · Jogar na praça" no próprio item, porque o aviso some em 3 segundos. Na Chegada, a tela rola até o painel da resposta caber inteiro: num celular baixo, "Aceitar" e "Recusar" nasciam fora da tela.

12. **Tela de erro em pt-BR** (`TelaDeErro`, no roteador): "Ops, deu ruim aqui", com "Tentar de novo" e "Ir para o início", no lugar da tela padrão do roteador, em inglês.

13. **Telas mais curtas, com o mesmo conteúdo.** Na página do grupo, as "Regras do desafio" ficam fechadas, com um resumo da meta ("4 dias por semana · 40 min por dia"); a Classificação continua abaixo delas (ADR 0079), agora perto do topo. A frase que explica a posição na Classificação ganha uma linha própria, na largura toda. O Perfil mostra 4 conquistas e as 3 próximas, com "Ver todas as N conquistas" e "Ver as outras N". O cartão do cronômetro fica mais baixo. Depois de aceitar uma carta, o painel repete o objetivo e o prazo dela.

## Impacto

- Quem treina ao vivo e recebe treinos para avaliar não termina sem avaliá-los. A fila só tem treinos na janela de 48 horas, e quem está dormindo não a tem: ela não prende ninguém.
- O Movr não muda: ele não termina o treino.
- Sem migração. Um teste de integração cobre a recusa e a liberação depois da reação.
- A revisão ao vivo ganhou a skill `ui-live-review` (`.claude/skills/ui-live-review/`), que abre o aplicativo no Chrome numa moldura de celular.
