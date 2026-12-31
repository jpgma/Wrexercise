"""Boneco articulado dos avatares desenhados à mão: de uma pose em 3D sai um quadro de 48×48 em
qualquer das 8 direções.

O personagem chama configurar() antes de tudo (ver marcos/personagem.py). A cabeça é a das rotações
aprovadas, colada inteira; com cabelo comprido, as mechas abaixo do pescoço vão junto. O corpo é
desenhado por partes (pernas, quadril, tronco, braços), cada uma com o seu contorno, da mais
distante para a mais próxima de quem vê. Assim a mesma pose serve para as 8 direções, sem espelho.

Eixos do corpo, em pixels: X para a direita do personagem, Y para a frente, Z para cima; o chão é
Z = 0 e a origem fica entre os pés.
"""

from __future__ import annotations

import math
import pathlib
from functools import cache

from PIL import Image

CELULA = 48
CX, GY, K = 24.0, 44.0, 0.2  # centro, linha do chão e quanto a proximidade desce o ponto na tela
OBJETOS = {
    "c": "#ff684a", "C": "#d94f36",  # objetos coral (halteres, bicicleta)
    "a": "#4aa3e8", "A": "#8fd0ff",  # água
    "Y": "#ffd34e", "v": "#7957e8", "k": "#55585e", "K": "#8d8d9c",
}
CORES: dict[str, str] = {}
RGB: dict[str, tuple] = {}
DIRECOES = ["south", "southeast", "east", "northeast", "north", "northwest", "west", "southwest"]
FAMILIA: dict[str, str] = {}  # letras de roupa → peça; roupa sobre roupa não ganha contorno
SOMBRA = {"s": "d", "T": "t"}
CABECA: dict[str, tuple[int, float]] = {}  # linhas da grade que são cabeça e a coluna do pescoço, por direção
OLHOS = {  # (colunas, linhas) de cada olho e do branco ao lado, para fechar os olhos
    "south": [((7, 10), (11, 14)), ((14, 17), (11, 14))],
    "southeast": [((11, 14), (10, 13)), ((16, 19), (10, 13))],
    "east": [((15, 18), (10, 13))],
}
CORPO: dict = {}
PASTA: pathlib.Path | None = None  # a pasta do personagem
NOME = ""
_grades = None


def configurar(*, pasta, nome, cores, grades, cabeca, familia, corpo) -> None:
    """Liga o boneco a um personagem.

    cores: letra → cor; grades(): as 8 rotações aprovadas; cabeca: por direção desenhada, quantas
    linhas da grade são cabeça e a coluna do pescoço; familia: letras de roupa → peça.
    corpo: "ombro" (meia largura), "braco" (raio), "manga"(lado, d, total) → letra, "tatuagem" (letra
    ou None), "perna" (raios), "barra" (onde a perna acaba, de 0 no tornozelo a 1 no joelho),
    "calca"(d, total) → letra, "quadril" (largura, espessura), "tronco" (trechos: de, até, largura,
    espessura, letra), "estampa" (linhas ou None), "fivela" (letra ou None), "pescoco_meio" (na
    linha do pescoço só o meio é cabeça?), "cabelo" (letras do cabelo que desce além do pescoço), "pegada" (opcional: meia largura das mãos na
    barra, com o braço reto por fora do rosto), "trocas" (opcional: animação → função de animacoes.py que
    entra no lugar dela).
    """
    global PASTA, NOME, _grades
    PASTA, NOME, _grades = pathlib.Path(pasta), nome, grades
    CORES.clear()
    CORES.update(cores | OBJETOS)
    RGB.clear()
    RGB.update({m: tuple(int(c[i:i + 2], 16) for i in (1, 3, 5)) + (255,) for m, c in CORES.items()})
    FAMILIA.clear()
    FAMILIA.update(familia)
    CABECA.clear()
    CABECA.update(cabeca)
    CORPO.clear()
    CORPO.update(corpo)
    cabeca_.cache_clear()


@cache
def cabeca_(direcao: int, fechados: bool) -> tuple[dict[tuple[int, int], str], float]:
    """Os pixels da cabeça (com o contorno) e a coluna do pescoço, na grade de 24 colunas."""
    nome = DIRECOES[direcao % 8]
    espelho = {"northwest": "northeast", "west": "east", "southwest": "southeast"}.get(nome)
    fonte = espelho or nome
    linhas, ax = CABECA[fonte]
    inteira = _grades()[fonte]
    g = [list(linha) for linha in inteira[:linhas]]
    g += [[c if c in CORPO["cabelo"] else "." for c in linha] for linha in inteira[linhas:]]
    if CORPO["pescoco_meio"] and fonte in ("south", "north"):  # a linha do pescoço: só o meio é cabeça
        g[16] = [c if 7 <= x <= 16 else "." for x, c in enumerate(g[16])]
    if fechados:
        for (x0, x1), (y0, y1) in OLHOS.get(fonte, []):
            for y in range(y0, y1):
                for x in range(x0, x1):
                    if g[y][x] in "#w" and x < 19:
                        g[y][x] = "#" if y == y1 - 1 and g[y][x] == "#" else "s"
    px = {(x, y): c for y, linha in enumerate(g) for x, c in enumerate(linha) if c != "."}
    if espelho:
        px = {(23 - x, y): c for (x, y), c in px.items()}
        ax = 24 - ax
    return px, ax


class Vista:
    def __init__(self, direcao: int, giro: float = 0.0):
        a = math.radians(direcao * 45 + giro)
        self.s, self.c = math.sin(a), math.cos(a)

    def __call__(self, p, ref=None):
        """Ponto na tela e proximidade. Com `ref`, a descida pela proximidade é a do ponto ref (sólido rígido)."""
        x, y, z = p
        n = x * self.s + y * self.c
        m = n if ref is None else ref[0] * self.s + ref[1] * self.c
        return CX - x * self.c + y * self.s, GY - z + K * m, n


def _pix(v: float) -> int:
    return math.floor(v)


def capsula(pontos, raios, material):
    """Linha grossa (pincel quadrado) por pontos de tela; material(d) recebe a distância ao longo dela."""
    px: dict[tuple[int, int], tuple[float, str]] = {}
    d0 = 0.0
    for (a, b), (ra, rb) in zip(zip(pontos, pontos[1:]), zip(raios, raios[1:])):
        comprimento = math.hypot(b[0] - a[0], b[1] - a[1]) or 1e-6
        ux, uy = (b[0] - a[0]) / comprimento, (b[1] - a[1]) / comprimento
        passos = max(1, int(comprimento * 4))
        for i in range(passos + 1):
            t = i / passos
            x, y, r = a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, ra + (rb - ra) * t
            for j in range(math.ceil(y - r - 0.5), math.floor(y + r - 0.5) + 1):
                for k in range(math.ceil(x - r - 0.5), math.floor(x + r - 0.5) + 1):
                    perto = math.hypot(k + 0.5 - x, j + 0.5 - y)
                    if (k, j) not in px or perto < px[k, j][0]:
                        eixo = d0 + (k + 0.5 - a[0]) * ux + (j + 0.5 - a[1]) * uy
                        px[k, j] = (perto, material(eixo))
        d0 += comprimento
    return {p: m for p, (_, m) in px.items()}


def volume(vista, pontos3d, material):
    """Os pixels que contêm algum dos pontos 3D (amostras de um sólido)."""
    px = {}
    for p, ref in pontos3d:
        x, y, _ = vista(p, ref)
        px[_pix(x), _pix(y)] = material(p) if callable(material) else material
    return px


def cilindro(base, topo, ax, ay, passo=0.45):
    """Amostras de um cilindro elíptico entre dois pontos do eixo (largura em X, espessura em Y)."""
    pts = []
    n = max(1, int(math.dist(base, topo) / passo))
    for i in range(n + 1):
        t = i / n
        c = [base[k] + (topo[k] - base[k]) * t for k in range(3)]
        x = -ax
        while x <= ax + 1e-6:
            y = -ay
            while y <= ay + 1e-6:
                if (x / ax) ** 2 + (y / ay) ** 2 <= 1.0:
                    pts.append(((c[0] + x, c[1] + y, c[2]), c))
                y += passo
            x += passo
    return pts


def joelho(raiz, alvo, lado, polo):
    """Articulação do meio de um membro de dois ossos de comprimento `lado`, dobrando para `polo`."""
    d = math.dist(raiz, alvo)
    meio = [(raiz[k] + alvo[k]) / 2 for k in range(3)]
    h = math.sqrt(max(0.0, lado * lado - (d / 2) ** 2))
    if h < 0.05:
        return tuple(meio)
    eixo = [(alvo[k] - raiz[k]) / (d or 1e-6) for k in range(3)]
    dot = sum(polo[k] * eixo[k] for k in range(3))
    perp = [polo[k] - dot * eixo[k] for k in range(3)]
    norma = math.sqrt(sum(v * v for v in perp)) or 1e-6
    return tuple(meio[k] + perp[k] / norma * h for k in range(3))


PADRAO = {
    "pelve": (0.0, 0.0, 8.0),      # centro do quadril
    "alto": 8.0,                    # comprimento do tronco (a respiração tira 1)
    "tronco": (0.0, 0.0),           # inclinação do tronco: (para a frente, para a direita), em px no topo
    "maoD": (6.7, -0.6, 8.3), "maoE": (-6.7, -0.6, 8.3),
    "peD": (3.6, 0.0, 2.5), "peE": (-3.6, 0.0, 2.5),   # tornozelos
    "cabeca": (0.0, 0.0, 0.0),      # deslocamento da cabeça
    "olhar": 0,                     # giro da cabeça, em passos de 45° (positivo: para a direita dele)
    "olhos": False,                 # fechados?
    "giro": 0.0,                    # giro do corpo inteiro, em graus
    "poloD": (0.15, -1.0, 0.2), "poloE": (-0.15, -1.0, 0.2),  # para onde dobram os cotovelos
    "joD": (0.2, 1.0, 0.0), "joE": (-0.2, 1.0, 0.0),        # e os joelhos
    # "cotD" e "cotE": cotovelo em lugar fixo, quando o braço precisa contornar a cabeça (barra)
    "peGiro": 0.0,                  # os pés apontam para a frente; ou (dx, dy, dz) por pé em "ponta"
    "objetos": [],                  # ("halter" | "volei" | "futebol", ponto 3D) ou ("bicicleta",)
    "frente": False,                # braços desenhados na frente da cabeça
    "cabelo": (0.0, 0.0, 0.0),      # para onde as pontas do cabelo comprido vão (balanço), em px do corpo
    "agua": False,                  # natação: água na cintura, o que fica abaixo some
}


def pose(**mudancas) -> dict:
    p = dict(PADRAO)
    p.update(mudancas)
    return p


def _estampa(vista, topo, base, padrao):
    """A estampa no peito: retângulo na frente do tronco, 5 linhas de 6 letras."""
    px = {}
    for j in range(40):
        v = j / 39
        for i in range(48):
            u = i / 47
            t = 0.22 + v * 0.52
            c = [topo[k] + (base[k] - topo[k]) * t for k in range(3)]
            x, y, _ = vista((c[0] + (u - 0.5) * 5.9, c[1] + 3.4, c[2]), c)
            px[_pix(x), _pix(y)] = padrao[min(4, int(v * 5))][min(5, int((1 - u) * 6))]
    return px


def partes(p: dict, direcao: int):
    """As partes do corpo na pose p: (chave de ordem, pixels, sombra?)."""
    vista = Vista(direcao, p["giro"])
    pel = p["pelve"]
    fr, la = p["tronco"]
    alto = p["alto"]
    peito = (pel[0] + la, pel[1] + fr, pel[2] + math.sqrt(max(1.0, alto * alto - fr * fr - la * la)))
    eixo = [(peito[k] - pel[k]) / math.dist(peito, pel) for k in range(3)]
    lista = []

    def chave(pts, extra=0.0):
        vs = [vista(q) for q in pts]
        return sum(v[2] for v in vs) / len(vs) + 0.15 * sum(q[2] for q in pts) / len(pts) + extra

    # Lateral do corpo no espaço: X local, inclinado junto com o tronco.
    def ombro(sinal):
        return (peito[0] + sinal * CORPO["ombro"] - eixo[0] * 3.3, peito[1] - 1.0 - eixo[1] * 3.3, peito[2] - eixo[2] * 3.3)

    for lado, sinal in (("D", 1), ("E", -1)):
        quadril = (pel[0] + sinal * 3.3, pel[1], pel[2] - 1.0)
        tornozelo = p["pe" + lado]
        jo = joelho(quadril, tornozelo, 2.4, p["jo" + lado])
        canela = tuple(tornozelo[k] + (jo[k] - tornozelo[k]) * CORPO["barra"] for k in range(3))
        pts = [vista(quadril), vista(jo), vista(canela)]
        comprido = sum(math.dist(a[:2], b[:2]) for a, b in zip(pts, pts[1:]))
        perna = capsula([q[:2] for q in pts], CORPO["perna"], lambda d, t=comprido: CORPO["calca"](d, t))
        ponta = p.get("ponta" + lado, (0.0, 1.0, 0.0))
        tenis = []
        for i in range(9):
            for j in range(7):
                for z in (-0.9, -1.9):
                    f, l = -1.5 + i * 0.55, -1.5 + j * 0.5 + 0.4 * sinal
                    tenis.append(((tornozelo[0] + l * ponta[1] + f * ponta[0], tornozelo[1] + f * ponta[1] - l * ponta[0],
                                   tornozelo[2] + z + f * ponta[2]), tornozelo))
        sapato = volume(vista, tenis, lambda q, t=tornozelo: "o" if q[2] - t[2] < -1.5 else "S")
        sapato = {q: m for q, m in sapato.items() if m == "o" or (q[0], q[1] + 1) in sapato}
        k = chave([quadril, jo, tornozelo])
        longe = vista(tornozelo)[2] < -1.2
        lista.append((k, {q: SOMBRA.get(m, m) if longe else m for q, m in perna.items()} | sapato, False))

    lista.append((chave([pel]) + 0.3, volume(vista, cilindro((pel[0], pel[1], pel[2] - 1.7), (pel[0], pel[1], pel[2] - 0.2), *CORPO["quadril"]), "P"), False))
    embaixo = tuple(pel[k] + eixo[k] * 0.3 + (0.4 if k == 1 else 0) for k in range(3))
    emcima = tuple(peito[k] - eixo[k] * 0.2 + (0.4 if k == 1 else 0) for k in range(3))
    tronco = {}
    for de, ate, largura, espessura, letra in CORPO["tronco"]:
        tronco |= volume(vista, cilindro(tuple(embaixo[k] + (emcima[k] - embaixo[k]) * de for k in range(3)),
                                         tuple(embaixo[k] + (emcima[k] - embaixo[k]) * ate for k in range(3)),
                                         largura, espessura), letra)
    if CORPO["estampa"] and vista.c > 0.3:
        for q, m in _estampa(vista, peito, pel, CORPO["estampa"]).items():
            if q in tronco:
                tronco[q] = m
    if CORPO["fivela"] and vista.c > 0.3:
        for dx in (-0.5, 0.5):
            x, y, _ = vista((embaixo[0] + dx, embaixo[1] + 3.2, embaixo[2] - 0.8), embaixo)
            tronco[_pix(x), _pix(y)] = CORPO["fivela"]
    kt = chave([pel, peito]) + 0.6
    lista.append((kt, tronco, False))

    for lado, sinal in (("D", 1), ("E", -1)):
        om = ombro(sinal)
        mao = p["mao" + lado]
        cot = p.get("cot" + lado) or joelho(om, mao, 2.4, p["polo" + lado])
        pts = [vista(om), vista(cot), vista(mao)]
        total = sum(math.dist(a[:2], b[:2]) for a, b in zip(pts, pts[1:]))

        braco = capsula([q[:2] for q in pts], [CORPO["braco"]] * 3,
                        lambda d, lado=lado, total=total: CORPO["manga"](lado, d, total))
        if lado == "D" and CORPO["tatuagem"]:  # tatuagem: dois pixels no meio do antebraço
            for t in (0.25, 0.65):
                x, y = pts[1][0] + (pts[2][0] - pts[1][0]) * t, pts[1][1] + (pts[2][1] - pts[1][1]) * t
                if braco.get((_pix(x), _pix(y))) == "s":
                    braco[_pix(x), _pix(y)] = CORPO["tatuagem"]
        k = chave([om, cot, mao], 1.0)
        if p["frente"] and abs(vista.c) > 0.5:
            k = chave([peito], 3.5)  # braços erguidos por fora da cabeça, à frente dela (barra)
        elif mao[2] > peito[2] + 2.0 and mao[1] - peito[1] < 3.0:
            k = min(k, chave([peito], 2.5))  # braço erguido ao lado da cabeça: passa por trás dela
        lista.append((k, braco, k < kt - 1.2))

    for item in p["objetos"]:
        lista.append(_objeto(item, vista, chave))

    px, ax = cabeca_(direcao + p["olhar"], p["olhos"])
    pescoco = (peito[0] + p["cabeca"][0], peito[1] + p["cabeca"][1], peito[2] + p["cabeca"][2])
    x, y, _ = vista(pescoco)
    ox, oy = round(x - ax), round(y - 17 + 1.0)
    cab = {}
    if CORPO["cabelo"]:  # as mechas abaixo do pescoço balançam: cada linha desliza mais que a de cima
        nome = DIRECOES[(direcao + p["olhar"]) % 8]
        solto = CABECA[{"northwest": "northeast", "west": "east", "southwest": "southeast"}.get(nome, nome)][0]
        fundo = max(j for _, j in px)
        bx, by, bz = p["cabelo"]
        sx, sy = -bx * vista.c + by * vista.s, min(0.0, -bz)
    for (i, j), m in px.items():
        if CORPO["cabelo"] and j >= solto:
            t = (j - solto + 1) / max(1, fundo - solto + 1)
            i, j = i + round(sx * t), j + round(sy * t)
        if oy + j < GY or not CORPO["cabelo"]:  # a cabeça de cabelo comprido não atravessa o chão
            cab[ox + i, oy + j] = m
    lista.append((chave([pescoco], 3.0), cab, False))
    return lista, vista


def _disco(x, y, r):
    return [(i, j) for j in range(_pix(y - r), _pix(y + r) + 1) for i in range(_pix(x - r), _pix(x + r) + 1)
            if math.hypot(i + 0.5 - x, j + 0.5 - y) <= r]


def _objeto(item, vista, chave):
    nome = item[0]
    if nome == "halter":
        c = item[1]
        a, b = vista((c[0] - 1.8, c[1], c[2])), vista((c[0] + 1.8, c[1], c[2]))
        total = math.dist(a[:2], b[:2])
        px = capsula([a[:2], b[:2]], [1.0, 1.0], lambda d: "c" if d < 0.9 or d > total - 0.9 else "k")
        return chave([c], 1.4), px, False
    if nome in ("volei", "futebol"):
        x, y, _ = vista(item[1])
        px = {}
        for i, j in _disco(x, y, 2.3):
            if nome == "volei":
                px[i, j] = "a" if abs((i + 0.5 - x) + (j + 0.5 - y)) < 0.8 else "Y"
            else:
                px[i, j] = "k" if (i, j) == (_pix(x), _pix(y)) else "w"
        return chave([item[1]], 1.6), px, False
    if nome == "bicicleta":
        px = {}
        for cy in (-7.6, 7.6):  # rodas: pneu escuro, sem contorno próprio, e o cubo
            for r in (5.0, 4.2):
                for k in range(120):
                    a = math.radians(k * 3)
                    x, y, _ = vista((0.0, cy + r * math.cos(a), 5.2 + r * math.sin(a)), (0.0, 0.0, 0.0))
                    px[_pix(x), _pix(y)] = "#" if r == 5.0 else px.get((_pix(x), _pix(y)), "k")
        selim, pedal, guidao, frente = (0, -2.4, 11.6), (0, 1.0, 5.4), (0, 5.6, 12.6), (0, 7.6, 5.2)
        quadro = [((0, -7.6, 5.2), selim), (selim, pedal), (pedal, (0, -7.6, 5.2)), (selim, (0, 5.2, 11.0)),
                  (pedal, (0, 5.2, 11.0)), ((0, 5.2, 11.0), frente), ((0, 5.2, 11.0), (0, 5.6, 14.6)),
                  ((-3.4, 5.6, 14.6), (3.4, 5.6, 14.6)), ((0, -3.6, 12.4), (0, -1.2, 12.4))]
        for a, b in quadro:
            for k in range(41):
                q = tuple(a[i] + (b[i] - a[i]) * k / 40 for i in range(3))
                x, y, _ = vista(q, (0.0, 0.0, 0.0))
                px[_pix(x), _pix(y)] = "c"
        return chave([(0.0, 0.0, 4.0)], -0.2), px, False
    raise ValueError(nome)


def desenhar(p: dict, direcao: int) -> Image.Image:
    """O quadro de 48×48 da pose p vista na direção 0..7 (sul, sudeste, leste, ...)."""
    lista, vista = partes(p, direcao)
    tela: dict[tuple[int, int], str] = {}
    for _, px, sombra in sorted(lista, key=lambda item: item[0]):
        for (x, y), m in px.items():
            if m == "#":
                continue
            for q in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                if q in px:
                    continue
                if m in CORPO["cabelo"] and q in tela:  # mecha de cabelo sobre o corpo: sem contorno
                    continue
                if m in FAMILIA and tela.get(q) in FAMILIA:  # roupa sobre roupa: sem contorno
                    if FAMILIA[m] == "T" and tela[q] == "T":
                        tela[q] = "t"  # só uma sombra entre a manga e o tronco
                    continue
                tela[q] = "#"
        for q, m in px.items():
            tela[q] = SOMBRA.get(m, m) if sombra else m
    if p["agua"]:
        tela = {q: m for q, m in tela.items() if q[1] < 40}
        agua = {}
        for j in range(38, 44):
            for i in range(10, 38):
                if ((i + 0.5 - 24) / 11.5) ** 2 + ((j + 0.5 - 41) / 2.8) ** 2 <= 1.0 and (j >= 40 or (i, j) not in tela):
                    agua[i, j] = "A" if (i * 3 + j * 5 + p["agua"]) % 7 == 0 else "a"
        for (x, y) in agua:
            for q in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                if q not in agua and q not in tela:
                    tela[q] = "#"
        tela.update(agua)
    img = Image.new("RGBA", (CELULA, CELULA), (0, 0, 0, 0))
    for (x, y), m in tela.items():
        if 0 <= x < CELULA and 0 <= y < CELULA:
            img.putpixel((x, y), RGB[m])
    return img


def conferir() -> None:
    """preview/boneco-4x.png: as rotações aprovadas em cima e o boneco parado embaixo."""
    from grade import FUNDO, desenhar as grade

    g = _grades()
    folha = Image.new("RGBA", (CELULA * 8, CELULA * 2), FUNDO)
    for i, d in enumerate(DIRECOES):
        folha.alpha_composite(grade(g[d], CORES), (i * CELULA, 0))
        folha.alpha_composite(desenhar(pose(), i), (i * CELULA, CELULA))
    (PASTA / "preview").mkdir(exist_ok=True)
    folha.resize((folha.width * 4, folha.height * 4), Image.NEAREST).save(PASTA / "preview" / "boneco-4x.png")
