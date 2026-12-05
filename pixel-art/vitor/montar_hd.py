"""Monta a arte do avatar do Vitor na resolução das imagens do ChatGPT, em saida/hd/<animacao>.aseprite.

Os mesmos quadros e as mesmas tags do saida/vitor.aseprite (montar.py), mas cada quadro é o recorte da
folha do ChatGPT sem reduzir: ESCALA px por pixel do Jogo, na célula de 48×48 da folha (o lugar de
cada recorte vem do .json que o reducao.py e o rotacoes.py gravam ao lado de cada tira). O magenta e
as manchas soltas viram transparência, e cada pixel vai para a cor mais próxima da paleta calibrada
da folha (comum.PALETA), como os quadros do Jogo: sem isso, o ruído da imagem gerada deixa cada
quadro com centenas de KB. Oeste, noroeste e sudoeste saem espelhados, como no montar.py.

Um arquivo por animação (e o rotacao.aseprite): o servidor MCP relê e regrava o arquivo inteiro a
cada quadro, e um arquivo só com os 1.280 quadros levaria horas para montar. As imagens do ChatGPT
ficam fora do git: estes arquivos são a única cópia versionada da arte grande.

Uso: python montar_hd.py [animacao ...]   (sem argumentos: todas; cerca de 1 hora)
"""

from __future__ import annotations

import json
import pathlib
import sys
from functools import cache

from PIL import Image, ImageOps

from comum import CELULA, OX, OY, mascara
from montar import ANIMACOES, AQUI, QUADROS, TAGS, gravar, origem, sequencia

ESCALA = 12  # px da arte grande por pixel do Jogo (as folhas do ChatGPT têm de 11 a 13)
LADO = CELULA * ESCALA
HD = AQUI / "saida" / "hd"


@cache
def colocacao(caminho: pathlib.Path) -> dict:
    return json.loads(caminho.read_text(encoding="utf-8"))


@cache
def folha(caminho: str) -> Image.Image:
    return Image.open(AQUI / caminho).convert("RGB")


def recorte(json_tira: pathlib.Path, i: int) -> Image.Image:
    """O quadro i da tira na resolução grande: LADO×LADO, a célula de 48×48 da folha do Jogo."""
    d = colocacao(json_tira)
    q = d["quadros"][i]
    img = folha(d["fonte"])
    x0, y0, cw, ch = q["celula"]
    xmin, ymin, xmax, ymax = q["caixa"]
    bx, by = q["origem"]
    ox, oy = q["pos"]
    escala = d["escala"]

    # Paleta: cada cor calibrada vira a cor canônica dela (preenchida até 256 com a primeira).
    calibrada = [tuple(round(v) for v in c) for c in d["calibrada"]]
    pal = Image.new("P", (1, 1))
    pal.putpalette([v for c in calibrada + [calibrada[0]] * (256 - len(calibrada)) for v in c])
    cel = img.crop((x0 + xmin, y0 + ymin, x0 + xmax, y0 + ymax))
    indices = cel.quantize(palette=pal, dither=Image.Dither.NONE)
    indices.putpalette([v for c in d["cores"] for v in c])
    cel = indices.convert("RGBA")

    alfa = Image.new("L", cel.size, 0)
    px = img.load()
    for x, y in mascara(px, x0, y0, cw, ch, d["area_min"]):
        if xmin <= x < xmax and ymin <= y < ymax:
            alfa.putpixel((x - xmin, y - ymin), 255)
    cel.putalpha(alfa)

    f = ESCALA / escala
    cel = cel.resize((max(1, round(cel.width * f)), max(1, round(cel.height * f))), Image.NEAREST)
    quadro = Image.new("RGBA", (LADO, LADO), (0, 0, 0, 0))
    destino = (round((ox - OX + (xmin - bx) / escala) * ESCALA), round((oy - OY + (ymin - by) / escala) * ESCALA))
    quadro.paste(cel, destino, cel)
    return quadro


@cache
def quadro(tira: str, arq: str, i: int) -> Image.Image:
    return recorte(QUADROS / f"{tira}-{arq}.json", i)


def lista_rotacao() -> list[tuple[str, int, list[Image.Image]]]:
    quadros = []
    for tag in TAGS:
        arq, espelhado = origem(tag)
        q = recorte(AQUI / "saida" / "rotations" / f"{arq}.json", 0)
        quadros.append(ImageOps.mirror(q) if espelhado else q)
    return [("rotacao", 200, quadros)]


def lista_animacao(animacao: str, qt: int, ms: int) -> list[tuple[str, int, list[Image.Image]]]:
    out = []
    for tag in TAGS:
        seq = [ImageOps.mirror(quadro(t, a, i)) if esp else quadro(t, a, i) for t, a, i, esp in sequencia(animacao, tag)]
        if len(seq) != qt:
            sys.exit(f"{animacao}-{tag}: esperado {qt} quadros; veio {len(seq)}")
        out.append((f"{animacao}-{tag}", ms, seq))
    quadro.cache_clear()
    return out


def main() -> None:
    sys.stdout.reconfigure(encoding="utf-8")
    pedidas = set(sys.argv[1:])
    trabalhos = [("rotacao", lista_rotacao)] + [(n, lambda n=n, qt=qt, ms=ms: lista_animacao(n, qt, ms))
                                               for n, qt, ms in ANIMACOES]
    for nome, fazer in trabalhos:
        if pedidas and nome not in pedidas:
            continue
        lista = fazer()
        total = gravar(HD / f"{nome}.aseprite", lista, LADO)
        print(f"gerado: saida/hd/{nome}.aseprite ({total} quadros, {len(lista)} tags)")
        folha.cache_clear()


if __name__ == "__main__":
    main()
