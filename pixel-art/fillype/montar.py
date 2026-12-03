"""Monta saida/fillype.aseprite com todas as animações do avatar do Fillype, pelo servidor MCP do
pixel-plugin (como pixel-art/base-masculino/montar.py).

Fontes: as rotações do rotacoes.py (saida/rotations/) e as tiras do reducao.py (saida/quadros/),
geradas a partir das imagens do ChatGPT em fonte/ (fora do git). Cada animação entra já na ordem
dos quadros da folha (SEQUENCIA) e nas 8 direções: o oeste, o noroeste e o sudoeste são o leste, o
nordeste e o sudeste espelhados; a `barra` usa a direção sul em todas e a `largada`, o leste (ou o
oeste espelhado).

Folha parcial: enquanto faltar alguma tira de uma animação (em qualquer direção), ela entra
provisória nas 8 direções, repetindo os quadros do `parado`. O que falta gerar está em RETOMAR.md.

Uso: python montar.py   (exige Pillow e o pixel-plugin configurado; ver docs/avatar-kit.md §6)
Gera uma camada e uma tag por animação e direção (por exemplo andar-south-east) e a tag `rotacao`,
com um quadro por direção. Depois de montado, o .aseprite é a fonte da verdade do build.py.
"""

from __future__ import annotations

import pathlib
import sys
import tempfile

from PIL import Image, ImageOps

from comum import QUADRO

AQUI = pathlib.Path(__file__).resolve().parent
sys.path.insert(0, str(AQUI.parent / "avatar-base"))
from aseprite_mcp import Aseprite  # noqa: E402

SAIDA = AQUI / "saida" / "fillype.aseprite"
QUADROS = AQUI / "saida" / "quadros"
CAMADA = "fillype"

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


def falta(animacao: str) -> bool:
    """Alguma tira que a animação usa, em alguma direção, ainda não foi gerada (ver RETOMAR.md).
    A animação incompleta fica provisória nas 8 direções, para não misturar."""
    usadas = {animacao} | {i[0] for i in SEQUENCIA.get(animacao, []) if isinstance(i, tuple)}
    for tag in TAGS:
        nome = UMA_DIRECAO.get(animacao, {}).get(tag, tag).replace("-", "")
        origem = ESPELHO.get(nome, nome)
        if any(not (QUADROS / f"{a}-{origem}.png").exists() for a in usadas):
            return True
    return False


def tira(animacao: str, tag: str) -> list[Image.Image]:
    """Os quadros de 64×64 de uma tira, espelhados quando a direção sai de outra."""
    nome = tag.replace("-", "")
    origem = ESPELHO.get(nome, nome)
    arq = QUADROS / f"{animacao}-{origem}.png"
    if not arq.exists():
        sys.exit(f"falta {arq.relative_to(AQUI)}: rode reducao.py")
    img = Image.open(arq).convert("RGBA")
    quadros = [img.crop((i * QUADRO, 0, (i + 1) * QUADRO, QUADRO)) for i in range(img.width // QUADRO)]
    return [ImageOps.mirror(q) for q in quadros] if origem != nome else quadros


def tags() -> list[tuple[str, int, list[Image.Image]]]:
    """(nome da tag, ms, quadros), na ordem da folha."""
    rot = []
    for tag in TAGS:
        nome = tag.replace("-", "")
        origem = ESPELHO.get(nome, nome)
        q = Image.open(AQUI / "saida" / "rotations" / f"{origem}.png").convert("RGBA")
        rot.append(ImageOps.mirror(q) if origem != nome else q)
    out = [("rotacao", 200, rot)]
    provisorias = set()
    for animacao, qt, ms in ANIMACOES:
        for tag in TAGS:
            if falta(animacao):
                # Folha parcial: a animação que ainda não foi gerada repete o `parado` da direção.
                parado = tira("parado", tag)
                out.append((f"{animacao}-{tag}", ms, [parado[i % len(parado)] for i in range(qt)]))
                provisorias.add(animacao)
                continue
            fonte = UMA_DIRECAO.get(animacao, {}).get(tag, tag)
            propria = tira(animacao, fonte)
            seq = [tira(i[0], fonte)[i[1]] if isinstance(i, tuple) else propria[i]
                   for i in SEQUENCIA.get(animacao, range(len(propria)))]
            if len(seq) != qt:
                sys.exit(f"{animacao}-{tag}: esperado {qt} quadros; veio {len(seq)}")
            out.append((f"{animacao}-{tag}", ms, seq))
    if provisorias:
        print("provisórias (repetem o parado):", ", ".join(sorted(provisorias)))
    return out


def main() -> None:
    sys.stdout.reconfigure(encoding="utf-8")
    lista = tags()
    with Aseprite() as a, tempfile.TemporaryDirectory() as t:
        tmp = pathlib.Path(t)
        r = a("create_canvas", width=QUADRO, height=QUADRO, color_mode="rgb")
        SAIDA.parent.mkdir(exist_ok=True)
        s = str(SAIDA)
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
                print(f"quadro {i}/{total}", end="\r", flush=True)
        print()
        # As tags vêm depois de todos os quadros: uma tag que termina no último quadro cresce a cada add_frame.
        inicio = 1
        for nome, _, quadros in lista:
            a("create_tag", sprite_path=s, tag_name=nome, from_frame=inicio, to_frame=inicio + len(quadros) - 1,
              direction="forward")
            inicio += len(quadros)
    print(f"gerado: {SAIDA.relative_to(AQUI)} ({total} quadros, {len(lista)} tags)")


if __name__ == "__main__":
    main()
