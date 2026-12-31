"""Grades de letras dos avatares desenhados à mão: uma letra por material, 24 colunas, no tamanho do Jogo."""

from __future__ import annotations

import io
import pathlib
import subprocess

from PIL import Image

AQUI = pathlib.Path(__file__).resolve().parent
CELULA, LARGURA, OX, OY = 48, 24, 12, 12  # a grade de 24 colunas fica em (12, 12) na célula
FUNDO = (0x22, 0x26, 0x33, 255)


def por(grade: list[str], linha: int, coluna: int, texto: str) -> None:
    grade[linha] = grade[linha][:coluna] + texto + grade[linha][coluna + len(texto):]


def desenhar(grade: list[str], cores: dict[str, str]) -> Image.Image:
    img = Image.new("RGBA", (CELULA, CELULA), (0, 0, 0, 0))
    for y, linha in enumerate(grade):
        if len(linha) != LARGURA:
            raise SystemExit(f"linha {y} com {len(linha)} colunas: {linha!r}")
        for x, letra in enumerate(linha):
            if letra != ".":
                c = cores[letra].lstrip("#")
                img.putpixel((OX + x, OY + y), (int(c[0:2], 16), int(c[2:4], 16), int(c[4:6], 16), 255))
    return img


def folha_base() -> Image.Image | None:
    """A folha do base masculino, para comparar o tamanho: a do disco ou, sem ela, a do último commit."""
    caminho = "Wrexercise/webapp/public/avatar-base-masculino.png"
    raiz = AQUI.parent.parent
    if (raiz / caminho).exists():
        return Image.open(raiz / caminho).convert("RGBA")
    git = subprocess.run(["git", "show", f"HEAD:{caminho}"], cwd=raiz, capture_output=True, check=False)
    return Image.open(io.BytesIO(git.stdout)).convert("RGBA") if git.returncode == 0 else None
