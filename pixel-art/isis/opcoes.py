"""Opções de desenho do avatar da Isis: rotações parciais (sul, sudeste, leste), desenhadas
pixel a pixel pelo Claude, sem gerador de imagem, no mesmo esquema do Marcos.

O corpo é uma grade de letras, uma letra por material; cada opção troca as cores e retoca
algumas linhas.

Uso: python opcoes.py   (exige Pillow)
Gera preview/opcoes-8x.png (as opções ampliadas, com o base masculino ao lado) e
preview/opcoes-1x.png.
"""

from __future__ import annotations

import pathlib
import sys

from PIL import Image, ImageDraw, ImageFont

AQUI = pathlib.Path(__file__).resolve().parent
sys.path.insert(0, str(AQUI.parent / "boneco"))
from grade import CELULA, FUNDO, desenhar, folha_base, por  # noqa: E402

DIRECOES = ["south", "southeast", "east"]

# Letras: # contorno, H/h/q cabelo (base, sombra, brilho do cacho), f sobrancelha, s/d pele, r blush, L batom,
# w branco (olho e sorriso), T/t blusa (t: sombra sob o busto), P/p parte de baixo, S/o calçado, m manga transparente, g fivela,
# k brilho da saia, n colar.
SUL = [
    "........................",
    "........########........",
    "......##HHHHHHHH##......",
    "....##HHHHHHHHHHHH##....",
    "...#HHHHHHHHHHHHHHHH#...",
    "..#HHHHHHHHHHHHHHHHHH#..",
    "..#HHHHHHHHHHHHHHHHHH#..",
    "..#HHHHhhhhhhhhhhHHHH#..",
    "..#HHHhsssssssssshHHH#..",
    "..#HHHssffssssffssHHH#..",
    "..#HHHssssssssssssHHH#..",
    ".#HHHHs###ssss###sHHHH#.",
    ".#HHHHsw##ssss##wsHHHH#.",
    "..#HHHsw##ssss##wsHHH#..",
    ".#HHHHsrssssssssrsHHHH#.",
    ".#HHHHHsssLLLLsssHHHHH#.",
    "..#HHHHHhdssssdhHHHHH#..",
    ".#HHHHHHHhdssdhHHHHHHH#.",
    ".#HHHHHHHssssssHHHHHHH#.",
    "..#HHHHHHTTTTTTHHHHHH#..",
    ".#HHHHHTTTTTTTTTTHHHHH#.",
    "..##HH#TTTTTTTTTT#HH##..",
    "....#ss#tttttttt#ss#....",
    "....#ss##TTTTTT##ss#....",
    "....#ss#PPPPPPPP#ss#....",
    "...#ss#PPPPPPPPPP#ss#...",
    "...###PPPPPPPPPPPP###...",
    "......#PPPP##PPPP#......",
    "......#sss#..#sss#......",
    "......#ssd#..#dss#......",
    ".....#SSSS#..#SSSS#.....",
    ".....#oooo#..#oooo#.....",
    ".....#####....#####.....",
    "........................",
]

SUDESTE = [
    ".........######.........",
    ".......##HHHHHH###......",
    ".....##HHHHHHHHHHH#.....",
    "....#HHHHHHHHHHHHHH#....",
    "...#HHHHHHHHHHHHHHHH#...",
    "..#HHHHHHHHHHHHHHHHH#...",
    "..#HHHHHHHhhhhhhhhhH#...",
    "..#HHHHHHhsssssssssH#...",
    "..#HHHHHHHsffssssffH#...",
    "..#HHHHHHHsssssssssH#...",
    "..#HHHHHHHs###ss###H#...",
    "..#HHHHHHHsw##ssw##H#...",
    "..#HHHHHHHsw##ssw##H#...",
    "..#HHHHHHHsrsssssssH#...",
    "..#HHHHHHHsssLLLssHH#...",
    "..#HHHHHHHhdssssshHH#...",
    "..#HHHHHHHHhdssshHHH#...",
    "..#HHHHHHHsssssssHHH#...",
    "..#HHHHHHHTTTTTTTHHH#...",
    "..#HHHHHHHTTTTTTTHHH#...",
    "..#HHHHHTTTTTTTTTTH#....",
    "...##HH#TTTTTTTTT#s#....",
    "....#ss##ttttttt##s#....",
    "....#ss##TTTTTTT##s#....",
    "....#ss#PPPPPPPPP#s#....",
    "....###PPPPPPPPPPP##....",
    "......#PPPPP#PPPPP#.....",
    ".......#sss#.#sss#......",
    ".......#ssd#.#ssd#......",
    ".......#SSS#.#SSSS##....",
    "......#SSSS#.#ooooo#....",
    "......#oooo#.#######....",
    ".......####.............",
    "........................",
]

LESTE = [
    ".........######.........",
    ".......##HHHHHH##.......",
    ".....##HHHHHHHHHH#......",
    "....#HHHHHHHHHHHHH#.....",
    "...#HHHHHHHHHHHHHHH#....",
    "..#HHHHHHHHHHHHHHHH#....",
    "..#HHHHHHHHHHHhhhhh#....",
    "..#HHHHHHHHHHhsssss#....",
    "..#HHHHHHHHHHHssffs#....",
    "..#HHHHHHHHHHHsssss#....",
    "..#HHHHHHHHHHHs###s#....",
    "..#HHHHHHHHHHHsw##s#....",
    "..#HHHHHHHHHHHsw##s#....",
    "..#HHHHHHHHHHHsrsss#....",
    "..#HHHHHHHHHHHsssLL#....",
    "..#HHHHHHHHHHHdsss#.....",
    "..#HHHHHHHHHHHdss#......",
    "..#HHHHHHHHHsssss#......",
    "..#HHHHHHHHHTTTTTT#.....",
    "..#HHHHHHHHHTTTTTT#.....",
    "...#HHHHHHHHTTTTT#......",
    "....#HHHHH#ss#TTT#......",
    ".....######ss#tt#.......",
    "..........#ss#TT#.......",
    "..........#ss#PPP#......",
    "..........#ss#PPP#......",
    ".........#PPPPPPP#......",
    ".........#PPPPPP#.......",
    ".........#sss#..........",
    "........##ssd#..........",
    "........#SSSSS##........",
    "........#oooooo#........",
    ".........#######........",
    "........................",
]

BASE = {"south": SUL, "southeast": SUDESTE, "east": LESTE}

PELE = {
    "#": "#0e071b", "H": "#2b2125", "h": "#1b1417", "q": "#4d3b36", "f": "#5a4038", "s": "#d9a27c", "d": "#b87f5e",
    "r": "#e39a86", "L": "#c8424e", "w": "#ece4de",
}


def cachos(grade: list[str], quais: tuple[int, ...]) -> None:
    """Borda ondulada atrás do cabelo: nessas linhas ele avança 1 px."""
    for y in quais:
        if grade[y].startswith("..#"):
            grade[y] = ".#H" + grade[y][3:]


def textura(grade: list[str]) -> list[str]:
    """Cachos: pontos de brilho e de sombra espalhados no cabelo, sempre nos mesmos lugares."""
    def letra(x: int, y: int, a: str) -> str:
        if a != "H":
            return a
        return "q" if (3 * x + 5 * y) % 11 == 0 else "h" if (7 * x + 3 * y) % 13 == 0 else "H"
    return ["".join(letra(x, y, a) for x, a in enumerate(linha)) for y, linha in enumerate(grade)]


cachos(SUDESTE, (5, 6, 9, 10, 13, 14, 16, 17, 19))
cachos(LESTE, (5, 6, 9, 10, 13, 14, 16, 17, 19))


def linhas(grade: list[str], inicio: int, novas: list[str]) -> None:
    grade[inicio:inicio + len(novas)] = novas


def brilhos(grade: list[str], pontos: list[tuple[int, int]]) -> None:
    for y, x in pontos:
        por(grade, y, x, "k")


# --- retoques de cada opção --------------------------------------------------------------------

def de_preto(g: dict[str, list[str]]) -> None:
    """Blusa de gola alta com manga transparente, cinto de fivela dourada e pantalona."""
    s, se, l = g["south"], g["southeast"], g["east"]
    por(s, 18, 9, "TTTTTT")
    for y in (22, 23, 24):
        por(s, y, 5, "mm")
        por(s, y, 17, "mm")
    por(s, 24, 11, "gg")
    linhas(s, 27, [".....#PPPPP##PPPPP#....."] * 3 + [".....#ppppp##ppppp#.....", ".....#SSSSS##SSSSS#.....",
                                                       ".....##############....."])
    por(se, 17, 10, "TTTTTTT")
    for y in (21, 22, 23):
        por(se, y, 18, "m")
    for y in (22, 23):
        por(se, y, 5, "mm")
    por(se, 24, 13, "gg")
    linhas(se, 27, ["......#PPPPP#PPPPP#....."] * 3 + ["......#ppppp#ppppp#.....", "......#SSSSS#SSSSSS#....",
                                                      "......##############...."])
    por(l, 17, 12, "TTTTT")
    for y in (21, 22, 23, 24):
        por(l, y, 11, "mm")
    por(l, 24, 16, "g")
    linhas(l, 27, [".........#PPPPPP#......."] * 3 + [".........#pppppp#.......", ".........#SSSSSSS#......",
                                                     ".........#########......"])


def alcas(g: dict[str, list[str]]) -> None:
    por(g["south"], 18, 9, "TssssT")
    por(g["southeast"], 17, 10, "TsssssT")
    por(g["east"], 17, 12, "ssTss")


def vestido(g: dict[str, list[str]]) -> None:
    """Vestido de alcinha até o joelho."""
    alcas(g)
    linhas(g["south"], 27, [".....#PPPPPPPPPPPP#.....", ".....#pppppppppppp#.....", ".....##ssd####dss##....."])
    linhas(g["southeast"], 26, ["......#PPPPPPPPPPP#.....", "......#ppppppppppp#.....",
                                "......##ssd###ssd##....."])
    linhas(g["east"], 28, [".........#pppppp#.......", "........##ssd####......."])


def academia(g: dict[str, list[str]]) -> None:
    """Top de alcinha, barriga de fora e legging."""
    alcas(g)
    s, se, l = g["south"], g["southeast"], g["east"]
    por(s, 23, 9, "ssssss")
    linhas(s, 28, ["......#PPP#..#PPP#......", "......#ppp#..#ppp#......"])
    por(se, 23, 9, "sssssss")
    for y, t in ((27, "PPP"), (28, "ppp")):
        por(se, y, 8, t)
        por(se, y, 14, t)
    por(l, 23, 14, "ss")
    por(l, 28, 10, "PPP")
    por(l, 29, 10, "ppp")


def festa(g: dict[str, list[str]]) -> None:
    """Top tomara que caia, colar e saia longa com brilho."""
    s, se, l = g["south"], g["southeast"], g["east"]
    por(s, 18, 11, "nn")
    linhas(s, 27, [".....#PPPPPPPPPPPP#.....", "....#PPPPPPPPPPPPPP#....", "....#PPPPPPPPPPPPPP#....",
                   "....#pppppppppppppp#....", "....###SSS####SSS###....", "......#####..#####......"])
    brilhos(s, [(25, 10), (26, 14), (27, 8), (27, 15), (28, 12), (28, 6), (29, 9), (29, 17), (29, 13)])
    por(se, 17, 13, "n")
    linhas(se, 26, ["......#PPPPPPPPPPP#.....", ".....#PPPPPPPPPPPPP#....", ".....#PPPPPPPPPPPPP#....",
                    ".....#ppppppppppppp#....", ".....###SSS###SSSS##....", ".......#####.######.....",
                    "........................"])
    brilhos(se, [(24, 11), (25, 15), (26, 9), (27, 13), (27, 17), (28, 7), (28, 11), (28, 15)])
    por(l, 17, 15, "n")
    linhas(l, 27, [".........#PPPPPPP#......", "........#PPPPPPPP#......", "........#PPPPPPPP#......",
                   "........#pppppppp#......", "........####SSSSS#......", "...........#######......"])
    brilhos(l, [(25, 15), (26, 12), (27, 14), (28, 10), (28, 15), (29, 12)])


OPCOES = [
    ("1 · Toda de preto", "blusa de manga transparente, cinto de fivela dourada, pantalona",
     {"T": "#4a4654", "t": "#373340", "P": "#34343e", "p": "#26262e", "S": "#1e1e25", "m": "#8a6558", "g": "#ffd34e"}, [de_preto]),
    ("2 · Vestido verde", "vestido oliva de alcinha, sandália",
     {"T": "#7c8552", "t": "#636b40", "P": "#7c8552", "p": "#636b40", "S": "#8a5a3c", "o": "#5a3a28"}, [vestido]),
    ("3 · Academia", "top coral, legging preta, tênis branco",
     {"T": "#ff684a", "t": "#d94f36", "P": "#34343e", "p": "#26262e", "S": "#e6e2e0", "o": "#b9b4b6"}, [academia]),
    ("4 · Festa", "top preto tomara que caia, saia longa com brilho, batom vermelho",
     {"T": "#3a3a46", "t": "#2a2a33", "P": "#2a2a33", "p": "#1e1e25", "S": "#e6e2e0", "k": "#cfc9e0", "n": "#ece4de",
      "L": "#d62f45"}, [festa]),
]


def main() -> None:
    (AQUI / "preview").mkdir(exist_ok=True)
    base = folha_base()
    colunas = len(DIRECOES) + (1 if base else 0)
    um = Image.new("RGBA", (CELULA * colunas, CELULA * len(OPCOES)), FUNDO)
    for n, (_, _, cores, retoques) in enumerate(OPCOES):
        grades = {d: list(g) for d, g in BASE.items()}
        for retoque in retoques:
            retoque(grades)
        for k, d in enumerate(DIRECOES):
            um.alpha_composite(desenhar(textura(grades[d]), PELE | cores), (k * CELULA, n * CELULA))
        if base:
            um.alpha_composite(base.crop((0, 0, CELULA, CELULA)), (len(DIRECOES) * CELULA, n * CELULA))
    um.save(AQUI / "preview" / "opcoes-1x.png")

    e, faixa = 8, 24
    fonte = ImageFont.truetype("arial.ttf", 15)
    alto = CELULA * e + faixa
    grande = Image.new("RGBA", (um.width * e, alto * len(OPCOES)), FUNDO)
    pena = ImageDraw.Draw(grande)
    for n, (nome, descricao, _, _) in enumerate(OPCOES):
        linha = um.crop((0, n * CELULA, um.width, (n + 1) * CELULA))
        grande.paste(linha.resize((linha.width * e, CELULA * e), Image.NEAREST), (0, n * alto + faixa))
        pena.text((8, n * alto + 5), f"{nome}: {descricao}" + ("   (à direita: base masculino)" if base else ""),
                  fill=(255, 211, 78, 255), font=fonte)
    grande.save(AQUI / "preview" / "opcoes-8x.png")
    print("preview/opcoes-8x.png", grande.size)


if __name__ == "__main__":
    main()
