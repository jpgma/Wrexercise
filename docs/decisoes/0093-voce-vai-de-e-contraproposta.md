# 0093 — VOCÊ VAI DE…, CONTRAPROPOSTA e Respostas visíveis na resposta

**Status:** DECIDIDA. Acrescenta uma Provocação e uma Resposta ao catálogo de `gamificacao.md` §6.1 e muda o painel de resposta da Chegada (`0076-chegada-da-carta-e-treino-antes-do-aceite.md`).

## Contexto

O mantenedor pediu uma Provocação em que quem joga escolhe o tipo do próximo treino de quem recebe, e uma Resposta para quem recebe escolher outro tipo. A única carta que olha o tipo é a VARIEDADE, que só proíbe um tipo (decisão 0071). A Convocação do TODO MUNDO já escolhe um tipo (decisão 0091), mas para o grupo e por 7 dias.

O mantenedor também notou que as Respostas são fáceis de esquecer: na Chegada, a Mão some, e as Respostas apareciam só abaixo de "Aceitar" e "Recusar", sob "Ou aceite com uma Resposta".

## Alternativas consideradas

- **Escolher só entre os tipos que quem recebe já fez** (nos últimos 60 dias): mais justo, mas tira parte da graça de "eu escolho por você" e pede uma consulta a mais. Descartada.
- **Uma lista fixa de tipos que qualquer um faz em qualquer lugar** (sem Natação, Futebol, Vôlei, Luta): descartada, pelo mesmo motivo.
- **Quem joga oferece dois tipos e quem recebe escolhe um:** suaviza demais a carta. Descartada.
- **FADIGA menor na recusa desta carta, ou tipos bloqueados no Perfil ("não faço"):** uma exceção às regras da FADIGA (decisão 0089), ou uma tela nova. Descartadas: a CONTRAPROPOSTA é a válvula de escape.
- **CONTRAPROPOSTA que também escolhe o tipo de quem enviou, ou duas Respostas no mesmo aceite:** descartadas. A defesa (CONTRAPROPOSTA) e o ataque (DESAFIO DUPLO com tipo) ficam em cartas separadas; quem recebe escolhe uma.
- **CONTRAPROPOSTA com a recompensa pela metade, ou sorteando o tipo:** descartadas. A carta é barata e só vale contra a VOCÊ VAI DE…; a recompensa fica igual.
- **Comprar uma Resposta direto no painel da resposta:** descartada. Sem compra na hora, vale a pena guardar uma Resposta útil na Mão.
- **Liberar atrás de uma feature flag:** o mantenedor preferiu liberar direto.

## Decisão

**VOCÊ VAI DE…** (`VoceVaiDe`), Provocação, 50 EN:

- Quem joga escolhe o tipo (`tipoAtividade` em `POST /api/grupos/{id}/jogadas`) entre todos, menos `Outro` e `Esporte` (a mesma lista da Convocação, `CatalogoCartas.TiposEscolhiveis`). Sem tipo, com tipo fora da lista ou com tipo noutra carta: `DADOS_INVALIDOS`.
- Objetivo: o próximo treino (decisão 0075) é do tipo escolhido. Janela: qualquer treino. Prazo: 48 horas. Outro tipo no próximo treino faz a Jogada falhar, com FADIGA e a devolução de metade, como nas outras cartas. Um treino de antes do aceite conta se é do tipo e nunca faz falhar (decisão 0076).
- Fusão: com +10 MIN, +20 MIN, FIM DE SEMANA e ANTES DAS 8. Com a VARIEDADE, não (`FUSAO_INVALIDA`): as duas se contradizem.
- Não entra nas trocas da MUDANÇA DE PLANOS.
- O preço é o maior entre as Provocações: a carta controla muito mais que a VARIEDADE (35).

**CONTRAPROPOSTA** (`Contraproposta`), Resposta, 20 EN:

- Aceita a VOCÊ VAI DE…, sozinha ou numa Fusão, trocando o tipo por outro da mesma lista (`tipoAtividade` em `PUT /api/jogadas/{id}/resposta`). Na Fusão, só o tipo muda.
- Contra outra carta: `CARTA_INVALIDA`. Sem tipo, com o mesmo tipo ou com tipo fora da lista: `OBJETIVO_INVALIDO`.
- A recompensa e o prazo não mudam.

**DESAFIO DUPLO na VOCÊ VAI DE…:** quem recebe aceita e escolhe o tipo da Jogada que volta para quem enviou (`tipoAtividade` obrigatório). A Jogada original mantém o tipo dela. Noutras cartas, o DESAFIO DUPLO não leva tipo (`DADOS_INVALIDOS`).

**Respostas no painel da resposta** (Chegada e Mesa):

- As Respostas da Mão aparecem como cartas, sob "Suas Respostas", **acima** de "Aceitar" e "Recusar".
- A que serve contra esta carta ganha o selo "Serve aqui!" e vem primeiro: a CONTRAPROPOSTA contra a VOCÊ VAI DE…, e a MUDANÇA DE PLANOS quando há troca.
- As que não servem ficam apagadas, com o motivo: "Já é um desafio devolvido", "Não vale em fusão", "Sem objetivo do mesmo nível", "Só contra VOCÊ VAI DE…".
- Escolhida a carta, aparece o que ela pede (o objetivo da MUDANÇA DE PLANOS, o tipo da CONTRAPROPOSTA ou do DESAFIO DUPLO) e o botão "Aceitar com {nome}". O aceite sem Resposta vira "Aceitar sem Resposta · +N EN", em segundo plano.
- Sem Respostas na Mão: "Sem Respostas na mão · elas ficam na Loja pra próxima".

**Na interface:** no Foco, arremessar a VOCÊ VAI DE… (ou uma Fusão com ela) abre a janela "VOCÊ VAI DE…", com "{nome} vai de…", a grade de tipos, a prévia e o botão "Arremessar" ou "Jogar fusão". O objetivo aparece como "Um treino de Natação".

## Impacto

- Migração `048-add-voce-vai-de.sql`: os códigos `VoceVaiDe` e `Contraproposta` em `cartas` e a coluna `jogadas.tipo_atividade`, com os mesmos 10 tipos. Que a coluna esteja preenchida exatamente quando a Jogada tem a VOCÊ VAI DE…, o código confere, porque a carta fica em outra tabela.
- `GET /api/jogo/loja` devolve `tiposEscolhiveis`; `GET /api/grupos/{id}/jogadas` devolve `tipoAtividade`.
- Ícones `carta-vocevaide.png` (um alvo com um dardo) e `carta-contraproposta.png` (um balão de fala com setas trocando de lado), em `pixel-art/cartas/build.py`.
- Risco conhecido: quem não tem uma CONTRAPROPOSTA e recebe um tipo que não pode fazer (Natação, sem piscina) só tem a recusa, com FADIGA. É o preço da carta; se ficar injusto na prática, a alternativa dos tipos bloqueados no Perfil continua aberta.
