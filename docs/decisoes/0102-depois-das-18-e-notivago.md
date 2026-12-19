# 0102 — DEPOIS DAS 18 e Notívago

**Status:** DECIDIDA. Acrescenta uma Provocação ao catálogo da `0075-proximo-treino-e-antes-das-8.md` e usa a janela da carta da `0086-janela-da-carta-e-responder-depois.md`. Não reabre nenhuma delas.

## Contexto

A ANTES DAS 8 pede um treino de manhã cedo, e a `Madrugador` premia quem treina antes das 07:00 com o Galo. Quem treina à noite não tinha uma carta nem uma conquista que o reconhecesse além da `Noturno` (a partir das 20:00, Poste de luz). O mantenedor pediu o par noturno: uma Provocação DEPOIS DAS 18, e uma recompensa como o Galo, o Morcego, para 10 treinos a partir das 22:00.

## Alternativas consideradas

- **Regra da carta.**
  - *Espelho da ANTES DAS 8 (escolhida):* o treino precisa começar a partir das 18:00 e terminar até as 24:00. Treino antes das 18:00 não conta nem faz falhar (janela, `0086`). Treino que atravessa a meia-noite faz a Jogada falhar.
  - *Só começar depois das 18h, sem nunca falhar* (como a FIM DE SEMANA): mais fácil de cumprir. Descartada: a carta ficaria sem risco e perderia o sentido de provocação.
  - *Qualquer treino conta, e antes das 18h falha:* muito duro. Descartada.
- **Preço e prazo.** 40 EN, na faixa da +20 MIN e da ANTES DAS 8, para a MUDANÇA DE PLANOS trocar entre as três. O prazo vai até as 24:00 do segundo dia depois do envio, para sempre haver duas noites inteiras (espelho das duas manhãs). Descartado: 35 EN (faixa da VARIEDADE) e o prazo padrão de 48 horas, que numa carta enviada às 21h deixaria só uma noite.
- **Fusão.** ANTES DAS 8 e DEPOIS DAS 18 não se fundem: nenhum treino cabe nas duas janelas, e a Jogada nunca poderia ser cumprida. A FIM DE SEMANA, a VARIEDADE, a VOCÊ VAI DE… e as de duração se fundem normalmente com a DEPOIS DAS 18.
- **Recompensa.**
  - *Conquista nova `Notivago` e Enfeite novo `morcego` (escolhida):* como `Madrugador` e Galo, contada por atividade (não por dia), horário no fuso do grupo.
  - *Nível 2 do poste (`Noturno` → `Notivago`):* um só espaço na vitrine. Descartada: o Morcego é um objeto novo, não uma evolução do poste.
  - *Trocar a `Noturno` para 22:00:* quem já tem o poste poderia perdê-lo. Descartada.
- **Arte do Morcego.** Primeiro, um morcego dormindo num poleiro. O mantenedor preferiu voando. Como todo Enfeite fica no chão da praça, o morcego paira sobre uma sombra oval, que o prende ao piso e entra na caixa do objeto. Sem tira de bater de asas por falta de cota no gerador de imagens, o `build.py` o animava por código (sobe e desce 1 px, sombra parada). Depois, a tira `fonte/tira-23-notivago.png` passou na frente: asas abertas, levantadas, abertas e abaixadas, com o corpo subindo e descendo 1 px. As poses das asas foram desenhadas à mão na paleta do morcego, com o SDXL local só como guia da silhueta.

## Decisão

- Carta `DepoisDas18` ("DEPOIS DAS 18", `Provocacao`, 40 EN): uma atividade que comece a partir das 18:00 e termine até as 24:00 do dia em que começou. Mesmas regras de "próximo treino" (`0075`, `0076`, `0096`), janela (`0086`), Devolução (`0087`, `0089`) e FADIGA.
- Prazo: 24:00 do segundo dia depois do envio (fuso do grupo).
- MUDANÇA DE PLANOS: `+20 MIN ↔ ANTES DAS 8 ↔ DEPOIS DAS 18`.
- Conquista `Notivago` ("Notívago"): 10 atividades verificadas iniciadas a partir das 22:00, e o Enfeite `morcego` ("Morcego"). Um treino às 22h30 conta também para a `Noturno`.
- Sem bônus de Energia novo: o bônus por horário (`CalculoEnergia`) não muda.
- Migração `052`: libera o código nas duas restrições (`cartas` e `jogadas.codigo_objetivo`).

## Impacto

- Backend: catálogo, janela e cumprimento (`SituacaoJogada`), prazo (`PrazoJogada`), fusão e trocas (`CatalogoCartas`), conquista (`ConquistasUsuario`, `ConquistasDoUsuario`) e Enfeite (`Enfeites`).
- Frontend: textos da carta e da prévia, avisos do formulário de treino, dica do Enfeite, atlas da praça, ícone da carta (`carta-depoisdas18.png`) e novidades (1.18.0).
- Arte: ícone da carta (ChatGPT, `pixel-art/cartas/`) e Morcego (ChatGPT, folha-base 3 em `pixel-art/enfeites/`). A linha do Morcego no atlas é a 22, e as linhas dos Enfeites desenhados e extras descem uma.
- Documentação: `funcionalidades.md`, `gamificacao.md` (§6, §9.1) e `modelo-dados.md`.
