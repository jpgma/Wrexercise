"""Quadros de animação do avatar do Lula a partir das folhas geradas no ChatGPT.

Cada folha fica em fonte/chatgpt/<animacao>-<direcao>.png: uma grade de quadros sobre magenta,
gerada com prompts/chatgpt.json (o prompt da animação mais a nota da direção, quando há) e a
referência saida/referencia/<direcao>.png. Como o pixel-art/base-masculino/gemini.py: a escala sai do quadro de calibração (a pose parada), as
pernas ficam no lugar das do quadro de calibração e os pulos continuam.

Uso: python reducao.py [arquivo ...]   (sem argumentos: todas as folhas de fonte/chatgpt/)
Gera saida/quadros/<animacao>-<direcao>.png (64×64 por quadro, lado a lado),
saida/quadros/<animacao>-<direcao>.json (onde cada recorte da folha foi parar no quadro de 64, para o
montar_hd.py) e preview/<animacao>-<direcao>-6x.png (a pose parada e os quadros).
"""

from __future__ import annotations

import json
import pathlib
import sys

from PIL import Image

from comum import CELULA, CENTRO_X, OX, OY, PE_Y, QUADRO, Paleta, desenhar, limpar, mascara, reduzir

AQUI = pathlib.Path(__file__).resolve().parent
FONTE = AQUI / "fonte" / "chatgpt"
SAIDA = AQUI / "saida" / "quadros"

# Células de cada folha gerada (os prompts de prompts/chatgpt.json).
QUADROS = {
    "parado": 4, "andar": 8, "correr": 8, "treinando": 6, "alongar": 4, "olhar": 4,
    "arremessar": 6, "receber": 6, "aceitar": 4, "recusar": 3, "provocar": 4, "comemorar": 8,
    "dormindo": 4, "adormecer": 8, "acordar": 6, "levantar": 8,
    "musculacao": 8, "ciclismo": 8, "natacao": 8, "yoga": 6, "calistenia": 6, "barra": 8,
    "volei": 8, "manchete": 6, "futebol": 9, "chutar": 8, "luta": 8, "largada": 8,
}
EXTRAS = {
    "musculacao": ["#2ec4a0", "#1d8a72"],
    "ciclismo": ["#2ec4a0", "#1d8a72", "#5f6783"],
    "natacao": ["#4aa8ff", "#2f7fd6", "#a58cf4", "#4b35a6"],
    "volei": ["#ffd34e", "#4aa8ff"],
}
NO_CHAO = {"dormindo": range(4), "adormecer": range(8), "acordar": (0, 1, 3, 4, 5), "levantar": range(8)}
CALIBRACAO = {"levantar": 7}
# Quadros pendurados e a linha das mãos no quadro de 64: a barra da praça fica 34 px acima do chão
# (docs/avatar-formato.md §6), e o chão é a linha 45.
MAOS = {"barra": (range(1, 7), PE_Y - 34)}
GRADES = {3: (3, 1), 4: (2, 2), 6: (3, 2), 8: (4, 2), 9: (3, 3)}

MANCHA = 0.5
PERNAS = 8
AJUSTE = 3


def processar(arq: pathlib.Path) -> None:
    animacao, _, direcao = arq.stem.partition("-")
    ref_arq = AQUI / "saida" / "rotations" / f"{direcao}.png"
    if animacao not in QUADROS or not ref_arq.exists():
        raise SystemExit(f"{arq.name}: o nome deve ser <animacao>-<direcao>.png")
    n = QUADROS[animacao]
    cols, linhas = GRADES[n]
    ref = Image.open(ref_arq).convert("RGBA")
    caixa_ref = ref.getbbox()
    alt_ref = caixa_ref[3] - caixa_ref[1]

    img = Image.open(arq).convert("RGB")
    px = img.load()
    cw, ch = img.width // cols, img.height // linhas
    cor = Paleta(px, img.width, img.height, EXTRAS.get(animacao, ()))

    area_min = (img.height / linhas / alt_ref / 2) ** 2 * MANCHA
    celulas = []
    for i in range(n):
        x0, y0 = (i % cols) * cw, (i // cols) * ch
        m = mascara(px, x0, y0, cw, ch, area_min)
        if not m:
            raise SystemExit(f"{arq.name}: quadro {i + 1} vazio")
        xs = [x for x, _ in m]
        ys = [y for _, y in m]
        celulas.append((x0, y0, m, min(xs), min(ys), max(xs) + 1, max(ys) + 1))
    k = CALIBRACAO.get(animacao, 0)
    _, _, _, x1min, y1min, x1max, y1max = celulas[k]
    escala = (y1max - y1min) / alt_ref

    def centro_pernas(m, ymax) -> float:
        xs = [x for x, y in m if y >= ymax - PERNAS * escala]
        return (min(xs) + max(xs) + 1) / 2

    tira = Image.new("RGBA", (QUADRO * n, QUADRO), (0, 0, 0, 0))
    largura1 = round((x1max - x1min) / escala)
    ox1 = round(CENTRO_X - largura1 / 2 + 0.01)
    pernas1 = ox1 + (centro_pernas(celulas[k][2], y1max) - x1min) / escala
    chao1 = set()
    colocacao: dict[int, dict] = {}
    for i in sorted(range(n), key=lambda i: i != k):
        x0, y0, m, xmin, ymin, xmax, ymax = celulas[i]
        tw = round((xmax - xmin) / escala)
        th = round((ymax - ymin) / escala)
        grade = limpar(reduzir(px, x0, y0, m, xmin, ymin, tw, th, escala, cor), cor.isoladas_ok)
        dy = 0 if i in NO_CHAO.get(animacao, ()) else round((ymax - y1max) / escala)
        quadros_maos, linha_maos = MAOS.get(animacao, ((), 0))
        if i in quadros_maos:
            # Pendurado: as mãos (o alto das colunas das pontas) ficam na linha da barra.
            xs = [tx for tx, _ in grade]
            pontas = [ty for tx, ty in grade if tx <= min(xs) + 2 or tx >= max(xs) - 2]
            dy = linha_maos - min(pontas) - (PE_Y + 1 - th)
        ox = round(pernas1 - (centro_pernas(m, ymax) - xmin) / escala)
        chao = {(ox + tx, th - ty) for tx, ty in grade if ty >= th - 2}
        if i == k:
            chao1 = chao
        elif dy == 0:
            ox += max(range(-AJUSTE, AJUSTE + 1),
                      key=lambda s: (len({(x + s, y) for x, y in chao} & chao1), -abs(s)))
        q = Image.new("RGBA", (QUADRO, QUADRO), (0, 0, 0, 0))
        oy = PE_Y + 1 - th + dy
        # Um objeto alto (bola no alto, braços esticados) pode passar da borda do quadro: corta.
        grade = {(tx, ty): c for (tx, ty), c in grade.items()
                 if 0 <= ox + tx < QUADRO and 0 <= oy + ty < QUADRO}
        desenhar(q, grade, ox, oy)
        if i in NO_CHAO.get(animacao, ()):
            sobe = q.getbbox()[3] - (PE_Y + 1)
            q = q.transform(q.size, Image.AFFINE, (1, 0, 0, 0, 1, sobe))
            oy -= sobe
        colocacao[i] = {"celula": [x0, y0, cw, ch], "origem": [xmin, ymin], "caixa": [xmin, ymin, xmax, ymax],
                        "pos": [ox, oy]}
        tira.paste(q, (i * QUADRO, 0))

    SAIDA.mkdir(parents=True, exist_ok=True)
    tira.save(SAIDA / f"{animacao}-{direcao}.png")
    (SAIDA / f"{animacao}-{direcao}.json").write_text(json.dumps({
        "fonte": f"fonte/chatgpt/{arq.name}", "escala": escala, "area_min": area_min,
        "cores": cor.cores, "calibrada": cor.calibrada,
        "quadros": [colocacao[i] for i in range(n)]}), encoding="utf-8")
    p = Image.new("RGBA", (CELULA * (n + 1), CELULA), (0x22, 0x26, 0x33, 255))
    p.alpha_composite(ref.crop((OX, OY, OX + CELULA, OY + CELULA)), (0, 0))
    for i in range(n):
        p.alpha_composite(tira.crop((i * QUADRO + OX, OY, i * QUADRO + OX + CELULA, OY + CELULA)), ((i + 1) * CELULA, 0))
    (AQUI / "preview").mkdir(exist_ok=True)
    p.resize((p.width * 6, p.height * 6), Image.NEAREST).save(AQUI / "preview" / f"{animacao}-{direcao}-6x.png")
    print(f"{arq.name}: escala {escala:.2f}")


def main() -> None:
    arquivos = [pathlib.Path(a) for a in sys.argv[1:]] or sorted(FONTE.glob("*.png"))
    for arq in arquivos:
        processar(arq)


if __name__ == "__main__":
    main()
