"""Move as folhas baixadas do ChatGPT (Downloads/gui-<animacao>-<direcao>.png) para fonte/chatgpt/,
reduz e junta as prévias das 5 direções de cada animação em preview/_<animacao>.png.

Uso: python conferir.py animacao [animacao ...]
"""

from __future__ import annotations

import pathlib
import shutil
import sys

from PIL import Image

import reducao

AQUI = pathlib.Path(__file__).resolve().parent
DOWNLOADS = pathlib.Path.home() / "Downloads"
DIRECOES = ["south", "southeast", "east", "northeast", "north"]


def main() -> None:
    destino = AQUI / "fonte" / "chatgpt"
    destino.mkdir(parents=True, exist_ok=True)
    for arq in DOWNLOADS.glob("gui-*.png"):
        shutil.move(arq, destino / arq.name.removeprefix("gui-"))
    for animacao in sys.argv[1:]:
        prevs = []
        for d in DIRECOES:
            f = destino / f"{animacao}-{d}.png"
            if f.exists():
                reducao.processar(f)
                prevs.append(Image.open(AQUI / "preview" / f"{animacao}-{d}-6x.png"))
        if not prevs:
            continue
        # Metade do tamanho da prévia (3×), para caber na conferência.
        prevs = [p.resize((p.width // 2, p.height // 2), Image.NEAREST) for p in prevs]
        o = Image.new("RGBA", (max(p.width for p in prevs), sum(p.height for p in prevs)))
        y = 0
        for p in prevs:
            o.paste(p, (0, y))
            y += p.height
        o.save(AQUI / "preview" / f"_{animacao}.png")


if __name__ == "__main__":
    main()
