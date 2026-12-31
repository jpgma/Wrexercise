"""Folha de avatar do Marcos em 8 direções (ver ../boneco/folha.py).

Uso: python build.py   (exige Pillow)
Gera saida/marcos.png (RGBA), saida/marcos-importar.png (PNG indexado, o arquivo para importar),
saida/marcos.json e preview/folha-<animacao>.gif.
"""

import personagem  # noqa: F401  (configura o boneco)
from folha import build

if __name__ == "__main__":
    build()
