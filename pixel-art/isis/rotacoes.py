"""Rotações do avatar da Isis em 8 direções (opção 1 de opcoes.py: toda de preto), desenhadas
pixel a pixel pelo Claude, sem gerador de imagem.

O sul, o sudeste e o leste vêm de opcoes.py; o nordeste e o norte estão aqui. O oeste, o noroeste e
o sudoeste são espelhos.

Uso: python rotacoes.py   (exige Pillow)
Gera saida/rotations/<direcao>.png (quadro de 64×64, pés na linha 45, como nos outros avatares) e
preview/rotacao-8x.png (4 colunas × 2 linhas, na ordem de DIRECOES).
"""

from __future__ import annotations

import pathlib

from PIL import Image

from opcoes import BASE, CELULA, FUNDO, OPCOES, PELE, cachos, de_preto, desenhar, textura

AQUI = pathlib.Path(__file__).resolve().parent
DIRECOES = ["south", "southeast", "east", "northeast", "north", "northwest", "west", "southwest"]
QUADRO, DX, DY = 64, 8, 1  # a célula de 48 fica em (8, 1) no quadro de 64
CORES = PELE | OPCOES[0][2]

NORDESTE = [
    ".........######.........",
    ".......##HHHHHH##.......",
    ".....##HHHHHHHHHH#......",
    "....#HHHHHHHHHHHHH#.....",
    "...#HHHHHHHHHHHHHHH#....",
    "..#HHHHHHHHHHHHHHHH#....",
    "..#HHHHHHHHHHHHHHHH#....",
    "..#HHHHHHHHHHHHHHHs#....",
    "..#HHHHHHHHHHHHHHss#....",
    "..#HHHHHHHHHHHHHHss#....",
    "..#HHHHHHHHHHHHHHs##....",
    "..#HHHHHHHHHHHHHHss#....",
    "..#HHHHHHHHHHHHHHss#....",
    "..#HHHHHHHHHHHHHHss#....",
    "..#HHHHHHHHHHHHHHds#....",
    "..#HHHHHHHHHHHHHHH#.....",
    "..#HHHHHHHHHHHHHHH#.....",
    "..#HHHHHHHHHHHHHHTT#....",
    "..#HHHHHHHHHHHHHTTT#....",
    "..#HHHHHHHHHHHHH#mm#....",
    "..#HHHHHHHHHHHHH#mm#....",
    "...#HHHHHHHHHHHH#mm#....",
    "....##HHHHHHHHHH#mm#....",
    "......#m#HHHHHH##mm#....",
    "......#s#P####PP#mm#....",
    "......##PPPPPPPPP#ss#...",
    "......#PPPPPPPPPP####...",
    ".......#PPPP#PPPPP#.....",
    ".......#PPPP#PPPPP#.....",
    ".......#PPPP#PPPPP#.....",
    ".......#pppp#ppppp#.....",
    ".......#SSSS#SSSSSS#....",
    ".......#############....",
    "........................",
]

NORTE = [
    "........................",
    "........########........",
    "......##HHHHHHHH##......",
    "....##HHHHHHHHHHHH##....",
    "...#HHHHHHHHHHHHHHHH#...",
    "..#HHHHHHHHHHHHHHHHHH#..",
    "..#HHHHHHHHHHHHHHHHHH#..",
    "..#HHHHHHHHHHHHHHHHHH#..",
    "..#HHHHHHHHHHHHHHHHHH#..",
    "..#HHHHHHHHHHHHHHHHHH#..",
    "..#HHHHHHHHHHHHHHHHHH#..",
    ".#HHHHHHHHHHHHHHHHHHHH#.",
    ".#HHHHHHHHHHHHHHHHHHHH#.",
    "..#HHHHHHHHHHHHHHHHHH#..",
    ".#HHHHHHHHHHHHHHHHHHHH#.",
    ".#HHHHHHHHHHHHHHHHHHHH#.",
    "..#HHHHHHHHHHHHHHHHHH#..",
    ".#HHHHHHHHHHHHHHHHHHHH#.",
    ".#HHHHHHHHHHHHHHHHHHHH#.",
    "..#HHHHHHHHHHHHHHHHHH#..",
    ".#HHHHHHHHHHHHHHHHHHHH#.",
    "..#HHHHHHHHHHHHHHHHHH#..",
    "...##mm#HHHHHHHH#mm##...",
    "....#mm##HHHHHH##mm#....",
    "....#mm#P######P#mm#....",
    "...#ss#PPPPPPPPPP#ss#...",
    "...###PPPPPPPPPPPP###...",
    ".....#PPPPP##PPPPP#.....",
    ".....#PPPPP##PPPPP#.....",
    ".....#PPPPP##PPPPP#.....",
    ".....#ppppp##ppppp#.....",
    ".....#SSSSS##SSSSS#.....",
    ".....##############.....",
    "........................",
]

cachos(NORDESTE, (5, 6, 9, 10, 13, 14, 16, 17, 19))


def grades() -> dict[str, list[str]]:
    g = {d: list(linhas) for d, linhas in BASE.items()}
    de_preto(g)
    g["northeast"], g["north"] = list(NORDESTE), list(NORTE)
    g = {d: textura(linhas) for d, linhas in g.items()}
    for de, para in (("northeast", "northwest"), ("east", "west"), ("southeast", "southwest")):
        g[para] = [linha[::-1] for linha in g[de]]
    return g


def main() -> None:
    (AQUI / "saida" / "rotations").mkdir(parents=True, exist_ok=True)
    (AQUI / "preview").mkdir(exist_ok=True)
    g = grades()
    folha = Image.new("RGBA", (CELULA * 4, CELULA * 2), FUNDO)
    for i, d in enumerate(DIRECOES):
        cel = desenhar(g[d], CORES)
        caixa = cel.getbbox()
        print(f"{d:10s} {caixa[2] - caixa[0]}×{caixa[3] - caixa[1]} px, pés na linha {caixa[3] - 1 + DY}")
        q = Image.new("RGBA", (QUADRO, QUADRO), (0, 0, 0, 0))
        q.paste(cel, (DX, DY))
        q.save(AQUI / "saida" / "rotations" / f"{d}.png")
        folha.alpha_composite(cel, ((i % 4) * CELULA, (i // 4) * CELULA))
    folha.save(AQUI / "preview" / "rotacao-1x.png")
    folha.resize((folha.width * 8, folha.height * 8), Image.NEAREST).save(AQUI / "preview" / "rotacao-8x.png")
    print("preview/rotacao-8x.png")


if __name__ == "__main__":
    main()
