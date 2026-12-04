"""Redução das imagens geradas no ChatGPT para a escala do Jogo: o avatar do Lula.

Mesma ideia do pixel-art/base-masculino/gemini.py, com a paleta do Lula: cada célula da
imagem é separada do magenta, reduzida por blocos (maioria do miolo de cada bloco), levada para a
paleta calibrada pelos tons da imagem e redesenhada com o contorno de 1 px.
"""

from __future__ import annotations

from collections import Counter, deque

QUADRO = 64  # quadro de trabalho (como o do base masculino)
ALTURA = 33  # altura do personagem parado, com o contorno
PE_Y = 45  # linha dos pés no quadro de 64
CENTRO_X = 31.5
OX, OY, CELULA = 8, 1, 48  # recorte do quadro de 64 para a célula da folha

CONTORNO = (14, 7, 27)  # #0e071b
# Cores do personagem, tiradas de fonte/base.png e calibradas em cada imagem.
PALETA = {
    "escuro": "#1c1418",  # olhos, boca, sobrancelhas escuras
    "cabelo": "#ecd8c8",  # cabelo e barba brancos
    "cabelo_sombra": "#b89888",
    "cabelo_escuro": "#8c6464",  # sombra do cabelo na nuca e atrás das orelhas
    "boca": "#5c1014",
    "pele_sombra": "#e08858",
    "pele": "#f8a870",
    "nariz": "#f07868",  # nariz e bochechas rosados
    "camisa_luz": "#e84030",
    "camisa": "#d02818",
    "camisa_sombra": "#981810",
    "calca": "#304070",  # jeans
    "calca_sombra": "#1e2648",
    "sapato": "#a85828",
    "sapato_sombra": "#783018",
    "branco": "#f8f4ee",  # botões, dentes
}
MANCHA = 0.5  # componente com menos que esta fração de um bloco é mancha solta
MARGEM = 0.2  # fração do bloco ignorada em cada borda ao votar a cor
MANCHA_PX = 2  # grupo de até tantos pixels da mesma cor, cercado por outra, é mancha


def hex_rgb(h: str) -> tuple[int, int, int]:
    return int(h[1:3], 16), int(h[3:5], 16), int(h[5:7], 16)


def magenta(p) -> bool:
    r, g, b = p[:3]
    # O magenta puro e a franja dele misturada com o contorno (#4f0253, #83058a).
    return b > 60 and r > 60 and g < 0.45 * min(r, b) and abs(r - b) < 70


def calibrar(px, w, h, paleta, passo=4, rodadas=6, fixos=()) -> list[tuple]:
    """A paleta como a imagem a desenhou (k-médias partindo de cada cor da paleta). Os índices em
    `fixos` (o contorno) não se movem."""
    amostra = Counter(
        px[x, y] for y in range(0, h, passo) for x in range(0, w, passo) if not magenta(px[x, y])
    )
    centros = [tuple(map(float, c)) for c in paleta]
    for _ in range(rodadas):
        soma = [[0.0, 0.0, 0.0, 0] for _ in centros]
        for p, n in amostra.items():
            k = min(range(len(centros)), key=lambda k: sum((a - b) ** 2 for a, b in zip(p, centros[k])))
            s = soma[k]
            s[0] += p[0] * n
            s[1] += p[1] * n
            s[2] += p[2] * n
            s[3] += n
        centros = [
            c if i in fixos or not s[3] else tuple(v / s[3] for v in s[:3])
            for i, (c, s) in enumerate(zip(centros, soma))
        ]
    return centros


def mascara(px, x0, y0, w, h, area_min) -> set[tuple[int, int]]:
    """Pixels do personagem na célula, sem os componentes menores que area_min."""
    livre = {(x, y) for y in range(h) for x in range(w) if not magenta(px[x0 + x, y0 + y])}
    m: set[tuple[int, int]] = set()
    while livre:
        comp = [livre.pop()]
        fila = deque(comp)
        while fila:
            x, y = fila.popleft()
            for v in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                if v in livre:
                    livre.remove(v)
                    comp.append(v)
                    fila.append(v)
        if len(comp) >= area_min:
            m.update(comp)
    return m


def reduzir(px, x0, y0, m, bx, by, tw, th, escala, cor) -> dict[tuple[int, int], tuple]:
    """Cor de cada bloco pela maioria do miolo; vazio quando o bloco é mais magenta."""
    grade = {}
    borda = escala * MARGEM
    for ty in range(th):
        for tx in range(tw):
            votos, total = Counter(), 0
            for sy in range(round(by + ty * escala + borda), round(by + (ty + 1) * escala - borda)):
                for sx in range(round(bx + tx * escala + borda), round(bx + (tx + 1) * escala - borda)):
                    total += 1
                    if (sx, sy) in m:
                        votos[cor(px[x0 + sx, y0 + sy])] += 1
            if total and sum(votos.values()) >= total / 2:
                grade[(tx, ty)] = votos.most_common(1)[0][0]
    return grade


def limpar(grade: dict[tuple[int, int], tuple], isoladas_ok) -> dict[tuple[int, int], tuple]:
    """Troca cada grupo de até MANCHA_PX pixels da mesma cor pela cor que domina em volta dele,
    quando essa cor é ao menos 3/4 da volta."""
    g = dict(grade)
    visto: set[tuple[int, int]] = set()
    for inicio, c in grade.items():
        if inicio in visto or c in isoladas_ok:
            continue
        grupo, fila = {inicio}, deque([inicio])
        while fila and len(grupo) <= MANCHA_PX:
            x, y = fila.popleft()
            for v in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                if v not in grupo and grade.get(v) == c:
                    grupo.add(v)
                    fila.append(v)
        visto |= grupo
        if len(grupo) > MANCHA_PX:
            continue
        volta = Counter(
            grade.get(v)
            for x, y in grupo
            for v in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1))
            if v not in grupo
        )
        cor, n = volta.most_common(1)[0]
        if cor is not None and n * 4 >= 3 * sum(volta.values()):
            for p in grupo:
                g[p] = cor
    return g


class Paleta:
    """A paleta do personagem (mais as cores extras de objetos) calibrada numa imagem."""

    def __init__(self, px, w, h, extras=()):
        self.cores = [hex_rgb(c) for c in list(PALETA.values()) + list(extras)] + [CONTORNO]
        self.calibrada = calibrar(px, w, h, self.cores, fixos={len(self.cores) - 1})
        self.cache: dict[tuple, tuple] = {}

    def __call__(self, p):
        if p not in self.cache:
            k = min(range(len(self.cores)), key=lambda k: sum((a - b) ** 2 for a, b in zip(p, self.calibrada[k])))
            self.cache[p] = self.cores[k]
        return self.cache[p]

    @property
    def isoladas_ok(self):
        return {CONTORNO, hex_rgb(PALETA["branco"])}


def desenhar(q, grade, ox, oy) -> None:
    """Pinta a grade no quadro, com o contorno de 1 px na borda da silhueta."""
    for (tx, ty), c in grade.items():
        borda = any(v not in grade for v in ((tx + 1, ty), (tx - 1, ty), (tx, ty + 1), (tx, ty - 1)))
        q.putpixel((ox + tx, oy + ty), (CONTORNO if borda else c) + (255,))
