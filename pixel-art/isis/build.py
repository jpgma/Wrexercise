"""Folha de avatar da Isis em 8 direções (ver ../boneco/folha.py).

Uso: python build.py   (exige Pillow)
Gera saida/isis.png (RGBA), saida/isis-importar.png (PNG indexado, o arquivo para importar),
saida/isis.json, preview/folha-<animacao>.gif e preview/animacoes-8x.gif (todas as animações, nas 8 direções).
"""

import personagem  # noqa: F401  (configura o boneco)
from folha import build

if __name__ == "__main__":
    build()
