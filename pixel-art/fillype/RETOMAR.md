# Avatar do Fillype: como retomar

Folha de avatar do Fillype em 8 direções, no mesmo fluxo do `pixel-art/guilherme/`: o ChatGPT
gera as folhas de cada animação, `conferir.py` reduz, `montar.py` monta o `.aseprite` e `build.py`
gera a folha. Este arquivo existe enquanto a folha está **parcial**; apague-o quando ela ficar
completa.

## Situação (2026-12-03)

- Design escolhido: opção 2, camiseta branca, bermuda preta com listra cinza, munhequeiras pretas,
  cabelo cacheado com degradê, bigode e cavanhaque, corrente prateada, tênis branco.
- A geração parou no **limite diário de imagens do ChatGPT** (volta cerca de 9 h 40 min depois).
- **Prontas (62 folhas):** `parado`, `andar`, `correr`, `treinando`, `alongar`, `olhar`,
  `arremessar`, `receber`, `aceitar`, `recusar`, `provocar` e `comemorar`, nas 5 direções; e
  `dormindo` em `south` e `southeast`.
- **Faltam (70 folhas):**
  - `dormindo`: `east`, `northeast`, `north`.
  - Nas 5 direções (`south`, `southeast`, `east`, `northeast`, `north`): `musculacao`,
    `ciclismo`, `natacao`, `yoga`, `calistenia`, `volei`, `manchete`, `futebol`, `chutar`, `luta`,
    `adormecer`, `acordar`, `levantar`.
  - Uma direção só: `barra` (`south`) e `largada` (`east`).
- A folha versionada (`saida/fillype.aseprite`, `saida/fillype-importar.png`) é **parcial**: cada
  animação incompleta repete os quadros do `parado` nas 8 direções (`montar.py`, `falta()`).
  Basta gerar o que falta e rodar `montar.py` e `build.py` de novo.

## Arquivos que ficam fora do git

`fonte/` (as imagens do ChatGPT) e `saida/quadros/`, `saida/referencia/`, `saida/rotations/`
estão no `.gitignore`, como no Guilherme. Elas existem só na máquina onde a geração começou:

- `fonte/base.png`: a rotação em 8 direções gerada no ChatGPT, de onde saem as referências
  (`python rotacoes.py`).
- `fonte/chatgpt/<animacao>-<direcao>.png`: as 62 folhas prontas.

Se `fonte/` se perder, a rotação e as folhas precisam ser geradas de novo.

## Como gerar o que falta

1. No Chrome, no ChatGPT, abra uma conversa nova por animação (dá para usar 3 abas em paralelo).
2. Anexe a referência da direção, `saida/referencia/<direcao>.png`. Em `adormecer`, `acordar` e
   `levantar`, anexe também `saida/referencia/dormindo-<direcao>.png`. Ele sai do
   `python sentado.py`, que precisa do `dormindo` completo nas 5 direções.
3. O texto é `prompts/chatgpt.json` → `prompts[<animacao>]`, mais
   `notasPorDirecao["<animacao>-<direcao>"]` quando existe (bicicleta de frente/de lado/de
   costas no `ciclismo`, golpe de costas na `luta`, `yoga` de lado). O texto já inclui a nota do
   personagem (`nota`).
4. Baixe a imagem gerada como `Downloads/fil-<animacao>-<direcao>.png`.
5. `python conferir.py <animacao> ...` move os downloads para `fonte/chatgpt/`, reduz e grava a
   prévia `preview/_<animacao>.png`. Confira a prévia: o personagem não pode virar de direção nem
   mudar de tamanho; refaça a direção que sair errada.
6. Com tudo pronto: `python montar.py` (cerca de 10 minutos), depois `python build.py`, e
   `scripts/verify.sh` antes do commit.

### Automação no ChatGPT (Claude in Chrome)

- A página bloqueia `eval`: cada chamada ao `javascript_tool` leva o código inteiro.
- Uma chamada que espera mais de cerca de 40 s estoura o tempo do Chrome. Espere em laços de até
  38 s.
- Anexar: `find` "Attach photos" (o `input[type=file]` oculto) e `file_upload` com o caminho da
  referência. O `ref` muda a cada conversa nova.
- Enviar: escreva no `[contenteditable=true]` visível com
  `document.execCommand('insertText', ...)` e clique em `button[type=submit]`.
- Terminou quando a última `img` com `naturalWidth >= 1000` tem um `src` novo e o botão
  `[aria-label="Start Voice"]` voltou. Baixe com `fetch(src)` → `blob` → `<a download>`.
- Limites: "rate limit... wait 2 minutes" (espere e reenvie) e o limite diário ("out of image
  creations", "daily image generation limit"), que só volta horas depois. Não aceite a oferta de
  teste pago.
