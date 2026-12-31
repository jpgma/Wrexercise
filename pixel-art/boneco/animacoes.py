"""As 28 animações dos avatares do boneco (boneco.py), como poses.

Cada animação é uma lista de poses, uma por quadro, na ordem e na quantidade das linhas de
docs/avatar-formato.md §6. A mesma pose vale para as 8 direções e para todos os personagens.

conferir(nome) gera, na pasta do personagem, preview/anim-<animacao>.png (8 direções × quadros,
ampliado 3×) e preview/anim-<animacao>.gif.
"""

from __future__ import annotations

import math
from functools import cache

from PIL import Image

import boneco
from boneco import CELULA, PADRAO, desenhar, pose

FUNDO = (0x22, 0x26, 0x33, 255)

# (nome, quadros na folha, ms por quadro), na ordem das linhas de docs/avatar-formato.md §6.
ANIMACOES = [
    ("andar", 8, 100), ("correr", 8, 100), ("arremessar", 6, 80), ("comemorar", 9, 120),
    ("receber", 6, 100), ("parado", 4, 200), ("treinando", 6, 90), ("alongar", 4, 150),
    ("olhar", 4, 200), ("aceitar", 4, 120), ("recusar", 3, 150), ("provocar", 4, 120),
    ("dormindo", 4, 350), ("adormecer", 8, 140), ("acordar", 5, 110), ("levantar", 8, 120),
    ("musculacao", 6, 120), ("ciclismo", 6, 80), ("natacao", 6, 110), ("yoga", 4, 400),
    ("calistenia", 4, 150), ("barra", 6, 120), ("volei", 6, 100), ("manchete", 4, 100),
    ("futebol", 8, 90), ("chutar", 6, 80), ("luta", 6, 80), ("largada", 6, 120),
]
# Animações com uma direção só: a barra é sempre de frente (sul).
UMA_DIRECAO = {"barra": [0] * 8}

MD, ME = PADRAO["maoD"], PADRAO["maoE"]
PD, PE = PADRAO["peD"], PADRAO["peE"]


def maos(d=None, e=None, **kw):
    """Mãos em coordenadas absolutas; sem `e`, a esquerda espelha a direita."""
    if d is not None:
        kw["maoD"] = d
        kw["maoE"] = e if e is not None else (-d[0], d[1], d[2])
    return kw


def pes(d=None, e=None):
    kw = {}
    if d is not None:
        kw["peD"] = d
        kw["peE"] = e if e is not None else (-d[0], d[1], d[2])
    return kw


def agachar(dz, **kw):
    """Quadril mais baixo (ou mais alto), com as mãos acompanhando."""
    base = dict(pelve=(0.0, 0.0, 8.0 + dz), maoD=(MD[0], MD[1], MD[2] + dz), maoE=(ME[0], ME[1], ME[2] + dz))
    base.update(kw)
    return pose(**base)


def passada(i, n, amplitude, levanta, balanco, inclina=0.0, cotovelo=False, pulo=0.0):
    f = 2 * math.pi * i / n
    s, c = math.sin(f), math.cos(f)
    dz = pulo * abs(s) - 0.5 * abs(s)
    kw = dict(
        pelve=(0.0, 0.0, 8.0 + dz), tronco=(inclina, 0.0),
        cabelo=(0.5 * amplitude * s, -0.35 * amplitude, 0.6 * pulo * abs(s)),  # de um lado para o outro, e para trás
        peD=(3.6, amplitude * s, 2.5 + levanta * max(0.0, c) + pulo * abs(s)),
        peE=(-3.6, -amplitude * s, 2.5 + levanta * max(0.0, -c) + pulo * abs(s)),
    )
    if cotovelo:
        kw.update(maoD=(5.8, 2.0 - balanco * s + inclina, 11.0 + dz), maoE=(-5.8, 2.0 + balanco * s + inclina, 11.0 + dz))
    else:
        kw.update(maoD=(6.7, -0.6 - balanco * s, 8.3 + dz + 0.6 * abs(s)), maoE=(-6.7, -0.6 + balanco * s, 8.3 + dz + 0.6 * abs(s)))
    return pose(**kw)


def sentado(cabeca=-2.0, olhos=True, alto=8.0, **kw):
    base = dict(pelve=(0.0, -1.0, 3.6), tronco=(2.0, 0.0), alto=alto, peD=(3.6, 3.0, 2.5), peE=(-3.6, 3.0, 2.5),
                joD=(0.3, 0.2, 1.0), joE=(-0.3, 0.2, 1.0), maoD=(4.6, 3.6, 5.6), maoE=(-4.6, 3.6, 5.6),
                cabeca=(0.0, 1.0, cabeca), olhos=olhos)
    base.update(kw)
    return pose(**base)


def andar():
    return [passada(i, 8, 3.0, 1.8, 2.6) for i in range(8)]


def correr():
    return [passada(i, 8, 4.6, 3.0, 3.4, inclina=1.6, cotovelo=True, pulo=1.0) for i in range(8)]


def arremessar():
    return [
        pose(),
        pose(maoD=(6.8, -3.0, 13.5), tronco=(-0.4, 0.0), maoE=(-6.2, 1.5, 9.0)),
        pose(maoD=(8.0, -2.5, 25.0), tronco=(-0.8, 0.0), maoE=(-5.5, 2.5, 10.0), poloD=(1.0, -0.5, 0.0)),
        pose(maoD=(3.5, 7.5, 13.5), tronco=(1.6, 0.0), maoE=(-6.5, -2.0, 9.0), peD=(3.6, -1.0, 2.5), peE=(-3.6, 1.2, 2.5)),
        pose(maoD=(1.5, 5.5, 9.5), tronco=(1.0, 0.0), maoE=(-6.6, -1.5, 8.6)),
        pose(),
    ]


def comemorar():
    alto_v = dict(poloD=(1.0, 0.0, -0.3), poloE=(-1.0, 0.0, -0.3))

    def pulo(dz, maos_z, abre=8.0, pes_z=0.0):
        return pose(pelve=(0.0, 0.0, 8.0 + dz), maoD=(abre, 0.5, maos_z), maoE=(-abre, 0.5, maos_z),
                    peD=(3.9, 0.0, 2.5 + pes_z), peE=(-3.9, 0.0, 2.5 + pes_z), **alto_v)

    return [pose(), agachar(-1.6), pulo(1.5, 26.0, 9.5, pes_z=1.5), pulo(3.5, 31.0, 9.5, pes_z=3.5), pulo(1.0, 29.0, 9.5, pes_z=0.5),
            pulo(-1.2, 24.0, 10.0), pulo(1.5, 29.0, 9.5, pes_z=1.5), pulo(3.5, 31.5, 9.5, pes_z=3.5), agachar(-0.8, olhos=False)]


def receber():
    return [
        pose(),
        pose(maoD=(7.5, 1.5, 10.0), maoE=(-7.5, 1.5, 10.0), tronco=(0.6, 0.0)),
        pose(maoD=(2.6, 4.0, 12.0), maoE=(-2.6, 4.0, 12.0), tronco=(-1.6, 0.0), pelve=(0.0, -0.8, 8.0), olhos=True),
        pose(maoD=(2.6, 4.0, 11.5), maoE=(-2.6, 4.0, 11.5), tronco=(-0.6, 0.0)),
        pose(maoD=(5.5, 2.0, 9.5), maoE=(-5.5, 2.0, 9.5)),
        pose(),
    ]


def parado():
    return [pose(), pose(alto=7.0, maoD=(MD[0], MD[1], MD[2] - 1), maoE=(ME[0], ME[1], ME[2] - 1)),
            pose(alto=7.0, maoD=(MD[0], MD[1], MD[2] - 1), maoE=(ME[0], ME[1], ME[2] - 1)), pose()]


def treinando():
    """Polichinelos."""
    meio = pose(pelve=(0.0, 0.0, 9.0), peD=(5.0, 0.0, 3.2), peE=(-5.0, 0.0, 3.2), maoD=(10.0, 0.0, 13.0),
                maoE=(-10.0, 0.0, 13.0), poloD=(0.0, 0.0, -1.0), poloE=(0.0, 0.0, -1.0))
    topo = pose(pelve=(0.0, 0.0, 9.5), peD=(5.8, 0.0, 3.0), peE=(-5.8, 0.0, 3.0), maoD=(9.5, 0.0, 31.5),
                maoE=(-9.5, 0.0, 31.5), frente=True, poloD=(1.0, 0.0, 0.0), poloE=(-1.0, 0.0, 0.0))
    return [pose(), meio, topo, meio, pose(), agachar(-0.9)]


def alongar():
    cima = dict(poloD=(1.0, 0.0, 0.0), poloE=(-1.0, 0.0, 0.0))
    return [
        pose(maoD=(8.5, 1.0, 14.0), maoE=(-8.5, 1.0, 14.0)),
        pose(maoD=(9.0, 0.0, 33.0), maoE=(-9.0, 0.0, 33.0), frente=True, **cima),
        pose(maoD=(11.5, 0.0, 31.5), maoE=(-6.0, 0.0, 34.0), tronco=(0.0, 2.2), olhos=True, frente=True, **cima),
        pose(maoD=(8.5, 1.0, 13.0), maoE=(-8.5, 1.0, 13.0)),
    ]


def olhar():
    return [pose(), pose(olhar=1), pose(olhar=-1), pose()]


def aceitar():
    return [
        pose(),
        agachar(-1.6, maoD=(5.5, 2.0, 9.0), maoE=(-5.5, 2.0, 9.0)),
        pose(pelve=(0.0, 0.0, 9.0), peD=(3.6, 0.0, 3.5), peE=(-3.6, 0.0, 3.5), maoD=(8.5, 1.0, 32.0),
             maoE=(-6.0, 1.5, 10.5), poloD=(1.0, 0.0, 0.0)),
        pose(maoD=(9.0, 1.0, 29.5), maoE=(-6.0, 1.5, 10.0), poloD=(1.0, 0.0, 0.0)),
    ]


def recusar():
    return [
        pose(),
        pose(olhar=-1, maoD=(7.5, 1.0, 9.0), maoE=(-7.5, 1.0, 9.0)),
        pose(olhar=1, maoD=(9.5, 1.5, 10.5), maoE=(-9.5, 1.5, 10.5), poloD=(0.0, -0.3, -1.0), poloE=(0.0, -0.3, -1.0)),
    ]


def provocar():
    aponta = pose(maoD=(3.0, 8.0, 12.0), tronco=(1.2, 0.0), maoE=(-6.5, -1.5, 9.0), peE=(-3.6, 1.2, 2.5))
    return [pose(), aponta,
            agachar(-1.2, maoD=(3.0, 3.5, 9.5), maoE=(-3.0, 3.5, 9.5), tronco=(1.0, 0.0), olhos=True), aponta]


def dormindo():
    return [sentado(), sentado(cabeca=-2.8, alto=7.4), sentado(), sentado(cabeca=-1.4)]


def adormecer():
    cima = dict(poloD=(1.0, 0.0, 0.0), poloE=(-1.0, 0.0, 0.0))
    return [
        pose(),
        pose(maoD=(2.5, 4.0, 18.5), olhos=True, poloD=(1.0, 0.0, -0.5)),
        pose(maoD=(8.0, 0.0, 33.0), maoE=(-8.0, 0.0, 33.0), olhos=True, tronco=(-0.6, 0.0), **cima),
        pose(maoD=(8.0, 0.5, 13.0), maoE=(-8.0, 0.5, 13.0), cabeca=(0.0, 0.5, -1.0)),
        agachar(-2.4, tronco=(1.5, 0.0), peD=(3.6, 1.0, 2.5), peE=(-3.6, 1.0, 2.5), cabeca=(0.0, 0.5, -1.0)),
        sentado(cabeca=0.0, olhos=False, pelve=(0.0, -1.0, 4.6), maoD=(6.0, -1.5, 2.0), maoE=(-6.0, -1.5, 2.0)),
        sentado(cabeca=-1.0, olhos=True),
        sentado(),
    ]


def acordar():
    return [
        sentado(),
        sentado(cabeca=1.0, olhos=False, pelve=(0.0, -1.0, 5.4), maoD=(8.5, 2.0, 11.0), maoE=(-8.5, 2.0, 11.0),
                peD=(4.2, 3.4, 3.4), peE=(-4.2, 3.4, 3.4)),
        sentado(cabeca=0.0, olhos=False, olhar=1),
        sentado(cabeca=0.0, olhos=False, olhar=-1),
        sentado(cabeca=-0.6, olhos=False),
    ]


def levantar():
    cima = dict(poloD=(1.0, 0.0, 0.0), poloE=(-1.0, 0.0, 0.0))
    return [
        sentado(),
        sentado(cabeca=0.0, olhos=False),
        sentado(cabeca=0.0, olhos=True, maoD=(2.5, 5.0, 12.5), poloD=(1.0, 0.0, -0.5)),
        sentado(cabeca=0.0, olhos=False, pelve=(0.0, -1.0, 4.8), maoD=(6.0, -1.5, 2.0), maoE=(-6.0, -1.5, 2.0)),
        agachar(-2.4, tronco=(1.5, 0.0), peD=(3.6, 1.0, 2.5), peE=(-3.6, 1.0, 2.5)),
        pose(maoD=(8.0, 0.0, 33.0), maoE=(-8.0, 0.0, 33.0), olhos=True, tronco=(-0.6, 0.0), **cima),
        pose(maoD=(9.5, 0.5, 12.5), maoE=(-9.5, 0.5, 12.5), poloD=(0.0, 0.0, -1.0), poloE=(0.0, 0.0, -1.0)),
        pose(),
    ]


def musculacao():
    """Rosca alternada, com um haltere em cada mão."""
    baixo_d, baixo_e = (6.9, 0.6, 8.0), (-6.9, 0.6, 8.0)

    def quadro(d, e):
        return pose(maoD=d, maoE=e, objetos=[("halter", (d[0], d[1] + 0.6, d[2] - 0.6)),
                                             ("halter", (e[0], e[1] + 0.6, e[2] - 0.6))])

    return [quadro(baixo_d, baixo_e), quadro((6.6, 3.2, 10.6), baixo_e), quadro((6.2, 2.6, 13.6), baixo_e),
            quadro(baixo_d, baixo_e), quadro(baixo_d, (-6.6, 3.2, 10.6)), quadro(baixo_d, (-6.2, 2.6, 13.6))]


def ciclismo():
    quadros = []
    for i in range(6):
        f = 2 * math.pi * i / 6
        quadros.append(pose(
            pelve=(0.0, -2.4, 13.4), tronco=(3.4, 0.0), maoD=(3.4, 5.6, 15.2), maoE=(-3.4, 5.6, 15.2),
            peD=(2.6, 1.0 + 2.2 * math.cos(f), 7.2 + 2.2 * math.sin(f)),
            peE=(-2.6, 1.0 - 2.2 * math.cos(f), 7.2 - 2.2 * math.sin(f)),
            cabeca=(0.0, 0.0, 0.0), objetos=[("bicicleta",)]))
    return quadros


def natacao():
    quadros = []
    for i in range(6):
        f = 2 * math.pi * i / 6
        quadros.append(pose(
            pelve=(0.0, 0.0, 4.4), tronco=(2.0, 0.0), agua=i + 1,
            maoD=(9.0, 2.5 + 6.5 * math.cos(f), 11.5 + 6.5 * math.sin(f)),
            maoE=(-9.0, 2.5 - 6.5 * math.cos(f), 11.5 - 6.5 * math.sin(f)), frente=True,
            poloD=(1.0, 0.0, 0.3), poloE=(-1.0, 0.0, 0.3), peD=(3.6, 0.0, 1.0), peE=(-3.6, 0.0, 1.0)))
    return quadros


def yoga():
    cima = dict(poloD=(1.0, 0.0, 0.0), poloE=(-1.0, 0.0, 0.0))
    arvore = dict(peD=(1.6, 1.0, 6.6), joD=(1.0, 0.3, 0.0))
    return [
        pose(maoD=(0.5, 0.5, 36.0), maoE=(-0.5, 0.5, 36.0), **cima),
        pose(maoD=(1.0, 3.6, 12.2), maoE=(-1.0, 3.6, 12.2), **arvore),
        pose(maoD=(0.5, 0.5, 36.0), maoE=(-0.5, 0.5, 36.0), **cima, **arvore),
        pose(pelve=(0.0, 0.0, 6.6), peD=(8.0, 0.0, 2.5), peE=(-8.0, 0.0, 2.5), maoD=(12.0, 0.0, 11.4),
             maoE=(-12.0, 0.0, 11.4), olhar=1, poloD=(0.0, 0.0, -1.0), poloE=(0.0, 0.0, -1.0)),
    ]


def calistenia():
    """Flexões."""
    def prancha(dz):
        return pose(pelve=(0.0, -2.5, 4.6 + dz * 0.5), tronco=(7.4, 0.0), maoD=(9.0, 4.4, 1.6), maoE=(-9.0, 4.4, 1.6),
                    peD=(2.6, -9.0, 2.2), peE=(-2.6, -9.0, 2.2), joD=(0.0, 0.0, 1.0), joE=(0.0, 0.0, 1.0),
                    poloD=(1.0, -0.4, 0.0), poloE=(-1.0, -0.4, 0.0), cabeca=(0.0, 1.5, -4.5 + dz * 0.6), alto=8.0 + dz * 0.2)

    return [prancha(0.0), prancha(-1.0), prancha(-1.8), prancha(-1.0)]


def agachamento():
    """Agachamento livre, no lugar da flexão (calistenia): desce com os braços estendidos à frente."""
    def desce(dz):
        f = -dz / 3.8  # 0 em pé, 1 no fundo
        return pose(pelve=(0.0, -1.6 * f, 8.0 + dz), tronco=(2.6 * f, 0.0), peD=(4.4, 0.0, 2.5), peE=(-4.4, 0.0, 2.5),
                    maoD=(3.2, 2.0 + 5.0 * f, 9.5 + dz + 4.5 * f), maoE=(-3.2, 2.0 + 5.0 * f, 9.5 + dz + 4.5 * f),
                    joD=(0.5, 1.0, 0.0), joE=(-0.5, 1.0, 0.0))

    return [desce(-0.2), desce(-2.2), desce(-3.8), desce(-2.2)]


def barra():
    """Barra fixa: as mãos ficam 34 px acima do chão."""
    def puxa(z):
        # Braços retos e junto da cabeça, na frente dela, como na barra do Fillype: pendurado, as mãos ficam
        # na altura do topo da cabeça; no alto, o queixo passa das mãos.
        x = boneco.CORPO.get("pegada", 8.6)
        extra = {}
        if "pegada" in boneco.CORPO:  # cabelo largo: o braço sobe reto por fora do rosto
            extra = dict(cotD=(x, 0.0, min(31.0, z + 6.0)), cotE=(-x, 0.0, min(31.0, z + 6.0)))
        return pose(pelve=(0.0, 0.0, z), maoD=(x, 0.0, 32.5), maoE=(-x, 0.0, 32.5), frente=True, **extra,
                    peD=(3.2, -1.6, z - 4.6), peE=(-3.2, -1.6, z - 4.6), joD=(0.2, 1.0, 0.0), joE=(-0.2, 1.0, 0.0))

    return [puxa(9.0), puxa(12.5), puxa(17.0), puxa(17.4), puxa(13.0), puxa(9.0)]


def _manchete(dz, frente, altura, bola=None):
    return pose(pelve=(0.0, 0.0, 8.0 + dz), tronco=(1.2, 0.0), peD=(4.6, 0.0, 2.5), peE=(-4.6, 0.0, 2.5),
                maoD=(1.0, frente, altura), maoE=(-1.0, frente, altura), poloD=(1.0, 0.0, -0.6), poloE=(-1.0, 0.0, -0.6),
                objetos=[("volei", bola)] if bola else [])


def volei():
    return [_manchete(-1.2, 4.6, 8.6, (0.0, 5.0, 15.0)), _manchete(-1.6, 5.0, 9.4, (0.0, 5.2, 12.4)),
            _manchete(0.0, 5.8, 12.4, (0.0, 5.4, 19.0)), _manchete(0.0, 5.0, 11.0, (0.0, 5.0, 33.0)),
            _manchete(-0.6, 4.6, 9.4, (0.0, 5.0, 27.0)), _manchete(-1.2, 4.6, 8.6, (0.0, 5.0, 20.0))]


def manchete():
    return [_manchete(-1.2, 4.6, 8.6), _manchete(-1.6, 5.0, 9.6), _manchete(0.0, 5.8, 12.6), _manchete(-0.6, 4.8, 10.0)]


def futebol():
    """Embaixadinhas."""
    bracos = dict(maoD=(9.0, 0.5, 10.0), maoE=(-9.0, 0.5, 10.0), poloD=(0.0, 0.0, -1.0), poloE=(0.0, 0.0, -1.0))
    quadros = []
    for lado in (1, -1):
        chute = {"peD" if lado > 0 else "peE": (lado * 2.6, 4.2, 4.6)}
        for z, levantado in ((5.6, True), (10.0, False), (13.5, False), (10.0, False)):
            quadros.append(pose(**bracos, **(chute if levantado else {}), tronco=(-0.5 if levantado else 0.0, 0.0),
                                objetos=[("futebol", (lado * 2.4, 5.2, z + 1.5))]))
    return quadros


def chutar():
    return [
        pose(),
        pose(peE=(-3.6, 1.8, 2.5), peD=(3.6, -3.0, 4.0), maoE=(-6.0, 2.5, 9.5), maoD=(7.0, -2.5, 9.0), tronco=(0.6, 0.0)),
        pose(peE=(-3.6, 1.8, 2.5), peD=(3.6, -4.6, 5.8), maoE=(-5.5, 3.5, 10.5), maoD=(7.5, -3.0, 9.5), tronco=(1.4, 0.0),
             joD=(0.0, 0.3, -1.0)),
        pose(peE=(-3.6, 1.8, 2.5), peD=(3.0, 5.2, 4.4), maoE=(-7.5, -2.5, 10.0), maoD=(6.0, 2.5, 10.0), tronco=(-1.0, 0.0)),
        pose(peE=(-3.6, 1.8, 2.5), peD=(3.0, 6.0, 7.0), maoE=(-8.0, -2.0, 10.5), maoD=(6.0, 2.0, 10.5), tronco=(-1.6, 0.0)),
        pose(),
    ]


def luta():
    def guarda(dz=0.0, d=(3.2, 3.6, 14.4), e=(-3.2, 4.2, 14.4), inclina=0.6):
        return pose(pelve=(0.0, 0.0, 8.0 + dz), tronco=(inclina, 0.0), peD=(3.6, -2.0, 2.5), peE=(-3.6, 2.0, 2.5),
                    maoD=d, maoE=e, poloD=(1.0, 0.0, -0.8), poloE=(-1.0, 0.0, -0.8))

    return [guarda(), guarda(e=(-2.4, 9.6, 13.6), inclina=1.4), guarda(),
            guarda(d=(2.4, 10.0, 13.6), inclina=2.0), guarda(), guarda(dz=-0.9)]


def largada():
    return [
        pose(pelve=(0.0, -1.5, 5.6), tronco=(6.2, 0.0), maoD=(5.0, 5.2, 1.6), maoE=(-5.0, 5.2, 1.6),
             peE=(-2.8, -1.0, 2.5), peD=(2.8, -6.5, 2.5), joD=(0.0, 1.0, -0.4), joE=(0.0, 1.0, 0.6),
             cabeca=(0.0, 1.0, -4.5)),
        pose(pelve=(0.0, -1.0, 7.8), tronco=(6.8, 0.0), maoD=(5.0, 5.2, 1.6), maoE=(-5.0, 5.2, 1.6),
             peE=(-2.8, -1.0, 2.5), peD=(2.8, -6.5, 2.5), cabeca=(0.0, 1.0, -5.5)),
        pose(pelve=(0.0, 1.0, 8.0), tronco=(4.6, 0.0), maoD=(5.8, -2.5, 9.0), maoE=(-5.8, 7.5, 12.0),
             peE=(-3.2, -3.5, 2.5), peD=(3.2, 3.5, 5.0), cabeca=(0.0, 0.5, -2.5)),
        passada(2, 8, 3.6, 2.6, 3.0, inclina=3.2, cotovelo=True, pulo=1.0),
        passada(4, 8, 3.6, 2.6, 3.0, inclina=2.4, cotovelo=True, pulo=1.0),
        passada(6, 8, 3.6, 2.6, 3.0, inclina=1.8, cotovelo=True, pulo=1.0),
    ]


def _balanco(poses: list[dict]) -> list[dict]:
    """Cabelo comprido: as pontas ficam para trás do movimento da cabeça de um quadro para o outro."""
    def nuca(p):
        return tuple(p["pelve"][k] + p["cabeca"][k] + (p["tronco"][1], p["tronco"][0], p["alto"])[k] for k in range(3))

    novas = []
    for i, p in enumerate(poses):
        a, b = nuca(poses[i - 1]), nuca(p)
        novas.append(dict(p, cabelo=tuple(max(-3.0, min(3.0, p["cabelo"][k] - 0.8 * (b[k] - a[k]))) for k in range(3))))
    return novas


@cache
def quadros(nome: str) -> tuple[tuple[Image.Image, ...], ...]:
    """Os quadros de 48×48 da animação: [direção 0..7][quadro]."""
    poses = globals()[boneco.CORPO.get("trocas", {}).get(nome, nome)]()
    qt = next(q for n, q, _ in ANIMACOES if n == nome)
    if len(poses) != qt:
        raise SystemExit(f"{nome}: {len(poses)} poses; a folha pede {qt}")
    if boneco.CORPO["cabelo"]:
        poses = _balanco(poses)
    direcoes = UMA_DIRECAO.get(nome, range(8))
    return tuple(tuple(desenhar(p, d) for p in poses) for d in direcoes)


def conferir(nome: str) -> None:
    q = quadros(nome)
    ms = next(m for n, _, m in ANIMACOES if n == nome)
    folha = Image.new("RGBA", (CELULA * len(q[0]), CELULA * 8), FUNDO)
    for d in range(8):
        for i, img in enumerate(q[d]):
            folha.alpha_composite(img, (i * CELULA, d * CELULA))
    folha.resize((folha.width * 3, folha.height * 3), Image.NEAREST).save(boneco.PASTA / "preview" / f"anim-{nome}.png")
    telas = []
    for i in range(len(q[0])):
        tela = Image.new("RGBA", (CELULA * 8, CELULA), FUNDO)
        for d in range(8):
            tela.alpha_composite(q[d][i], (d * CELULA, 0))
        telas.append(tela.resize((tela.width * 3, tela.height * 3), Image.NEAREST))
    telas[0].save(boneco.PASTA / "preview" / f"anim-{nome}.gif", save_all=True, append_images=telas[1:], duration=ms, loop=0,
                  disposal=2)
    fora = [(d, i) for d in range(8) for i, img in enumerate(q[d])
            if (b := img.getbbox()) and (b[0] == 0 or b[1] == 0 or b[2] == CELULA or b[3] == CELULA)]
    print(f"{nome}: {len(q[0])} quadros" + (f"; encosta na borda da célula em {fora}" if fora else ""))
