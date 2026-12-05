# Avatar do Vitor: como retomar

Folha de avatar do Vitor em 8 direções, no mesmo fluxo do `pixel-art/lula/` (o mais recente: tem o
`montar_hd.py`). Apague este arquivo quando a folha ficar completa.

## Situação (2026-12-05)

- **Design escolhido: opção 5** (o Everyday com o capacete: capacete branco e cinza com grafismos
  verde-limão e queixeira preta, moletom escuro com etiqueta branca, gola e barra coral, jeans
  claro, bota marrom). As outras opções e o `previa.py` ficam em `opcoes/` só até a folha sair.
- Os scripts foram copiados do Lula (`build.py`, `comum.py`, `conferir.py`, `montar.py`,
  `montar_hd.py`, `reducao.py`, `rotacoes.py`, `sentado.py`, `.gitignore`), com o prefixo de
  download `vit-`.
- `prompts/chatgpt.json`: os prompts do Lula com a nota do Vitor, o `comemorar` padrão (o "L" é do
  Lula) e tudo o que falava de cabelo, barba, boca e sobrancelha passado para o capacete, a viseira
  e os olhos. Na natação ele nada de capacete e sem óculos (as cores dos óculos saíram dos `EXTRAS`).
- `fonte/base.png` é, por enquanto, a `opcoes/opcao-5.png`, e a `PALETA` de `comum.py` é provisória,
  tirada dela por amostragem. Na redução de verdade (`python rotacoes.py`, `preview/rotacao-6x.png`)
  o moletom (#433d39) se separa do contorno, ao contrário do que o `previa.py` mostrava.
- Nenhuma animação foi gerada.

## Próximos passos

1. Decidir se a rotação fica como está ou se o moletom vai para um grafite mais claro. Para
   regenerar, use na conversa do ChatGPT (`prompts/opcoes.json`) o `passo2` da opção 5 trocando
   "near-black pullover hoodie" por "dark graphite-grey pullover hoodie (clearly lighter than the
   outline)", salve em `fonte/base.png` e recalibre a `PALETA`.
2. Rode `python rotacoes.py` e confira `preview/rotacao-6x.png`.
3. Gere as 132 folhas no ChatGPT como no Lula (prompt da animação mais a nota da direção, anexando
   `saida/referencia/<direcao>.png`), baixe como `vit-<animacao>-<direcao>.png` e rode
   `conferir.py` em cada animação.
4. `python reducao.py`, `python montar.py` e `python build.py`.
5. `python montar_hd.py` (cerca de 1 hora): grava `saida/hd/<animacao>.aseprite` na resolução das
   imagens do ChatGPT, como no Lula. As imagens do ChatGPT ficam fora do git, então esses arquivos
   são a única cópia versionada da arte grande: versione-os junto com `saida/vitor.aseprite`.
6. Com a folha completa, apague este arquivo, `previa.py` e `opcoes/`.
