"""Folha de avatar do Marcos em 8 direções, no formato de docs/avatar-formato.md §6 (432 × 10 800 px).

A fonte da verdade são os scripts: a linha `rotacao` vem das grades aprovadas (rotacoes.py) e as
28 animações, do boneco (boneco.py, animacoes.py), já nas 8 direções, sem espelho. A folha não
entra no bundle: é para importar em /perfil/avatar.

Uso: python build.py   (exige Pillow)
Gera saida/marcos.png (RGBA), saida/marcos-importar.png (PNG indexado, o arquivo para importar),
saida/marcos.json e preview/folha-<animacao>.gif.
"""

from __future__ import annotations

import hashlib
import json
import pathlib
import sys

from PIL import Image

from animacoes import ANIMACOES, quadros
from boneco import CELULA as N, CORES, DIRECOES as NOMES
from opcoes import desenhar as grade
from rotacoes import grades

AQUI = pathlib.Path(__file__).resolve().parent
DIRECOES = ["sul", "sudeste", "leste", "nordeste", "norte", "noroeste", "oeste", "sudoeste"]
COLUNAS, LINHAS = 9, 1 + 8 * len(ANIMACOES)


def main() -> None:
    sys.stdout.reconfigure(encoding="utf-8")
    g = grades()
    linhas = [[grade(g[d], CORES) for d in NOMES]]
    meta = {"celula": N, "ancora": {"x": N // 2, "y": linhas[0][0].getbbox()[3] - 1}, "direcoes": DIRECOES,
            "animacoes": {"rotacao": {"linha": 0, "quadros": 1, "ms": None}}}
    for nome, qt, ms in ANIMACOES:
        meta["animacoes"][nome] = {"linha": len(linhas), "quadros": qt, "ms": ms}
        for d, linha in enumerate(quadros(nome)):
            for k, q in enumerate(linha):
                caixa = q.getbbox()
                if caixa and (caixa[0] == 0 or caixa[1] == 0 or caixa[2] == N or caixa[3] == N):
                    print(f"aviso: {nome} {DIRECOES[d]} quadro {k + 1}: o desenho encosta na borda da célula")
            linhas.append(list(linha))

    folha = Image.new("RGBA", (COLUNAS * N, LINHAS * N), (0, 0, 0, 0))
    for j, linha in enumerate(linhas):
        for i, q in enumerate(linha):
            folha.paste(q, (i * N, j * N))
    if any(0 < p[3] < 255 for p in folha.get_flattened_data()):
        sys.exit("pixel semitransparente na folha")
    saida = AQUI / "saida"
    saida.mkdir(exist_ok=True)
    folha.save(saida / "marcos.png", optimize=True)

    cores = sorted({p for p in folha.get_flattened_data() if p[3]})
    indice = {c: i + 1 for i, c in enumerate(cores)}
    ind = Image.new("P", folha.size, 0)
    ind.putpalette([0, 0, 0] + [v for c in cores for v in c[:3]])
    ind.putdata([indice[p] if p[3] else 0 for p in folha.get_flattened_data()])
    importar = saida / "marcos-importar.png"
    ind.save(importar, optimize=True, transparency=0)
    if Image.open(importar).convert("RGBA").tobytes() != folha.tobytes():
        sys.exit("a versão indexada difere da folha")
    kb = importar.stat().st_size / 1024
    if kb > 1000:
        sys.exit(f"{importar.name}: {kb:.0f} KB, acima do limite de 1000 KB")

    meta = {"largura": folha.width, "altura": folha.height, **meta,
            "sha256": hashlib.sha256(folha.tobytes()).hexdigest()}
    (saida / "marcos.json").write_text(json.dumps(meta, ensure_ascii=False, indent=2) + "\n", encoding="utf-8",
                                       newline="\n")

    prev = AQUI / "preview"
    prev.mkdir(exist_ok=True)
    fundo = (0x2B, 0x30, 0x42, 255)
    folha.crop((12, 10, 36, 34)).resize((24 * 8, 24 * 8), Image.NEAREST).save(prev / "retrato.png")
    for nome, info in meta["animacoes"].items():
        if nome == "rotacao":
            continue
        telas = []
        for i in range(info["quadros"]):
            tela = Image.new("RGBA", (8 * N, N), fundo)
            for k in range(8):
                tela.alpha_composite(linhas[info["linha"] + k][i], (k * N, 0))
            telas.append(tela.resize((tela.width * 3, tela.height * 3), Image.NEAREST))
        telas[0].save(prev / f"folha-{nome}.gif", save_all=True, append_images=telas[1:], duration=info["ms"], loop=0,
                      disposal=2)
    print(f"{importar.relative_to(AQUI).as_posix()}: {folha.width}×{folha.height}, {kb:.1f} KB, {len(cores)} cores; "
          f"âncora {meta['ancora']}")


if __name__ == "__main__":
    main()
