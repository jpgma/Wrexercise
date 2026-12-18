"""Enfeites desenhados por código: as conquistas de distância do Percurso (ADR 0084) e as de dias seguidos (ADR 0104).

Cada função devolve os 4 quadros (40×40, RGBA) de um objeto apoiado na base da célula, com o contorno escuro
e as cores da folha do ChatGPT, para combinar com os outros Enfeites. Escala: o poste de luz tem ~33 px; a
bicicleta, ~22 px.

- fundista: marco de quilômetro de concreto ("42"), com uma bandeirinha coral tremulando.
- peregrino: placa de trilha de madeira com duas setas e a marca da trilha; a plaquinha pendurada balança.
- estradeiro: bicicletário de dois arcos, com um cadeado coral balançando.
- diasseguidos7, diasseguidos30, diasseguidos100: a fogueira que cresce com a sequência. A fogueirinha (dois
  gravetos), a fogueira (lenha cruzada num anel de pedras) e o braseiro (cesto de ferro num pé). A chama
  tremula nos 4 quadros, com o miolo creme, o ouro e a borda coral.
"""

import pathlib
import sys

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / ".claude/skills/pixel-art-studio/scripts"))
from pixelstudio import Sprite  # noqa: E402

LADO = 40
CONTORNO = "#0e071b"
CINZA = ["#363c52", "#474e68", "#5f6783", "#8b92ab", "#b3b8cb", "#d4d8e4"]
CREME, CREME_SOMBRA = "#f5f1e8", "#d6d0c0"
CORAL_ESCURO, CORAL, CORAL_CLARO = "#c4432c", "#ff684a", "#ff9c80"
MADEIRA = ["#6e4125", "#8d5a36", "#a8693f", "#c98a5a"]

OURO, OURO_ESCURO = "#ffd34e", "#d9a02b"

# O vaivém dos 4 quadros: parado, um lado, parado, o outro.
BALANCO = [0, 1, 0, -1]


def _quadro(desenhar, i):
    s = Sprite(LADO, LADO)
    desenhar(s, i)
    s.outline(CONTORNO, where="outside")
    return s.composite(1)


def fundista():
    def desenhar(s, i):
        # O pé de concreto.
        s.rect(13, 36, 25, 38, CINZA[3])
        s.rect(13, 38, 25, 38, CINZA[2])
        # O marco: corpo creme com o topo arredondado e a faixa coral.
        s.rect(15, 21, 23, 35, CREME)
        s.rect(16, 20, 22, 20, CREME)
        s.rect(17, 19, 21, 19, CREME)
        s.rect(23, 21, 23, 35, CREME_SOMBRA)
        s.rect(15, 23, 23, 25, CORAL)
        s.rect(23, 23, 23, 25, CORAL_ESCURO)
        s.rect(15, 23, 15, 25, CORAL_CLARO)
        # "42" em 3×5.
        quatro = ["x.x", "x.x", "xxx", "..x", "..x"]
        dois = ["xxx", "..x", "xxx", "x..", "xxx"]
        for dx0, digito in ((16, quatro), (20, dois)):
            for y, linha in enumerate(digito):
                for x, c in enumerate(linha):
                    if c == "x":
                        s.px(dx0 + x, 28 + y, CINZA[1])
        # A bandeirinha: o mastro e o triângulo que tremula.
        s.rect(28, 13, 28, 37, CINZA[4])
        ponta = [(34, 16), (35, 17), (34, 18), (33, 17)][i]
        s.polygon([(29, 13), (29, 19), ponta], CORAL)
        s.line(29, 19, ponta[0], ponta[1], CORAL_ESCURO)
        s.px(29, 13, CORAL_CLARO)

    return [_quadro(desenhar, i) for i in range(4)]


def peregrino():
    def desenhar(s, i):
        # Pedrinhas no pé da placa.
        s.rect(13, 37, 16, 38, CINZA[2])
        s.rect(14, 37, 15, 37, CINZA[3])
        s.rect(23, 37, 25, 38, CINZA[2])
        s.px(24, 37, CINZA[3])
        # O poste.
        s.rect(18, 10, 20, 38, MADEIRA[2])
        s.rect(20, 10, 20, 38, MADEIRA[0])
        s.rect(18, 10, 18, 38, MADEIRA[3])
        # A marca da trilha: branco em cima, coral embaixo.
        s.rect(18, 28, 20, 28, CREME)
        s.rect(18, 29, 20, 30, CORAL)
        # A seta de cima, para a direita.
        s.rect(13, 13, 29, 17, MADEIRA[3])
        s.rect(13, 17, 29, 17, MADEIRA[1])
        s.rect(30, 14, 30, 16, MADEIRA[3])
        s.px(31, 15, MADEIRA[3])
        s.rect(30, 16, 30, 16, MADEIRA[1])
        s.line(15, 15, 26, 15, MADEIRA[1])
        # A seta de baixo, para a esquerda.
        s.rect(9, 20, 25, 24, MADEIRA[3])
        s.rect(9, 24, 25, 24, MADEIRA[1])
        s.rect(8, 21, 8, 23, MADEIRA[3])
        s.px(7, 22, MADEIRA[3])
        s.px(8, 23, MADEIRA[1])
        s.line(12, 22, 23, 22, MADEIRA[1])
        # A plaquinha pendurada na seta de baixo, que balança.
        dx = BALANCO[i]
        s.line(12, 25, 12 + dx, 27, CINZA[3])
        s.rect(10 + dx, 28, 14 + dx, 31, CREME)
        s.rect(10 + dx, 31, 14 + dx, 31, CREME_SOMBRA)
        s.px(12 + dx, 29, CORAL)

    return [_quadro(desenhar, i) for i in range(4)]


def estradeiro():
    def arco(s, x0, x1, topo):
        # Tubo de 2 px em U invertido, com os cantos de cima arredondados na diagonal. A perna da esquerda
        # pega a luz; a da direita fica na sombra.
        s.rect(x0 + 2, topo, x1 - 2, topo, CINZA[5])
        s.rect(x0 + 1, topo + 1, x1 - 1, topo + 1, CINZA[4])
        s.rect(x0, topo + 2, x0 + 1, 36, CINZA[4])
        s.rect(x0, topo + 2, x0, 36, CINZA[5])
        s.rect(x1 - 1, topo + 2, x1, 36, CINZA[2])
        s.px(x1 - 1, topo + 1, CINZA[3])

    def desenhar(s, i):
        # A base chumbada no chão.
        s.rect(6, 37, 33, 38, CINZA[1])
        s.rect(6, 37, 33, 37, CINZA[2])
        arco(s, 8, 18, 19)
        arco(s, 21, 31, 19)
        # O cadeado em U, pendurado no segundo arco, que balança.
        dx = BALANCO[i]
        s.rect(25 + dx, 21, 25 + dx, 24, CINZA[4])
        s.rect(28 + dx, 21, 28 + dx, 24, CINZA[4])
        s.rect(24 + dx, 25, 29 + dx, 28, CORAL)
        s.rect(24 + dx, 28, 29 + dx, 28, CORAL_ESCURO)
        s.rect(24 + dx, 25, 24 + dx, 27, CORAL_CLARO)
        s.px(27 + dx, 26, CONTORNO)

    return [_quadro(desenhar, i) for i in range(4)]


def _chama(s, cx, base, altura, largura, i):
    """Uma chama em gota apoiada em `base` (y da linha de baixo), centrada em `cx`, que tremula: a cada quadro a
    ponta muda de lado e a altura varia 1 px. Camadas de fora para dentro: coral, ouro, creme."""
    ponta = [0, 1, 0, -1][i]
    alto = altura + [0, 1, 0, -1][(i + 1) % 4]
    for camada, cor, encolhe in ((0, CORAL, 0), (1, OURO, 0.34), (2, CREME, 0.62)):
        h = round(alto * (1 - encolhe * 0.8))
        meia = largura / 2 * (1 - encolhe)
        if h < 2 or meia < 0.5:
            continue
        for k in range(h):
            # 0 na base, 1 na ponta: larga embaixo, afinando para cima.
            t = k / max(1, h - 1)
            w = meia * (1 - t ** 1.6) if t > 0.25 else meia * (0.75 + t)
            x = cx + round(ponta * t * 1.5)
            x0, x1 = round(x - w), round(x + w)
            if x1 >= x0:
                s.rect(x0, base - k, x1, base - k, cor)
        if camada == 0:
            # Uma faísca que sobe e some.
            fy = base - alto - 2 - i
            if i < 3:
                s.px(cx - ponta * 2 + (1 if i == 1 else 0), fy, OURO)


def diasseguidos7():
    def desenhar(s, i):
        # Dois gravetos cruzados.
        s.line(13, 37, 25, 33, MADEIRA[1])
        s.line(13, 38, 25, 34, MADEIRA[2])
        s.line(14, 33, 26, 37, MADEIRA[2])
        s.line(14, 34, 26, 38, MADEIRA[3])
        _chama(s, 20, 34, 9, 6, i)

    return [_quadro(desenhar, i) for i in range(4)]


def diasseguidos30():
    def desenhar(s, i):
        # A lenha cruzada.
        s.line(11, 35, 28, 30, MADEIRA[1])
        s.line(11, 36, 28, 31, MADEIRA[2])
        s.line(12, 30, 29, 35, MADEIRA[2])
        s.line(12, 31, 29, 36, MADEIRA[3])
        _chama(s, 20, 32, 15, 9, i)
        # O anel de pedras na frente: pedras soltas, de alturas diferentes, com uma fresta entre elas.
        for x0, topo in ((7, 35), (12, 34), (18, 35), (24, 34), (29, 35)):
            s.rect(x0, topo, x0 + 4, 38, CINZA[2])
            s.rect(x0 + 1, topo, x0 + 3, topo, CINZA[4])
            s.rect(x0, topo + 1, x0, 38, CINZA[3])
            s.rect(x0 + 4, topo + 1, x0 + 4, 38, CINZA[1])
            s.px(x0, topo, None)
            s.px(x0 + 4, topo, None)

    return [_quadro(desenhar, i) for i in range(4)]


def diasseguidos100():
    def desenhar(s, i):
        # O pé de ferro e a base.
        s.rect(14, 37, 26, 38, CINZA[1])
        s.rect(19, 31, 21, 36, CINZA[2])
        s.rect(19, 31, 19, 36, CINZA[3])
        # O cesto: aro de cima, barras e o fundo.
        s.rect(10, 21, 30, 22, CINZA[3])
        s.rect(10, 21, 30, 21, CINZA[4])
        s.rect(12, 29, 28, 30, CINZA[2])
        for x in (11, 15, 19, 23, 27):
            s.line(x, 23, x + 1, 28, CINZA[2])
        s.line(29, 23, 28, 28, CINZA[1])
        # As brasas aparecem entre as barras.
        for x in (13, 17, 21, 25):
            s.rect(x, 24, x + 1, 27, CORAL_ESCURO if (x // 4 + i) % 2 else CORAL)
        # Três línguas de fogo: as dos lados, menores e fora de fase.
        _chama(s, 14, 20, 7, 6, (i + 2) % 4)
        _chama(s, 26, 20, 7, 6, (i + 1) % 4)
        _chama(s, 20, 20, 13, 10, i)

    return [_quadro(desenhar, i) for i in range(4)]


DESENHOS = {
    "fundista": fundista,
    "peregrino": peregrino,
    "estradeiro": estradeiro,
    "diasseguidos7": diasseguidos7,
    "diasseguidos30": diasseguidos30,
    "diasseguidos100": diasseguidos100,
}
