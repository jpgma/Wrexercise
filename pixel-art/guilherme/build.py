"""Folha de avatar do Guilherme em 8 direções, no formato de docs/avatar-formato.md §6 (432 × 10 800 px).

A fonte da verdade é saida/guilherme.aseprite, montado por montar.py (quadros de 64×64, a tag
`rotacao` e uma tag por animação e direção, por exemplo andar-north-west). O build só lê esse
arquivo e nunca escreve nele. Cada quadro é recortado de 64×64 para a célula de 48×48 em (8, 1),
sem reamostrar, como no base masculino. A folha não entra no bundle: é para importar em
/perfil/avatar.

Uso: python build.py   (exige Pillow e o pixel-plugin configurado; ver docs/avatar-kit.md §6)
Gera saida/guilherme.png (RGBA), saida/guilherme-importar.png (PNG indexado, o arquivo para
importar), saida/guilherme.json e preview/folha-<animacao>.gif.
"""

from __future__ import annotations

import hashlib
import json
import pathlib
import sys
import tempfile

from PIL import Image

from comum import CELULA as N, OX, OY, QUADRO
from montar import ANIMACOES, SAIDA as FONTE, TAGS

AQUI = pathlib.Path(__file__).resolve().parent
sys.path.insert(0, str(AQUI.parent / "avatar-base"))
from aseprite_mcp import Aseprite  # noqa: E402

DIRECOES = ["sul", "sudeste", "leste", "nordeste", "norte", "noroeste", "oeste", "sudoeste"]
COLUNAS, LINHAS = 9, 1 + 8 * len(ANIMACOES)


def ler_tags() -> dict[str, list[Image.Image]]:
    """Os quadros de 64×64 de cada tag do .aseprite, e as durações em <tag>:ms."""
    with Aseprite() as a, tempfile.TemporaryDirectory() as t:
        png = pathlib.Path(t) / "folha.png"
        a("export_spritesheet", sprite_path=str(FONTE), output_path=str(png), layout="horizontal", padding=0,
          include_json=True)
        meta = json.loads(png.with_suffix(".json").read_text(encoding="utf-8"))
        tira = Image.open(png).convert("RGBA")
    quadros = meta["frames"] if isinstance(meta["frames"], list) else list(meta["frames"].values())
    duracoes = [q["duration"] for q in quadros]
    imagens = [tira.crop((i * QUADRO, 0, (i + 1) * QUADRO, QUADRO)) for i in range(tira.width // QUADRO)]
    tags = {}
    for tag in meta["meta"]["frameTags"]:
        tags[tag["name"]] = imagens[tag["from"]:tag["to"] + 1]
        tags[tag["name"] + ":ms"] = sorted(set(duracoes[tag["from"]:tag["to"] + 1]))
    return tags


def celula(q: Image.Image, onde: str) -> Image.Image:
    """Recorta o quadro de 64 para a célula de 48. O que passa do recorte é cortado, com aviso."""
    caixa = q.getbbox()
    if caixa and (caixa[0] < OX or caixa[1] < OY or caixa[2] > OX + N or caixa[3] > OY + N):
        print(f"aviso: {onde}: desenho em {caixa}, cortado no recorte de {N}×{N}")
    if any(0 < p[3] < 255 for p in q.get_flattened_data()):
        sys.exit(f"{onde}: pixel semitransparente")
    return q.crop((OX, OY, OX + N, OY + N))


def main() -> None:
    sys.stdout.reconfigure(encoding="utf-8")
    tags = ler_tags()
    if len(tags.get("rotacao", [])) != 8:
        sys.exit("a tag rotacao precisa de 8 quadros, um por direção")
    linhas = [[celula(q, f"rotacao {t}") for q, t in zip(tags["rotacao"], TAGS)]]
    meta = {"celula": N, "ancora": {"x": N // 2, "y": None}, "direcoes": DIRECOES,
            "animacoes": {"rotacao": {"linha": 0, "quadros": 1, "ms": None}}}
    for nome, qt, ms in ANIMACOES:
        meta["animacoes"][nome] = {"linha": len(linhas), "quadros": qt, "ms": ms}
        for tag in TAGS:
            chave = f"{nome}-{tag}"
            quadros = tags.get(chave)
            if quadros is None or len(quadros) != qt:
                sys.exit(f"tag {chave}: esperado {qt} quadros; veio {len(quadros or [])}")
            if tags[chave + ":ms"] != [ms]:
                sys.exit(f"tag {chave}: esperado {ms} ms por quadro; veio {tags[chave + ':ms']}")
            linhas.append([celula(q, f"{chave} quadro {k + 1}") for k, q in enumerate(quadros)])
    meta["ancora"]["y"] = linhas[0][0].getbbox()[3] - 1

    folha = Image.new("RGBA", (COLUNAS * N, LINHAS * N), (0, 0, 0, 0))
    for j, linha in enumerate(linhas):
        for i, q in enumerate(linha):
            folha.paste(q, (i * N, j * N))
    saida = AQUI / "saida"
    folha.save(saida / "guilherme.png", optimize=True)

    cores = sorted({p for p in folha.get_flattened_data() if p[3]})
    if len(cores) > 255:
        sys.exit(f"{len(cores)} cores: o PNG indexado aceita até 255 mais o transparente")
    indice = {c: i + 1 for i, c in enumerate(cores)}
    ind = Image.new("P", folha.size, 0)
    ind.putpalette([0, 0, 0] + [v for c in cores for v in c[:3]])
    ind.putdata([indice[p] if p[3] else 0 for p in folha.get_flattened_data()])
    importar = saida / "guilherme-importar.png"
    ind.save(importar, optimize=True, transparency=0)
    if Image.open(importar).convert("RGBA").tobytes() != folha.tobytes():
        sys.exit("a versão indexada difere da folha")
    kb = importar.stat().st_size / 1024
    if kb > 1000:
        sys.exit(f"{importar.name}: {kb:.0f} KB, acima do limite de 1000 KB")

    meta = {"largura": folha.width, "altura": folha.height, **meta,
            "sha256": hashlib.sha256(folha.tobytes()).hexdigest()}
    (saida / "guilherme.json").write_text(json.dumps(meta, ensure_ascii=False, indent=2) + "\n",
                                          encoding="utf-8", newline="\n")

    prev = AQUI / "preview"
    prev.mkdir(exist_ok=True)
    fundo = (0x2B, 0x30, 0x42, 255)
    folha.crop((12, 10, 36, 34)).resize((24 * 8, 24 * 8), Image.NEAREST).save(prev / "retrato.png")
    for nome, info in meta["animacoes"].items():
        if nome == "rotacao":
            continue
        quadros = []
        for i in range(info["quadros"]):
            tela = Image.new("RGBA", (8 * N, N), fundo)
            for k in range(8):
                tela.alpha_composite(linhas[info["linha"] + k][i], (k * N, 0))
            quadros.append(tela.resize((tela.width * 3, tela.height * 3), Image.NEAREST))
        quadros[0].save(prev / f"folha-{nome}.gif", save_all=True, append_images=quadros[1:],
                        duration=info["ms"], loop=0, disposal=2)
    print(f"{importar.relative_to(AQUI).as_posix()}: {folha.width}×{folha.height}, {kb:.1f} KB, "
          f"{len(cores)} cores; âncora {meta['ancora']}")


if __name__ == "__main__":
    main()
