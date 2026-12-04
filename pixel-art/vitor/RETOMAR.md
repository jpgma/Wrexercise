# Avatar do Vitor: como retomar

Folha de avatar do Vitor em 8 direções, no mesmo fluxo do `pixel-art/fillype/` e do
`pixel-art/guilherme/`. O trabalho parou na **escolha do design**: nenhuma animação foi gerada.
Apague este arquivo quando a folha ficar completa.

## Situação (2026-12-04)

O ChatGPT sugeriu 4 designs a partir de 4 fotos do Vitor e do base padrão. Para cada um, e para um
quinto pedido depois, ele gerou a rotação em 8 direções e uma segunda passada para a escala final
(33 px de altura). As 10 imagens estão em `opcoes/`:

| Opção | Design | Rotação | Passada para 33 px |
|---|---|---|---|
| 1 | Everyday Vitor: moletom preto com etiqueta branca, barra da camiseta coral, jeans claro, bota marrom | `opcao-1.png` | `opcao-1-refino.png` |
| 2 | Coral Athlete: camiseta coral, bermuda preta com listra cinza, tênis marrom (a recomendação do ChatGPT) | `opcao-2.png` | `opcao-2-refino.png` |
| 3 | Workshop Strong: camiseta coral, avental de couro cinza até o meio da coxa, jeans claro, bota | `opcao-3.png` | `opcao-3-refino.png` |
| 4 | Moto Rider: jaqueta grafite com ombros cinza, camiseta coral, jogger e tênis com detalhes verde-limão | `opcao-4.png` | `opcao-4-refino.png` |
| 5 | A opção 1 com o capacete branco e cinza de listras verde-limão, o rosto aparecendo na viseira | `opcao-5.png` | `opcao-5-refino.png` |

- A segunda passada quase não muda a imagem: o ChatGPT não desenha de fato na grade de 33 px. Quem
  limpa é a redução (`rotacoes.py`).
- Na escala do Jogo, o moletom preto das opções 1 e 5 se confunde com o contorno. Se uma delas for
  a escolhida, peça o moletom em grafite (mais claro que o contorno) na rotação final.
- `python previa.py saida.png opcoes/opcao-1-refino.png ...` mostra as rotações reduzidas, uma
  linha por imagem. É uma redução rápida, só para comparar, e erra algumas cores (o verde-limão da
  opção 5 sai laranja).

Os prompts usados estão em `prompts/opcoes.json` (`passo1`; `passo2` com a descrição de
`opcoes[N]`; `passo3`), com o link da conversa no ChatGPT. As fotos do Vitor não entram no git.

## Próximos passos

1. O mantenedor escolhe a opção.
2. Crie a estrutura copiando de `pixel-art/fillype/` os scripts (`build.py`, `comum.py`,
   `conferir.py`, `montar.py`, `reducao.py`, `rotacoes.py`, `sentado.py`), o `.gitignore` e
   `prompts/chatgpt.json`, trocando `fillype`/`Fillype`/`fil-` por `vitor`/`Vitor`/`vit-`.
3. Copie a rotação escolhida para `fonte/base.png`. Se ela precisar de ajuste (o moletom, por
   exemplo), gere de novo no ChatGPT com o `passo2` antes.
4. Recalibre a `PALETA` de `comum.py` com as cores da rotação (k-médias, como no Fillype) e ajuste
   os `EXTRAS` de `reducao.py`. Rode `python rotacoes.py` e confira `preview/rotacao-6x.png`.
5. Troque a nota do personagem (`NOTE ABOUT THIS CHARACTER`) e as descrições da roupa nos prompts
   de `prompts/chatgpt.json`.
6. Gere as 132 folhas no ChatGPT como no Fillype (as notas de costas de `notasPorDirecao` valem
   para qualquer personagem), rode `conferir.py` em cada animação e depois `montar.py` e
   `build.py`.
7. Com a folha completa, apague este arquivo, `previa.py` e `opcoes/`.
