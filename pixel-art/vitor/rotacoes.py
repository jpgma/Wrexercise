"""Rotações do avatar do Vitor em 8 direções, a partir de fonte/base.png (ChatGPT, 1536×1024,
4 colunas × 2 linhas sobre magenta, na ordem de DIRECOES).

Reduz as 8 figuras com a mesma escala para ALTURA px e grava:
- saida/rotations/<direcao>.png: quadro de 64×64, pés na linha 45, centrado (e o .json com o
  lugar do recorte da fonte no quadro, para o montar_hd.py);
- saida/referencia/<direcao>.png: a mesma pose num recorte de 48×64 ampliado 8× sobre magenta,
  a imagem que vai anexada no ChatGPT para gerar cada animação (prompts/chatgpt.json);
- preview/rotacao-6x.png: as 8 direções e o base masculino embaixo, para comparar o tamanho.

Uso: python rotacoes.py   (exige Pillow)
"""

from __future__ import annotations

import json
import pathlib

from PIL import Image

from comum import ALTURA, CELULA, CENTRO_X, OX, OY, PE_Y, QUADRO, Paleta, desenhar, limpar, mascara, reduzir

AQUI = pathlib.Path(__file__).resolve().parent
DIRECOES = ["south", "southeast", "east", "northeast", "north", "northwest", "west", "southwest"]
MAGENTA = (255, 0, 255, 255)


def main() -> None:
    img = Image.open(AQUI / "fonte" / "base.png").convert("RGB")
    px = img.load()
    cw, ch = img.width // 4, img.height // 2
    cor = Paleta(px, img.width, img.height)

    celulas = []
    for i in range(8):
        x0, y0 = (i % 4) * cw, (i // 4) * ch
        m = mascara(px, x0, y0, cw, ch, 200)
        xs = [x for x, _ in m]
        ys = [y for _, y in m]
        celulas.append((x0, y0, m, min(xs), min(ys), max(xs) + 1, max(ys) + 1))
    escala = max(c[6] - c[4] for c in celulas) / ALTURA
    print(f"escala: {escala:.2f} px da fonte por pixel")

    (AQUI / "saida" / "rotations").mkdir(parents=True, exist_ok=True)
    (AQUI / "saida" / "referencia").mkdir(parents=True, exist_ok=True)
    (AQUI / "preview").mkdir(exist_ok=True)
    faixa = Image.new("RGBA", (CELULA * 8, CELULA), (0, 0, 0, 0))
    for i, (nome, (x0, y0, m, xmin, ymin, xmax, ymax)) in enumerate(zip(DIRECOES, celulas)):
        tw = round((xmax - xmin) / escala)
        th = round((ymax - ymin) / escala)
        bx = (xmin + xmax) / 2 - tw * escala / 2
        by = ymax - th * escala
        grade = limpar(reduzir(px, x0, y0, m, bx, by, tw, th, escala, cor), cor.isoladas_ok)
        q = Image.new("RGBA", (QUADRO, QUADRO), (0, 0, 0, 0))
        ox, oy = round(CENTRO_X - tw / 2 + 0.01), PE_Y + 1 - th
        desenhar(q, grade, ox, oy)
        q.save(AQUI / "saida" / "rotations" / f"{nome}.png")
        (AQUI / "saida" / "rotations" / f"{nome}.json").write_text(json.dumps({
            "fonte": "fonte/base.png", "escala": escala, "area_min": 200,
            "cores": cor.cores, "calibrada": cor.calibrada,
            "quadros": [{"celula": [x0, y0, cw, ch], "origem": [bx, by], "caixa": [xmin, ymin, xmax, ymax],
                         "pos": [ox, oy]}]}), encoding="utf-8")
        faixa.paste(q.crop((OX, OY, OX + CELULA, OY + CELULA)), (i * CELULA, 0))
        ref = Image.new("RGBA", (CELULA, QUADRO), MAGENTA)
        ref.alpha_composite(q.crop((OX, 0, OX + CELULA, QUADRO)))
        ref.resize((CELULA * 8, QUADRO * 8), Image.NEAREST).convert("RGB").save(
            AQUI / "saida" / "referencia" / f"{nome}.png")
        print(f"{nome:10s} {tw}×{th} px, caixa {q.getbbox()}")

    linhas = [faixa]
    base = AQUI.parent.parent / "Wrexercise/webapp/public/avatar-base-masculino.png"
    if base.exists():
        linhas.append(Image.open(base).convert("RGBA").crop((0, 0, CELULA * 8, CELULA)))
    p = Image.new("RGBA", (CELULA * 8, CELULA * len(linhas)), (0x22, 0x26, 0x33, 255))
    for k, linha in enumerate(linhas):
        p.alpha_composite(linha, (0, k * CELULA))
    p.resize((p.width * 6, p.height * 6), Image.NEAREST).save(AQUI / "preview" / "rotacao-6x.png")


if __name__ == "__main__":
    main()
