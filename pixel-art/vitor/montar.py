"""Monta saida/vitor.aseprite com todas as animações do avatar do Vitor, pelo servidor MCP do
pixel-plugin (como pixel-art/base-masculino/montar.py).

Fontes: as rotações do rotacoes.py (saida/rotations/) e as tiras do reducao.py (saida/quadros/),
geradas a partir das imagens do ChatGPT em fonte/ (fora do git). Cada animação entra já na ordem
dos quadros da folha (SEQUENCIA) e nas 8 direções: o oeste, o noroeste e o sudoeste são o leste, o
nordeste e o sudeste espelhados; a `barra` usa a direção sul em todas e a `largada`, o leste (ou o
oeste espelhado).

Uso: python montar.py   (exige Pillow e o pixel-plugin configurado; ver docs/avatar-kit.md §6)
Gera uma camada e uma tag por animação e direção (por exemplo andar-south-east) e a tag `rotacao`,
com um quadro por direção. Depois de montado, o .aseprite é a fonte da verdade do build.py.
"""

from __future__ import annotations

import pathlib
import sys
import tempfile
from functools import cache

from PIL import Image, ImageOps

from comum import QUADRO

AQUI = pathlib.Path(__file__).resolve().parent
sys.path.insert(0, str(AQUI.parent / "avatar-base"))
from aseprite_mcp import Aseprite  # noqa: E402

SAIDA = AQUI / "saida" / "vitor.aseprite"
QUADROS = AQUI / "saida" / "quadros"
CAMADA = "vitor"

# Direções na ordem da folha, com o nome da tag (como no base masculino) e o do arquivo.
TAGS = ["south", "south-east", "east", "north-east", "north", "north-west", "west", "south-west"]
ESPELHO = {"west": "east", "northwest": "northeast", "southwest": "southeast"}

# (nome, quadros na folha, ms por quadro), na ordem das linhas de docs/avatar-formato.md §6.
ANIMACOES = [
    ("andar", 8, 100), ("correr", 8, 100), ("arremessar", 6, 80), ("comemorar", 9, 120),
    ("receber", 6, 100), ("parado", 4, 200), ("treinando", 6, 90), ("alongar", 4, 150),
    ("olhar", 4, 200), ("aceitar", 4, 120), ("recusar", 3, 150), ("provocar", 4, 120),
    ("dormindo", 4, 350), ("adormecer", 8, 140), ("acordar", 5, 110), ("levantar", 8, 120),
    ("musculacao", 6, 120), ("ciclismo", 6, 80), ("natacao", 6, 110), ("yoga", 4, 400),
    ("calistenia", 4, 150), ("barra", 6, 120), ("volei", 6, 100), ("manchete", 4, 100),
    ("futebol", 8, 90), ("chutar", 6, 80), ("luta", 6, 80), ("largada", 6, 120),
]

# Quadros da tira que entram na tag: índice da própria tira ou (animação, índice) de outra tira da
# mesma direção. Sem entrada, a tira inteira. O `comemorar` gerado tem 8 quadros: o 9º repete o 1º.
SEQUENCIA = {
    "comemorar": [0, 1, 2, 3, 4, 5, 6, 7, 0],
    "dormindo": [1, 2, 1, 3],
    "adormecer": [0, 1, 2, 3, 4, 5, 6, ("dormindo", 1)],
    "acordar": [("dormindo", 1), 2, 3, 4, 5],
    "levantar": [("dormindo", 1), 1, 2, 3, 4, 5, 6, 7],
}
# Os esportes: o 1º quadro (e o último, nas folhas de 6 e 8) é só a calibração.
for _nome, _qt in [("musculacao", 6), ("ciclismo", 6), ("natacao", 6), ("yoga", 4), ("calistenia", 4),
                   ("barra", 6), ("volei", 6), ("manchete", 4), ("futebol", 8), ("chutar", 6), ("luta", 6),
                   ("largada", 6)]:
    SEQUENCIA[_nome] = list(range(1, _qt + 1))
# Animações desenhadas numa direção só: a barra é sempre de frente; a largada, de lado.
UMA_DIRECAO = {
    "barra": {t: "south" for t in TAGS},
    "largada": {t: "west" if "west" in t else "east" for t in TAGS},
}


def origem(tag: str) -> tuple[str, bool]:
    """O arquivo de onde sai a direção da tag e se ele entra espelhado."""
    nome = tag.replace("-", "")
    arq = ESPELHO.get(nome, nome)
    return arq, arq != nome


def sequencia(animacao: str, tag: str) -> list[tuple[str, str, int, bool]]:
    """(tira, direção do arquivo, índice na tira, espelhado) de cada quadro da tag."""
    arq, espelhado = origem(UMA_DIRECAO.get(animacao, {}).get(tag, tag))
    itens = SEQUENCIA.get(animacao)
    if itens is None:
        caminho = QUADROS / f"{animacao}-{arq}.png"
        if not caminho.exists():
            sys.exit(f"falta {caminho.relative_to(AQUI)}: rode reducao.py")
        itens = range(Image.open(caminho).width // QUADRO)
    return [(i[0], arq, i[1], espelhado) if isinstance(i, tuple) else (animacao, arq, i, espelhado) for i in itens]


@cache
def tira(animacao: str, arq: str) -> list[Image.Image]:
    """Os quadros de 64×64 de uma tira do reducao.py."""
    caminho = QUADROS / f"{animacao}-{arq}.png"
    if not caminho.exists():
        sys.exit(f"falta {caminho.relative_to(AQUI)}: rode reducao.py")
    img = Image.open(caminho).convert("RGBA")
    return [img.crop((i * QUADRO, 0, (i + 1) * QUADRO, QUADRO)) for i in range(img.width // QUADRO)]


def tags() -> list[tuple[str, int, list[Image.Image]]]:
    """(nome da tag, ms, quadros), na ordem da folha."""
    rot = []
    for tag in TAGS:
        arq, espelhado = origem(tag)
        q = Image.open(AQUI / "saida" / "rotations" / f"{arq}.png").convert("RGBA")
        rot.append(ImageOps.mirror(q) if espelhado else q)
    out = [("rotacao", 200, rot)]
    for animacao, qt, ms in ANIMACOES:
        for tag in TAGS:
            seq = [ImageOps.mirror(tira(t, a)[i]) if esp else tira(t, a)[i] for t, a, i, esp in sequencia(animacao, tag)]
            if len(seq) != qt:
                sys.exit(f"{animacao}-{tag}: esperado {qt} quadros; veio {len(seq)}")
            out.append((f"{animacao}-{tag}", ms, seq))
    return out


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
        for _, ms, quadros in lista:
            for q in quadros:
                i += 1
                if i == 1:
                    a("set_frame_duration", sprite_path=s, frame_number=1, duration_ms=ms)
                else:
                    a("add_frame", sprite_path=s, duration_ms=ms)
                png = tmp / "quadro.png"
                q.save(png)
                a("import_image", sprite_path=s, image_path=str(png), layer_name=CAMADA, frame_number=i)
                print(f"{saida.name}: quadro {i}/{total}", end="\r", flush=True)
        print()
        # As tags vêm depois de todos os quadros: uma tag que termina no último quadro cresce a cada add_frame.
        inicio = 1
        for nome, _, quadros in lista:
            a("create_tag", sprite_path=s, tag_name=nome, from_frame=inicio, to_frame=inicio + len(quadros) - 1,
              direction="forward")
            inicio += len(quadros)
    return total


def main() -> None:
    sys.stdout.reconfigure(encoding="utf-8")
    lista = tags()
    total = gravar(SAIDA, lista, QUADRO)
    print(f"gerado: {SAIDA.relative_to(AQUI)} ({total} quadros, {len(lista)} tags)")


if __name__ == "__main__":
    main()
