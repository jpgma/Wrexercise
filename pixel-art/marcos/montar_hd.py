"""Monta a arte do avatar do Marcos ampliada 8×, em saida/hd/<animacao>.aseprite, pelo servidor MCP
do pixel-plugin (como pixel-art/vitor/montar_hd.py).

Cada quadro é a célula de 48×48 da folha do Jogo ampliada 8× (384×384), sem reamostrar. Um arquivo
por animação, mais o rotacao.aseprite, com uma tag por direção (por exemplo andar-south-east). Os
quadros vêm do boneco (animacoes.py) e, na rotação, das grades aprovadas (rotacoes.py): estes
arquivos são uma cópia para abrir e retocar no Aseprite, e a folha do Jogo sai do build.py.

Uso: python montar_hd.py [animacao ...]   (sem argumentos: todas; exige Pillow e o pixel-plugin
configurado, ver docs/avatar-kit.md §6)
"""

from __future__ import annotations

import pathlib
import sys
import tempfile

from PIL import Image

from animacoes import ANIMACOES, quadros
from boneco import CELULA, CORES, DIRECOES
from opcoes import desenhar as grade
from rotacoes import grades

AQUI = pathlib.Path(__file__).resolve().parent
sys.path.insert(0, str(AQUI.parent / "avatar-base"))
from aseprite_mcp import Aseprite  # noqa: E402

ESCALA = 8
LADO = CELULA * ESCALA
HD = AQUI / "saida" / "hd"
CAMADA = "marcos"
TAGS = ["south", "south-east", "east", "north-east", "north", "north-west", "west", "south-west"]


def rotacao() -> list[Image.Image]:
    """As 8 direções aprovadas, na célula de 48×48."""
    g = grades()
    return [grade(g[d], CORES) for d in DIRECOES]


def ampliar(q: Image.Image) -> Image.Image:
    return q.resize((LADO, LADO), Image.NEAREST)


def gravar(saida: pathlib.Path, lista: list[tuple[str, int, list[Image.Image]]], lado: int) -> int:
    """Grava um .aseprite de quadros lado×lado, numa camada só, com uma tag por item da lista."""
    with Aseprite() as a, tempfile.TemporaryDirectory() as t:
        tmp = pathlib.Path(t)
        r = a("create_canvas", width=lado, height=lado, color_mode="rgb")
        saida.parent.mkdir(parents=True, exist_ok=True)
        s = str(saida)
        a("save_as", sprite_path=r["file_path"], output_path=s)
        padrao = a("get_sprite_info", sprite_path=s)["layers"]
        a("add_layer", sprite_path=s, layer_name=CAMADA)
        for camada in padrao:
            a("delete_layer", sprite_path=s, layer_name=camada)
        total = sum(len(q) for _, _, q in lista)
        i = 0
        for _, ms, qs in lista:
            for q in qs:
                i += 1
                if i == 1:
                    a("set_frame_duration", sprite_path=s, frame_number=1, duration_ms=ms)
                else:
                    a("add_frame", sprite_path=s, duration_ms=ms)
                png = tmp / "quadro.png"
                q.save(png)
                a("import_image", sprite_path=s, image_path=str(png), layer_name=CAMADA, frame_number=i)
        # As tags vêm depois de todos os quadros: uma tag que termina no último quadro cresce a cada add_frame.
        inicio = 1
        for nome, _, qs in lista:
            a("create_tag", sprite_path=s, tag_name=nome, from_frame=inicio, to_frame=inicio + len(qs) - 1,
              direction="forward")
            inicio += len(qs)
    return total


def main() -> None:
    sys.stdout.reconfigure(encoding="utf-8")
    pedidas = set(sys.argv[1:])
    trabalhos = [("rotacao", lambda: [("rotacao", 200, [ampliar(q) for q in rotacao()])])]
    for nome, _, ms in ANIMACOES:
        trabalhos.append((nome, lambda nome=nome, ms=ms: [
            (f"{nome}-{tag}", ms, [ampliar(q) for q in quadros(nome)[d]]) for d, tag in enumerate(TAGS)]))
    for nome, fazer in trabalhos:
        if pedidas and nome not in pedidas:
            continue
        lista = fazer()
        total = gravar(HD / f"{nome}.aseprite", lista, LADO)
        print(f"gerado: saida/hd/{nome}.aseprite ({total} quadros, {len(lista)} tags)", flush=True)


if __name__ == "__main__":
    main()
