# Prompts do ChatGPT — Enfeites

> Prompts para gerar no ChatGPT (geração de imagem) os 19 Enfeites (`docs/gamificacao.md` §9.1), apoiados no chão da praça e animados (`docs/decisoes/0050-enfeites-no-chao.md`). As imagens geradas são só a **fonte**: elas vão para `fonte/`, e o `build.py` recorta cada objeto, o reduz à escala do mestre da praça, o ajusta à paleta `wrexercise` e monta o atlas `saida/enfeites.png` (4 quadros × 19 linhas de 40×40), copiado para `webapp/public/`. Nunca copie uma imagem gerada direto para `saida/` ou `webapp/public/`.
>
> **Estado:** os 23 Enfeites estão completos (o 23, o Morcego do `Notivago`, vem da folha-base 3, prompt 6, e a tira dele foi desenhada à mão; ver "Estado do 23"), com o cachorro andando (prompt 4) e o tapete se abrindo (prompt 5). As folhas-base estão em `fonte/base.png` e `fonte/base-2.png`; as tiras 01–03, 09–14, 16–22, `tira-cachorro-andando.png` e `tira-zen-aberto.png` estão em `fonte/`; os Enfeites 04–08 e 15 brilham por código (`BRILHO`). Sem `fonte/base.png`, o `build.py` usa os ícones antigos de `fonte/folha.png` (do Gemini).

## Como usar

1. Gere a folha-base (prompt 1 + bloco de estilo) e salve em `fonte/base.png`.
2. Rode `python build.py --recortes`. Ele grava em `preview/recorte-NN-<conquista>.png` cada objeto já reduzido, ampliado 6× sobre magenta.
3. Para cada objeto, abra **um chat novo**, anexe o recorte e use o prompt 2 com a linha da tabela. Salve em `fonte/tira-NN-<conquista>.png` (o `NN` e a conquista são os do nome do recorte).
4. Rode `python build.py` de novo e cole a lista impressa em `webapp/src/features/jogo/enfeitesNaPraca.ts`. Confira `preview/animado.gif`.

**Sem tira:** 04, 05, 06 (kettlebells), 07 (troféu), 08 (suporte de halteres) e 15 (paralelas). O único movimento deles é um brilho, e o `build.py` o desenha por código a partir da base (`BRILHO`): num objeto de 13 px, o brilho do ChatGPT some na redução.

Uma tira que falta não quebra nada: o objeto fica parado no quadro da base. Ao trocar a folha-base, gere de novo os recortes e as tiras: a escala de cada tira vem do objeto na base.

- **Fundo:** magenta chapado `#FF00FF`. O ChatGPT não garante transparência, e o magenta não existe na paleta, então o `build.py` o remove sem ambiguidade.
- **Tamanhos:** a base é paisagem (1536×1024); as tiras são quadradas (1024×1024).
- **Referência de estilo:** para refazer a folha num chat novo sem perder o estilo, anexe a folha anterior e comece o prompt com "Use the attached sheet only as the style reference."
- **Iteração:** corrija na mesma conversa ("keep everything else identical, only redraw cell 10, the dog"). Gerar do zero muda todos os objetos.
- **Licença:** não anexe arte de terceiros: os Enfeites são CC0.

## Bloco de estilo (cole no fim de **todo** prompt)

```text
Style: contemporary urban pixel art for a cozy, playful fitness game, seen in 3/4 top-down view
(front face visible, top surface slightly visible, like objects standing on a city square floor).
Real pixel art enlarged with nearest-neighbor: every art pixel is a crisp 6×6 square block, the
same block size everywhere in the image. 1-pixel near-black outline (#14161f) around each object.
Flat colors with simple shading: one light, one base and one shadow tone per material, light from
the top left. Bold, simple silhouettes that still read at small size.
No anti-aliasing, no blur, no gradients, no glow, no cast shadow on the ground, no ground plane,
no text, no numbers, no letters, no logos, no watermark, no labels, no grid lines, no borders.
Palette only: asphalt greys #14161f #363c52 #5f6783 #8b92ab #b3b8cb, chalk #f5f1e8 #d6d0c0,
coral #c4432c #ff684a #ff9c80, violet #4b35a6 #7957e8 #a58cf4, yellow #d9a02b #ffd34e,
lime #67a24b #a8d978, bronze #8d5a36 #c98a5a, brown #6e4125 #a8693f, silver #d4d8e4,
water blue #4aa8ff.
Background: solid flat magenta #FF00FF everywhere outside the objects.
```

## Prompt 1 — folha-base (1536×1024, paisagem)

```text
Create a 1536×1024 landscape sprite sheet of 19 pixel-art objects that stand on the floor of a
small urban square, arranged in a grid of 5 columns and 4 rows of equal cells (each cell about
307×256 px), read left to right, top to bottom. There are EXACTLY 19 objects: 5 in each of
rows 1, 2 and 3, and 4 in row 4. The last cell (row 4, column 5) stays empty magenta. Do not
skip, merge or reorder any object.
Each object is centered horizontally in its cell, with its base resting on an invisible line near
the bottom of the cell, and a wide magenta margin so no two objects touch.

All objects share ONE scale: a standing adult person would be 40 art pixels tall. The sizes below
are width × height in art pixels (each art pixel = 6×6 screen pixels). Respect them so the objects
keep real-world proportions relative to each other.

Row 1:
1. (16×20) A small green sprout with two leaves in a coral clay pot.
2. (20×28) The SAME coral pot with a taller lime-green plant and three small coral flowers.
3. (28×40) The SAME coral pot, larger, with a small round tree: brown trunk, lime-green crown,
   a few coral fruits.
4. (16×18) A bronze kettlebell sitting on the floor.
5. (19×21) The SAME kettlebell shape, slightly bigger, in silver.

Row 2:
6. (22×25) The SAME kettlebell shape, bigger again, in gold with a small chalk highlight.
7. (20×38) A gold trophy cup with two handles standing on a short square grey concrete pedestal.
8. (28×20) A low grey floor rack holding two pairs of dumbbells.
9. (32×14) Athletics starting blocks on the floor, with a pair of coral running shoes beside them.
10. (22×22) A small brown dog sitting, facing 3/4 toward the viewer, with a coral collar.
    No leash.

Row 3:
11. (36×24) A bicycle in side view parked on its kickstand: grey wheels, coral frame, dark seat.
12. (36×18) A small round inflatable kiddie pool (coral and chalk stripes) filled with blue
    water, with a chalk-and-coral ring buoy floating in it.
13. (34×26) A small street football goal (mini goal) with a chalk net and grey posts, and a
    chalk-and-dark football resting at its foot.
14. (32×12) A violet yoga mat half unrolled flat on the floor, the rolled part at one end.
15. (28×14) A pair of low grey parallettes (calisthenics bars) side by side.

Row 4:
16. (20×24) A rooster standing: chalk-white body, coral comb and wattle, yellow beak and legs,
    dark violet tail feathers.
17. (14×40) A city street lamp post: dark grey pole on a base, lamp head with the glass OFF
    (light grey, not lit).
18. (18×26) A portable party speaker standing upright on two small wheels, dark grey body,
    one big round woofer, a small coral light, a pull-up handle.
19. (22×18) A violet gym duffel bag lying on the floor with coral straps and a chalk water
    bottle leaning against it.
```

(cole o bloco de estilo)

## Prompt 2 — tira de animação (1024×1024, um chat novo por objeto, anexando `recorte-NN-*.png`)

Modelo: troque `{NOME}` e `{MOVIMENTO}` pela linha da tabela abaixo.

```text
The attached image is one pixel-art object on a magenta background: {NOME}.
Create a 1024×1024 image with a 4-frame idle animation of EXACTLY this object, in a 2×2 grid of
equal 512×512 cells: frame 1 top-left, frame 2 top-right, frame 3 bottom-left, frame 4
bottom-right. No borders or lines between cells.

Frame 1 is a faithful copy of the attached object. In every frame the object keeps the same
pixel scale (6×6 blocks per art pixel), the same size, the same colors and the same position in
its cell, centered horizontally, with its base on the same line near the bottom of the cell.
Only this part moves: {MOVIMENTO}
Everything else stays pixel-identical across the 4 frames. The motion is small (1 to 2 art
pixels) and loops smoothly from frame 4 back to frame 1.
```

(cole o bloco de estilo)

| NN | `{NOME}` | `{MOVIMENTO}` |
|---:|---|---|
| 01 | a sprout in a coral pot | the two leaves sway: 1 still, 2 lean right 1 px, 3 still, 4 lean left 1 px. |
| 02 | a flowering plant in a coral pot | the stem and flowers sway: 1 still, 2 lean right 1 px, 3 still, 4 lean left 1 px; the pot does not move. |
| 03 | a small tree in a coral pot | the crown sways: 1 still, 2 crown shifts right 1 px, 3 still, 4 crown shifts left 1 px; one fruit glints chalk in frame 2. |
| 04 | a bronze kettlebell | a light glint slides across it: 1 none, 2 short chalk streak on the upper left, 3 streak at the center, 4 streak on the right fading. |
| 05 | a silver kettlebell | the same glint as a bronze kettlebell: 1 none, 2 upper left, 3 center, 4 right fading. |
| 06 | a gold kettlebell | the glint (1 none, 2 upper left, 3 center, 4 right) plus a 1-pixel chalk sparkle above the handle in frames 2 and 4. |
| 07 | a gold trophy on a concrete pedestal | the cup glints: 1 none, 2 streak on the left of the cup, 3 center, 4 a 2-pixel sparkle above a handle; the pedestal never changes. |
| 08 | a dumbbell rack | a glint runs along the dumbbells: 1 none, 2 on the left pair, 3 on the right pair, 4 none. |
| 09 | starting blocks with running shoes | the shoelaces flutter: 1 rest, 2 lace ends lift 1 px, 3 rest, 4 lace ends shift right 1 px. |
| 10 | a sitting dog with a collar | the tail wags and it breathes: 1 tail left, 2 tail up, 3 tail right, 4 tail up; in frames 2 and 4 the chest rises 1 px. |
| 11 | a parked bicycle | the front wheel turns slowly: the spokes rotate a little each frame (1, 2, 3, 4), and the frame and the rear wheel stay still. |
| 12 | a kiddie pool with a floating buoy | the water shimmers and the buoy bobs: the light ripples on the water move each frame, and the buoy is 1 px lower in frames 2 and 3. |
| 13 | a mini football goal with a ball | the ball rocks and the net ripples: 1 rest, 2 ball rolls 1 px left, 3 rest, 4 ball rolls 1 px right; the net bulges 1 px in frames 2 and 4. |
| 14 | a half-unrolled yoga mat | the mat rolls up and unrolls slightly, like a breath: 1 rest; 2 the roll moves 1 px toward the flat end, which gets 1 px shorter, and the roll turns a little (the spiral at its end rotates); 3 the roll moves 2 px toward the flat end, the flat part 2 px shorter; 4 back to 1 px, as in frame 2. The roll keeps its size; only the flat part gets shorter and longer. |
| 15 | a pair of parallettes | a glint runs along the bars: 1 none, 2 left bar, 3 right bar, 4 none. |
| 16 | a standing rooster | the head bobs: 1 neutral, 2 head forward 1 px and down 1 px, 3 neutral, 4 head up with the beak open and the tail feathers fluffed. |
| 17 | a street lamp post | frame 1 lamp OFF exactly as attached; frames 2, 3 and 4 the glass is lit yellow #ffd34e with a chalk core, and the brightness flickers slightly (2 full, 3 one row dimmer #d9a02b, 4 full). The pole never changes. |
| 18 | a portable party speaker | it pulses to music: 1 rest, 2 the woofer cone pushes out 1 px and the coral light is on, 3 rest, 4 the woofer pushes out and the whole body squashes down 1 px. |
| 19 | a gym duffel bag with a water bottle | a light glint slides down the water bottle: 1 none, 2 top, 3 middle, 4 bottom; the bag stays still. |

## Prompt 3 — folha-base 2: os Enfeites de Futebol, Vôlei e Luta (1536×1024, paisagem)

Os Enfeites de `Craque`, `Levantador` e `FaixaPreta` (`docs/decisoes/0082-esportes-e-animacoes-por-tipo.md`). Ficam numa segunda folha, para não refazer as 19 da primeira. A escala precisa ser a mesma: por isso, a folha traz também o **poste de luz** (o objeto 17), que serve de régua. O `build.py` mede o poste, tira a escala dele e o descarta.

Anexe `fonte/base.png` e comece com "Use the attached sheet only as the style and scale reference.". Salve em `fonte/base-2.png`.

```text
Use the attached sheet only as the style and scale reference.
Create a 1536×1024 landscape sprite sheet of EXACTLY 4 pixel-art objects that stand on the floor of
a small urban square, in a single row of 4 equal cells (each cell 384×1024), left to right. Each
object is centered horizontally in its cell, with its base resting on an invisible line at the
same height in all cells, about 3/4 down the image, with a wide magenta margin around it.

All objects share ONE scale, the SAME as the attached sheet: a standing adult person would be 40
art pixels tall, and each art pixel is a 6×6 block. The sizes below are width × height in art
pixels.

1. (14×40) The SAME city street lamp post as in the attached sheet, lamp OFF: it is only the size
   ruler.
2. (30×14) Football training: three small coral training cones (#ff684a, shadow #c4432c) in a
   short diagonal zigzag line, and a chalk-and-dark football resting beside the first cone.
3. (34×26) A small beach-volleyball net: two grey posts on small bases, a chalk net with a dark
   mesh pattern and a coral top band between them, and a yellow-and-blue volleyball (#ffd34e,
   #4aa8ff) resting at the foot of one post.
4. (16×36) A punching bag on a free-standing floor stand: a dark grey stand with a round base, an
   arm at the top, a short chain, and a hanging red bag (#ff684a, shadow #c4432c) with a chalk
   band.
```

(cole o bloco de estilo)

## Prompt 6 — folha-base 3: o Morcego do Notívago (1536×1024, paisagem)

O Enfeite de `Notivago` (10 treinos a partir das 22h, decisão 0102). Fica numa terceira folha, com duas células: o **poste de luz** de régua (descartado, como na folha-base 2) e o morcego. Anexe `fonte/base.png` e salve em `fonte/base-3.png`. O ChatGPT deixa o poste e o morcego quase na mesma escala da folha-base; o `build.py` mede o poste e usa a altura dele como régua.

```text
Create an image. Use the attached sheet only as the style and scale reference.
Create a 1536x1024 landscape sprite sheet of EXACTLY 2 pixel-art objects that stand on the floor of
a small urban square, in a single row of 2 equal cells (each cell 768x1024), left to right. Each
object is centered horizontally in its cell, with its base resting on an invisible line at the
same height in both cells, about 3/4 down the image, with a wide magenta margin around it.
Both objects share ONE scale, the SAME as the attached sheet: a standing adult person would be 40
art pixels tall, and each art pixel is a 6x6 block. The sizes below are width x height in art pixels.
1. (14x40) The SAME city street lamp post as in the attached sheet, lamp OFF: it is only the size ruler.
2. (26x28) A cute chunky bat FLYING, seen from the front, hovering in the air: wings fully spread
   open and raised a little, violet wing membranes (shadow #4b35a6, base #7957e8, light #a58cf4)
   with darker ribs, a round violet body, small pointed ears, two tiny yellow #ffd34e eyes, one tiny
   chalk fang. Under the bat, on the floor, a small flat dark oval ground shadow (12x3 art pixels,
   asphalt #363c52), centered directly below the bat, with a gap of about 8 art pixels of empty
   magenta between the bat and the shadow so it reads as hovering. The shadow rests on the invisible
   base line.
```

(cole o bloco de estilo, trocando "no cast shadow on the ground" por "no cast shadow on the ground except the bat's small oval shadow", e "around each object" por "around each object (not around the shadow)")

O morcego voa, e a sombra no chão o prende ao piso (todo Enfeite fica no chão da praça). O ChatGPT ignora os tamanhos: o morcego saiu com 38 px de envergadura, quase a largura da bicicleta.

Se o ChatGPT mostrar o aviso "File added to chat only", feche-o antes de digitar: ele tira o foco da caixa de texto.

### Tiras dos Enfeites novos (prompt 2)

Use o prompt 2 com o recorte de cada objeto, como os outros. O `NN` continua a numeração.

| NN | `{NOME}` | `{MOVIMENTO}` |
|---:|---|---|
| 20 | three training cones with a football | the ball rocks between the cones: 1 rest, 2 rolls 1 px right, 3 rest, 4 rolls 1 px left; the cones never move. |
| 21 | a small beach-volleyball net with a ball | the net sways in the wind: 1 rest, 2 the net bellies 1 px right, 3 rest, 4 the net bellies 1 px left; the posts and the ball never move. |
| 22 | a punching bag on a floor stand | the bag swings gently on its chain: 1 still, 2 the bag tilts 1 px right at the bottom, 3 still, 4 tilts 1 px left; the stand never moves. |
| 23 | a flying bat with a small oval shadow on the floor | only the bat moves, and the shadow never changes: 1 as attached (wings raised a little), 2 wings fully up above the head (narrower), 3 as attached, 4 wings down below the body; the body bobs 1 px up in frame 2 and 1 px down in frame 4. |

**Estado do 23:** a tira `fonte/tira-23-notivago.png` existe e passa na frente do `FLUTUAR`. Não veio do ChatGPT (a cota acabou): os quadros 1 e 3 são o recorte, e as asas levantadas (2) e abaixadas (4) foram desenhadas à mão na paleta do morcego, com o SDXL local (img2img a partir do recorte ampliado 18×) só como guia da silhueta. Em 6 px por pixel de arte, o SDXL borra o objeto: cada pixel de arte fica menor que a célula de 8 px dele.

### Prompt 4 — o cachorro andando (1024×1024, um chat novo, anexando `preview/recorte-10-andarilho.png`, gerado por `python build.py --recortes`)

Na Caminhada ao vivo, o cachorro (`Andarilho`) sai do lugar e anda ao lado do Avatar (ADR 0082). Ele precisa de uma tira de caminhada, de lado. O lado esquerdo sai espelhado. Salve em `fonte/tira-cachorro-andando.png`.

```text
The attached image is one pixel-art object on a magenta background: a small brown dog sitting,
with a coral collar.
Create a 1024×1024 image with a 4-frame walk cycle of EXACTLY this dog, in a 2×2 grid of equal
512×512 cells: frame 1 top-left, frame 2 top-right, frame 3 bottom-left, frame 4 bottom-right. No
borders or lines between cells.

The dog is now standing on its four legs and walking to the RIGHT, seen from the side, the same
dog: the same colors, the same collar, the same pixel scale (6×6 blocks per art pixel) and the
same head size as in the attachment. It walks in place: it stays in the same position in every
cell, centered horizontally, with its paws on the same line near the bottom of the cell.
Frame 1: front-right and back-left legs forward, the tail up.
Frame 2: all legs under the body, the body 1 px higher, the tail to the left.
Frame 3: front-left and back-right legs forward, the tail up.
Frame 4: all legs under the body, the body 1 px higher, the tail to the right.
The ears bounce 1 px with the steps. The cycle loops smoothly from frame 4 back to frame 1.
```

(cole o bloco de estilo)

### Prompt 5 — o tapete se abrindo (1024×1024, um chat novo, anexando `preview/recorte-14-zen.png`)

No Yoga ao vivo, o tapete (`Zen`) se abre inteiro quando o Avatar chega (ADR 0082). O quadro 4 fica parado até o fim do treino. Salve em `fonte/tira-zen-aberto.png`.

```text
The attached image is one pixel-art object on a magenta background: a violet yoga mat lying half
unrolled flat on the floor, with the rolled part at one end.
Create a 1024×1024 image with a 4-frame animation of EXACTLY this mat unrolling completely, in a 2×2
grid of equal 512×512 cells: frame 1 top-left, frame 2 top-right, frame 3 bottom-left, frame 4
bottom-right. No borders or lines between cells.

Frame 1 is a faithful copy of the attached mat. In every frame the mat keeps the same pixel scale (6×6
blocks per art pixel), the same width front to back, the same colors, and its bottom edge on the same
line near the bottom of the cell. The flat end (the end without the roll) stays in exactly the same
place in every frame; only the roll moves, rolling away from the flat end along the floor:
Frame 2: the roll has moved 3 art pixels away from the flat end and is a little smaller; the flat part
is 3 px longer.
Frame 3: the roll has moved 6 px away and is only a small curl at the end of the mat.
Frame 4: the mat lies completely flat, fully unrolled: one plain violet rectangle in 3/4 view, with no
roll and no curl, with the same light top edge and shadow front edge as the flat part in frame 1. In
total it is about 8 art pixels longer than in frame 1.
The animation plays once, from rolled to flat.
```

(cole o bloco de estilo)

### Folha-base 2, cachorro e tapete no `build.py`

- `fonte/base-2.png` é lida pela grade (4 células numa linha), e não em ordem de leitura: os cones são baixos e cairiam numa "segunda linha". A escala é a que deixa o poste com a altura dele na base (`REGUA`); o poste é descartado.
- As tiras do cachorro e do tapete são `EXTRAS`: linhas do atlas depois dos 22 Enfeites. O cachorro em pé tem 0,8 da altura do cachorro sentado; o quadro 1 do tapete é alinhado ao tapete da base, para ele se abrir no mesmo lugar.

## Conferência antes de salvar em `fonte/`

- Base: 19 objetos na ordem acima, 5 por linha nas três primeiras e 4 na última (os três kettlebells são as células 4, 5 e 6, esta já na linha 2), a última célula vazia, só magenta em volta, sem texto e sem chão desenhado. Os três vasos e os três kettlebells têm a mesma forma.
- Proporções: o poste e a árvore são os mais altos; a muda e o kettlebell de bronze, os menores.
- Tira: o quadro 1 é igual ao recorte anexado, a base fica na mesma linha nos 4 quadros e só a parte descrita se mexe.
- Se uma tira sair desalinhada, peça no mesmo chat: "keep frame 1 identical to the attachment and redraw frames 2–4 with the object's base on exactly the same line".

## O que o `build.py` faz com as fontes

1. Folha-base: separa as manchas que não são magenta e junta as que quase se encostam (o bloco de largada e os tênis) num objeto. Lê os objetos em ordem de leitura (linhas pela altura, da esquerda para a direita), e não pela grade: o ChatGPT às vezes põe 6 objetos numa linha. Se não achar exatamente 19, para com erro. Reduz **todas com a mesma escala**, pela cor mais comum de cada bloco, para que a maior ocupe os 40 px; assim os objetos mantêm as proporções reais. Cada objeto fica centrado e apoiado na base da célula.
2. Tira: divide em 2×2 e reduz os 4 quadros com a escala que deixa o quadro 1 com a altura do objeto na base. Cada quadro mantém a posição relativa ao quadro 1 (um rabo que balança não arrasta o corpo), e o quadro 1 é alinhado ao objeto da base.
   Se o quadro 1 da tira não combinar com os outros, ponha o Enfeite em `ORDEM_DA_TIRA` com a ordem dos quadros a usar (por exemplo, 2, 3, 4, 3).
   Se a parte que devia ficar parada (um vaso, uma base) tremer entre os quadros, ponha o Enfeite em `PARADO_EMBAIXO` no `build.py`: as linhas de baixo de todos os quadros passam a ser as do quadro 1.
3. Troca cada cor pela mais próxima da paleta `wrexercise` (e das cores do script); o magenta vira transparente.
4. Grava `saida/enfeites.png`, copia para `webapp/public/enfeites.png` e grava `preview/folha-4x.png` e `preview/animado.gif`.
