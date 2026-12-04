"""A pose sentada de `dormindo` como referência para `adormecer`, `acordar` e `levantar`.

Lê o 2º quadro de saida/quadros/dormindo-<direcao>.png, desce o assento até o chão do 1º quadro e
grava saida/referencia/dormindo-<direcao>.png (48×64 ampliado 8× sobre magenta), a segunda imagem
anexada no ChatGPT para essas três animações (como o tira.py do base masculino).

Uso: python sentado.py
"""

from __future__ import annotations

import pathlib

from PIL import Image

from comum import CELULA, OX, QUADRO

AQUI = pathlib.Path(__file__).resolve().parent
MAGENTA = (255, 0, 255, 255)


def main() -> None:
    for arq in sorted((AQUI / "saida" / "quadros").glob("dormindo-*.png")):
        direcao = arq.stem.partition("-")[2]
        t = Image.open(arq).convert("RGBA")
        chao = t.crop((0, 0, QUADRO, QUADRO)).getbbox()[3]
        sentado = t.crop((QUADRO, 0, 2 * QUADRO, QUADRO))
        q = Image.new("RGBA", (QUADRO, QUADRO), (0, 0, 0, 0))
        q.paste(sentado, (0, chao - sentado.getbbox()[3]))
        celula = Image.new("RGBA", (CELULA, QUADRO), MAGENTA)
        celula.alpha_composite(q.crop((OX, 0, OX + CELULA, QUADRO)))
        celula = celula.resize((CELULA * 8, QUADRO * 8), Image.NEAREST)
        celula.convert("RGB").save(AQUI / "saida" / "referencia" / f"dormindo-{direcao}.png")
        print(f"saida/referencia/dormindo-{direcao}.png")


if __name__ == "__main__":
    main()
