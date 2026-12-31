"""O Marcos no boneco (../boneco/boneco.py): cores, rotações aprovadas e medidas do corpo.

Uso: python personagem.py [animacao ...]   (prévias: preview/boneco-4x.png e preview/anim-*)
"""

from __future__ import annotations

import pathlib

from opcoes import OPCOES, PELE
from rotacoes import grades

import boneco

AQUI = pathlib.Path(__file__).resolve().parent


def manga(lado: str, d: float, total: float) -> str:
    """Manga curta, e o relógio no pulso esquerdo."""
    if d < 2.1:
        return "T"
    if lado == "E" and total - 1.7 <= d < total - 0.6:
        return "W"
    return "s"


boneco.configurar(
    pasta=AQUI, nome="marcos", cores=PELE | OPCOES[3][2], grades=grades,
    cabeca={"south": (17, 12.0), "southeast": (16, 12.0), "east": (16, 12.0), "northeast": (16, 12.0),
            "north": (17, 12.0)},
    familia={"T": "T", "t": "T", "P": "P", "p": "P", "E": "T", "e": "T", "y": "T"},
    corpo={
        "ombro": 6.5, "braco": 1.5, "manga": manga, "tatuagem": "x",
        "perna": [2.4, 2.0, 1.5], "barra": 0.45, "calca": lambda d, total: "P" if d < 3.0 else "p" if d < 4.0 else "s",
        "quadril": (5.9, 3.4), "tronco": [(0.0, 1.0, 4.5, 3.2, "T")],
        "estampa": ["wwwwww", "EEyyEE", "EyeeEE", "EeeeEE", "EEeeeE"], "fivela": None,
        "pescoco_meio": True, "cabelo": "",
    },
)

if __name__ == "__main__":
    from folha import previas

    previas()
