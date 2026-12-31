"""Folha de avatar da Isis em 8 direções (ver ../boneco/folha.py).

Uso: python build.py   (exige Pillow)
Gera saida/isis.png (RGBA), saida/isis-importar.png (PNG indexado, o arquivo para importar),
saida/isis.json e preview/folha-<animacao>.gif.
"""

import personagem  # noqa: F401  (configura o boneco)
from folha import build

if __name__ == "__main__":
    build()
