"""Prévia, na escala do Jogo, das opções de design do avatar do Vitor (rotações 4×2 sobre magenta,
geradas no ChatGPT; ver RETOMAR.md).

Reduz as 8 figuras de cada imagem para ALTURA px com a mesma escala: as cores da figura viram uma
paleta de 20 tons, cada bloco fica com a cor da maioria do miolo e o contorno escuro tem
prioridade. É só para comparar as opções; a redução de verdade é a do rotacoes.py.

Uso: python previa.py saida.png opcoes/opcao-1-refino.png [...]   (uma linha por imagem; exige Pillow)
"""

from __future__ import annotations

import sys
from collections import Counter

from PIL import Image

ALTURA = 33
CELULA = 40
MAGENTA = (255, 0, 255)
ESCURO = 90  # soma de R+G+B abaixo da qual a cor conta como contorno


def magenta(p) -> bool:
    r, g, b = p[:3]
    return b > 60 and r > 60 and g < 0.45 * min(r, b) and abs(r - b) < 70


def figuras(arq: str) -> list[Image.Image]:
    img = Image.open(arq).convert("RGB")
    orig = img.load()
    amostra = [orig[x, y] for y in range(0, img.height, 3) for x in range(0, img.width, 3)
               if not magenta(orig[x, y])]
    tira = Image.new("RGB", (len(amostra), 1))
    tira.putdata(amostra)
    paleta = tira.quantize(20, method=Image.Quantize.MEDIANCUT)
    img = img.quantize(palette=paleta, dither=Image.Dither.NONE).convert("RGB")
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            if magenta(orig[x, y]):
                px[x, y] = MAGENTA

    cw, ch = img.width // 4, img.height // 2
    caixas = []
    for i in range(8):
        x0, y0 = (i % 4) * cw, (i // 4) * ch
        pts = [(x, y) for y in range(y0, y0 + ch, 2) for x in range(x0, x0 + cw, 2) if px[x, y] != MAGENTA]
        xs, ys = [x for x, _ in pts], [y for _, y in pts]
        caixas.append((min(xs), min(ys), max(xs) + 2, max(ys) + 2))
    escala = max(b[3] - b[1] for b in caixas) / ALTURA
    print(f"{arq}: escala {escala:.1f}")

    saida = []
    for xmin, ymin, xmax, ymax in caixas:
        tw, th = round((xmax - xmin) / escala), round((ymax - ymin) / escala)
        bx, by = (xmin + xmax) / 2 - tw * escala / 2, ymax - th * escala
        q = Image.new("RGBA", (CELULA, CELULA), (0, 0, 0, 0))
        for ty in range(th):
            for tx in range(tw):
                votos = Counter(
                    px[int(bx + (tx + 0.2 + 0.15 * sx) * escala), int(by + (ty + 0.2 + 0.15 * sy) * escala)]
                    for sy in range(5) for sx in range(5)
                )
                cor, n = votos.most_common(1)[0]
                escuras = [c for c in votos if c != MAGENTA and sum(c) < ESCURO]
                if escuras and votos[escuras[0]] >= 7:
                    cor, n = escuras[0], 25
                if cor != MAGENTA and n >= 9:
                    q.putpixel((round(CELULA / 2 - tw / 2) + tx, CELULA - 2 - th + ty), cor + (255,))
        saida.append(q)
    return saida


def main() -> None:
    linhas = [figuras(a) for a in sys.argv[2:]]
    p = Image.new("RGBA", (CELULA * 8, CELULA * len(linhas)), (0x22, 0x26, 0x33, 255))
    for k, linha in enumerate(linhas):
        for i, q in enumerate(linha):
            p.alpha_composite(q, (i * CELULA, k * CELULA))
    p.resize((p.width * 5, p.height * 5), Image.NEAREST).save(sys.argv[1])


if __name__ == "__main__":
    main()
