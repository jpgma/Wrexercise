"""Rotações do avatar do Marcos em 8 direções (opção 4 de opcoes.py: camiseta preta estampada e
bermuda jeans), desenhadas pixel a pixel pelo Claude, sem gerador de imagem.

O sul, o sudeste e o leste vêm de opcoes.py; o nordeste e o norte estão aqui. O oeste, o noroeste e
o sudoeste são espelhos, com o relógio (pulso esquerdo) e a tatuagem (antebraço direito) no braço
certo.

Uso: python rotacoes.py   (exige Pillow)
Gera saida/rotations/<direcao>.png (quadro de 64×64, pés na linha 45, como nos outros avatares) e
preview/rotacao-8x.png (4 colunas × 2 linhas, na ordem de DIRECOES, e o base masculino embaixo).
"""

from __future__ import annotations

import pathlib

from PIL import Image

from opcoes import BASE, CELULA, FUNDO, OPCOES, PELE, bermuda, desenhar, estampa, folha_base, por

AQUI = pathlib.Path(__file__).resolve().parent
DIRECOES = ["south", "southeast", "east", "northeast", "north", "northwest", "west", "southwest"]
QUADRO, DX, DY = 64, 8, 1  # a célula de 48 fica em (8, 1) no quadro de 64
CORES = PELE | OPCOES[3][2]

NORDESTE = [
    "..........####..........",
    "........##HHH###........",
    "......##HHHHHHHH##......",
    ".....##HHHHHHHHHH##.....",
    ".....#HHHHHHHHHHHH##....",
    "....##HHHHHHHHHHHHH#....",
    "....#HHHHHHHHHHHHHH#....",
    "....#HHHHHHHHHHHHHs#....",
    "....#fHHHHHHHHHHHfs#....",
    "....#fffffffHHHHffs#....",
    ".....#ffffffffffsss#....",
    ".....#fffffffffsssb#....",
    ".....##ffffffffdsbb#....",
    "......#dfffffffdbbb#....",
    ".......##ddddddbbb#.....",
    ".........#ddddbb##......",
    "........#TTTTT##........",
    ".......#TTTTTTTT#.......",
    "......#TTTTTTTTTTT#.....",
    ".....#t#TTTTTTtTTT#.....",
    ".....#d#TTTTTTtTTT#.....",
    ".....#d#TTTTTT#dss#.....",
    ".....#d#TTTTTT#sxs#.....",
    ".....#W#PPPPPPP#sxs#....",
    "......##PPPPPPP#ss#.....",
    ".......#PPP#PPPP###.....",
    ".......#PPP#PPPP#.......",
    ".......#ppp#pppp#.......",
    ".......#ddd#sssd#.......",
    ".......#SSS#SSSS##......",
    ".......#ooo#SSSSSS#.....",
    ".......#####oooooo#.....",
    "............#######.....",
    "........................",
]

NORTE = [
    "........................",
    ".........######.........",
    ".......##HHHHHH##.......",
    "......#HHHHHHHHHH#......",
    ".....#HHHHHHHHHHHH#.....",
    ".....#HHHHHHHHHHHH#.....",
    "....#HHHHHHHHHHHHHH#....",
    "....#HHHHHHHHHHHHHH#....",
    "....#fHHHHHHHHHHHHf#....",
    "....#ffffHHHHHHffff#....",
    "....#ffffffffffffff#....",
    "...#sffffffffffffffs#...",
    "...#sffffffffffffffs#...",
    "....#dffffffffffffd#....",
    ".....#ddffffffffdd#.....",
    "......#dddddddddd#......",
    ".......###dddd###.......",
    ".....#TTTTttttTTTT#.....",
    "....#TTTTTTTTTTTTTT#....",
    "...#TTTTTTTTTTTTTTTT#...",
    "...#TTTtTTTTTTTTtTTT#...",
    "...#ssd#TTTTTTTT#dss#...",
    "...#sss#TTTTTTTT#sxs#...",
    "..#WWW#TTTTTTTTTT#sxs#..",
    "..#sss#PPPPPPPPPP#sss#..",
    "...###PPPPPPPPPPPP###...",
    ".....#PPPPP##PPPPP#.....",
    ".....#PPPPP##PPPPP#.....",
    "......#ppp#..#ppp#......",
    "......#dss#..#ssd#......",
    ".....#SSSS#..#SSSS#.....",
    ".....#oooo#..#oooo#.....",
    ".....#####....#####.....",
    "........................",
]

# Linha do pulso do braço de perto em cada direção espelhada: lá entra o relógio.
PULSO = {"southeast": 22, "east": 23, "northeast": 23}


def espelhar(grade: list[str], pulso: int) -> list[str]:
    """O outro lado do corpo: o braço de perto passa a ser o esquerdo (relógio, sem tatuagem)."""
    g = [linha.replace("W", "d" if "#W#" in linha else "s") for linha in grade]
    g[pulso] = g[pulso].replace("sxs", "WWW").replace("sss", "WWW", 1)
    return [linha.replace("x", "s")[::-1] for linha in g]


def grades() -> dict[str, list[str]]:
    g = {d: list(linhas) for d, linhas in BASE.items()}
    estampa(g)
    bermuda(g)
    por(g["east"], 28, 9, "#ppp#")
    g["northeast"], g["north"] = list(NORDESTE), list(NORTE)
    for de, para in (("northeast", "northwest"), ("east", "west"), ("southeast", "southwest")):
        g[para] = espelhar(g[de], PULSO[de])
    return g


def main() -> None:
    (AQUI / "saida" / "rotations").mkdir(parents=True, exist_ok=True)
    (AQUI / "preview").mkdir(exist_ok=True)
    g = grades()
    base = folha_base()
    folha = Image.new("RGBA", (CELULA * 4, CELULA * (4 if base else 2)), FUNDO)
    if base:  # o base masculino embaixo, na mesma ordem, para comparar o tamanho
        for i in range(8):
            folha.alpha_composite(base.crop((i * CELULA, 0, (i + 1) * CELULA, CELULA)),
                                  ((i % 4) * CELULA, (2 + i // 4) * CELULA))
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
