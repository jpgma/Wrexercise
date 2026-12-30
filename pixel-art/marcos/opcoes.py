"""Opções de desenho do avatar do Marcos: rotações parciais (sul, sudeste, leste), desenhadas
pixel a pixel pelo Claude, sem gerador de imagem.

Cada figura sai no tamanho final do jogo (33 px de altura com o contorno, célula de 48×48, pés na
mesma linha do base masculino). O corpo é uma grade de letras, uma letra por material; cada opção
troca as cores e retoca algumas linhas.

Uso: python opcoes.py   (exige Pillow)
Gera preview/opcoes-8x.png (as opções ampliadas, com o base masculino ao lado) e
preview/opcoes-1x.png.
"""

from __future__ import annotations

import io
import pathlib
import subprocess

from PIL import Image, ImageDraw, ImageFont

AQUI = pathlib.Path(__file__).resolve().parent
CELULA, LARGURA, OX, OY = 48, 24, 12, 12  # a grade de 24 colunas fica em (12, 12) na célula
FUNDO = (0x22, 0x26, 0x33, 255)
DIRECOES = ["south", "southeast", "east"]

# Letras: # contorno, H/h cabelo, f degradê das laterais, s/d pele, B barba, b barba rala, w branco (olho e sorriso),
# T/t blusa, P/p short, S/o tênis, W relógio, x tatuagem, G óculos, E estampa, e/y detalhes da estampa.
SUL = [
    "........................",
    ".........######.........",
    ".......##HHHHHH##.......",
    "......#HHHHHHHHHH#......",
    ".....#HHHHHHHHHHHH#.....",
    ".....#HHHHHHHHHHHH#.....",
    "....#fHHHHHHHHHHHHf#....",
    "....#fHhhhhhhhhhhHf#....",
    "....#fhsssssssssshf#....",
    "....#fssssssssssssf#....",
    "....#fsHHHssssHHHsf#....",
    "...#sssw##ssss##wsss#...",
    "...#sssw##ssss##wsss#...",
    "....#bsw##ssss##wsb#....",
    ".....#bbsbbbbbbsbb#.....",
    "......#bbbwwwwbbb#......",
    ".......###bbbb###.......",
    ".....#TTTT####TTTT#.....",
    "....#TTTTTTTTTTTTTT#....",
    "...#TTTTTTTTTTTTTTTT#...",
    "...#TTTtTTTTTTTTtTTT#...",
    "...#ssd#TTTTTTTT#dss#...",
    "...#sxs#TTTTTTTT#sss#...",
    "..#sxs#TTTTTTTTTT#WWW#..",
    "..#sss#PPPPPPPPPP#sss#..",
    "...###PPPPPPPPPPPP###...",
    ".....#PPPPP##PPPPP#.....",
    ".....#ppppp##ppppp#.....",
    "......#sss#..#sss#......",
    "......#ssd#..#dss#......",
    ".....#SSSS#..#SSSS#.....",
    ".....#oooo#..#oooo#.....",
    ".....#####....#####.....",
    "........................",
]

SUDESTE = [
    "..........#####.........",
    "........###HHH###.......",
    "......##HHHHHHHHH#......",
    ".....##HHHHHHHHHHH#.....",
    ".....#HHHHHHHHHHHHH#....",
    "....##HHHHHHHHHHHHH#....",
    "....#fHHHHhhhhhhhhh#....",
    "....#ffHHhsssssssss#....",
    "....#fffHhsssssssss#....",
    "....#fffhssHHHssHHH#....",
    ".....#sfbsss##sss###....",
    ".....#ssbssw##ssw###....",
    ".....#ddbbsw##ssw###....",
    "......#dbbbsbbbbbbb#....",
    ".......##bbbbwwwbb#.....",
    "........##bbbbbbb#......",
    "......###TT######.......",
    ".....#TTTTTTTTTTTT#.....",
    "....#TTTTTTTTTTTTT#.....",
    "....#TTTtTTTTTTTTT##....",
    "....#ssd#TTTTTTTTT#s#...",
    "....#sxs#TTTTTTTTT#s#...",
    "...#sxs#TTTTTTTTTT#WW#..",
    "...#sss#PPPPPPPPPP#ss#..",
    "...####PPPPPPPPPPP####..",
    "......#PPPPP#PPPPP#.....",
    "......#ppppp##pppp#.....",
    ".......#sss#.#sss#......",
    ".......#ssd#.#ssd#......",
    ".......#SSS#.#SSSS##....",
    "......#SSSS#.#ooooo#....",
    "......#oooo#.#######....",
    ".......####.............",
    "........................",
]

LESTE = [
    "..........#####.........",
    "........###HHH###.......",
    ".......#HHHHHHHHH#......",
    "......#HHHHHHHHHHH#.....",
    ".....#HHHHHHHHHHHHH#....",
    ".....#HHHHHHHHHHHHH#....",
    "....#fHHHHHHHHHhhhh#....",
    "....#ffHHHHHHhsssss#....",
    "....#fffffHHhssssss#....",
    "....#ffffffffsssHHs#....",
    ".....#fffsssbsss##s#....",
    ".....#fffsssbssw##s#....",
    ".....##ddssbbssw##s#....",
    "......##dsbbbsssbbb#....",
    "........#dbbbbbsbb#.....",
    ".........#dbbbbbb##.....",
    ".........#TTT####.......",
    "........#TTTTTT#........",
    "........#TTTTTTT#.......",
    "........#tttTTTT#.......",
    "........#sss#TTT#.......",
    "........#sxs#TTTT#......",
    "........#sxs#TTTT#......",
    ".........#sss#TTT#......",
    ".........#sss#PPP#......",
    ".........#ss#PPPP#......",
    ".........##PPPPP#.......",
    ".........#pppppp#.......",
    ".........#sss#..........",
    "........##ssd#..........",
    "........#SSSSS##........",
    "........#oooooo#........",
    ".........#######........",
    "........................",
]

BASE = {"south": SUL, "southeast": SUDESTE, "east": LESTE}

PELE = {
    "#": "#0e071b", "H": "#2a2226", "h": "#1d1619", "f": "#5a4038", "s": "#c98a62", "d": "#a76a4b",
    "B": "#3b2823", "b": "#8f5f48", "w": "#ece4de", "W": "#ece4de", "x": "#8d7468",
}


def por(grade: list[str], linha: int, coluna: int, texto: str) -> None:
    grade[linha] = grade[linha][:coluna] + texto + grade[linha][coluna + len(texto):]


def trocar(grade: list[str], linhas: range, de: str, para: str) -> None:
    for y in linhas:
        grade[y] = grade[y].replace(de, para)


# --- retoques de cada opção --------------------------------------------------------------------

def oculos(g: dict[str, list[str]]) -> None:
    """Armação retangular: barra em cima, laterais e base; o olho fica com 2 px de altura."""
    s, se, l = g["south"], g["southeast"], g["east"]
    por(s, 10, 6, "GGGGGGGGGGGG")
    for y in (11, 12):
        por(s, y, 6, "Gw##G")
        por(s, y, 13, "G##wG")
    por(s, 13, 6, "GGGGG")
    por(s, 13, 13, "GGGGG")
    por(se, 9, 10, "GGGGGGGGG")
    por(se, 10, 7, "GGGGw##GGw")
    por(se, 11, 10, "Gw##GGw")
    por(se, 12, 10, "GGGGGGGGG")
    por(l, 9, 13, "GGGGGG")
    por(l, 10, 10, "GGGGGw##G")
    por(l, 11, 14, "Gw##G")
    por(l, 12, 13, "GGGGGG")


def bermuda(g: dict[str, list[str]]) -> None:
    """Bermuda até o joelho: uma linha a mais de tecido."""
    por(g["south"], 27, 6, "PPPPP")
    por(g["south"], 27, 13, "PPPPP")
    por(g["south"], 28, 5, ".#ppp#..#ppp#.")
    por(g["southeast"], 26, 7, "PPPPP")
    por(g["southeast"], 26, 14, "PPPP")
    por(g["southeast"], 27, 8, "ppp")
    por(g["southeast"], 27, 14, "ppp")
    por(g["east"], 27, 10, "PPPPPP")
    por(g["east"], 28, 10, "ppp")


def estampa(g: dict[str, list[str]]) -> None:
    s, se = g["south"], g["southeast"]
    for y, t in ((18, "wwwwww"), (19, "EEyyEE"), (20, "EyeeEE"), (21, "EeeeEE"), (22, "EEeeeE")):
        por(s, y, 9, t)
    for y, t in ((18, "wwwww"), (19, "EyyEE"), (20, "EeeEE"), (21, "EeeeE")):
        por(se, y, 11, t)
    por(g["east"], 20, 15, "E")
    por(g["east"], 21, 15, "EE")


def regata(g: dict[str, list[str]]) -> None:
    s, se, l = g["south"], g["southeast"], g["east"]
    por(s, 17, 5, "#sTTT####TTTs#")
    por(s, 18, 4, "#ssTTTTssTTTTss#")
    por(s, 19, 3, "#sssTTTTTTTTTTsss#")
    por(s, 20, 3, "#ssd#TTTTTTTT#dss#")
    por(se, 16, 6, "###sT######")
    por(se, 17, 5, "#ssTTTTTTTTTT#")
    por(se, 18, 4, "#sssTTTTTTTTTT#")
    por(se, 19, 4, "#ssd#TTTTTTTTT##")
    por(l, 17, 8, "#TsssTT#")
    por(l, 18, 8, "#sssTTTT#")
    por(l, 19, 8, "#sss#TTT#")


OPCOES = [
    ("1 · Dia a dia", "camiseta preta, short cinza, relógio branco, tatuagem",
     {"T": "#34343e", "t": "#26262e", "P": "#6b6e74", "p": "#55585e", "S": "#34343e", "o": "#e6e2e0"}, []),
    ("2 · De óculos", "camiseta cinza, bermuda jeans, óculos, tênis preto",
     {"T": "#8b8d92", "t": "#6f7176", "P": "#9fc0dc", "p": "#7fa2c4", "S": "#34343e", "o": "#e6e2e0",
      "G": "#5d6884"}, [oculos, bermuda]),
    ("3 · Academia", "regata coral, short preto, tênis branco",
     {"T": "#ff684a", "t": "#d94f36", "P": "#34343e", "p": "#26262e", "S": "#e6e2e0", "o": "#b9b4b6"}, [regata]),
    ("4 · A camiseta", "camiseta preta estampada, bermuda jeans",
     {"T": "#34343e", "t": "#26262e", "P": "#9fc0dc", "p": "#7fa2c4", "S": "#34343e", "o": "#e6e2e0",
      "E": "#9db4e8", "e": "#f4f0ee", "y": "#ffd34e"}, [estampa, bermuda]),
]


def desenhar(grade: list[str], cores: dict[str, str]) -> Image.Image:
    img = Image.new("RGBA", (CELULA, CELULA), (0, 0, 0, 0))
    for y, linha in enumerate(grade):
        if len(linha) != LARGURA:
            raise SystemExit(f"linha {y} com {len(linha)} colunas: {linha!r}")
        for x, letra in enumerate(linha):
            if letra != ".":
                c = cores[letra].lstrip("#")
                img.putpixel((OX + x, OY + y), (int(c[0:2], 16), int(c[2:4], 16), int(c[4:6], 16), 255))
    return img


def folha_base() -> Image.Image | None:
    """A folha do base masculino, para comparar o tamanho: a do disco ou, sem ela, a do último commit."""
    caminho = "Wrexercise/webapp/public/avatar-base-masculino.png"
    raiz = AQUI.parent.parent
    if (raiz / caminho).exists():
        return Image.open(raiz / caminho).convert("RGBA")
    git = subprocess.run(["git", "show", f"HEAD:{caminho}"], cwd=raiz, capture_output=True, check=False)
    return Image.open(io.BytesIO(git.stdout)).convert("RGBA") if git.returncode == 0 else None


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
            um.alpha_composite(desenhar(grades[d], PELE | cores), (k * CELULA, n * CELULA))
        if base:
            um.alpha_composite(base.crop((0, 0, CELULA, CELULA)), (len(DIRECOES) * CELULA, n * CELULA))
    um.save(AQUI / "preview" / "opcoes-1x.png")

    e, faixa = 8, 24
    fonte = ImageFont.truetype("arial.ttf", 15)
    alto = (CELULA * e + faixa)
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
