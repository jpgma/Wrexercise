"""A Isis no boneco (../boneco/boneco.py): cores, rotações aprovadas e medidas do corpo.

Uso: python personagem.py [animacao ...]   (prévias: preview/boneco-4x.png e preview/anim-*)
"""

from __future__ import annotations

import pathlib

from opcoes import OPCOES, PELE
from rotacoes import grades

import boneco

AQUI = pathlib.Path(__file__).resolve().parent
CORES = PELE | OPCOES[0][2]

boneco.configurar(
    pasta=AQUI, nome="isis", cores=CORES | {"o": CORES["S"]}, grades=grades,
    # O cabelo desce além do pescoço: as mechas das linhas seguintes vão coladas com a cabeça.
    cabeca={"south": (18, 12.0), "southeast": (17, 12.0), "east": (17, 12.0), "northeast": (17, 12.0),
            "north": (18, 12.0)},
    familia={"T": "T", "t": "T", "P": "P", "p": "P"},
    corpo={
        "ombro": 5.6, "braco": 1.0, "manga": lambda lado, d, total: "m" if d < total - 1.2 else "s", "tatuagem": None,
        # pantalona: a perna vai larga até o tornozelo
        "perna": [2.5, 2.5, 2.6], "barra": 0.0, "calca": lambda d, total: "P" if d < total - 0.6 else "p",
        "quadril": (6.3, 3.4),
        # cintura fina, sombra sob o busto e busto
        "tronco": [(0.0, 0.42, 3.3, 2.8, "T"), (0.42, 0.56, 4.6, 3.3, "t"), (0.56, 1.0, 4.6, 3.3, "T")],
        "estampa": None, "fivela": "g", "pescoco_meio": False, "cabelo": "Hhq", "pegada": 9.6,
        "trocas": {"calistenia": "agachamento"},  # agachamento livre no lugar da flexão
    },
)

if __name__ == "__main__":
    from folha import previas

    previas()
