"""Arte do avatar do Marcos ampliada 8×, em saida/hd/<animacao>.aseprite (ver ../boneco/folha.py).

Uso: python montar_hd.py [animacao ...]   (sem argumentos: todas; exige Pillow e o pixel-plugin)
"""

import personagem  # noqa: F401  (configura o boneco)
from folha import montar_hd

if __name__ == "__main__":
    montar_hd()
