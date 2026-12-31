"""Saídas de um avatar do boneco: a folha do Jogo (build) e a arte ampliada 8× em .aseprite (montar_hd).

A folha segue docs/avatar-formato.md §6 (432 × 10 800 px). A linha `rotacao` vem das grades
aprovadas do personagem e as 28 animações, do boneco (boneco.py, animacoes.py), já nas 8 direções,
sem espelho. A folha não entra no bundle: é para importar em /perfil/avatar.

Nos .aseprite, cada quadro é a célula de 48×48 ampliada 8× (384×384), sem reamostrar: um arquivo
por animação, mais o rotacao.aseprite, com uma tag por direção (por exemplo andar-south-east). São
uma cópia para abrir e retocar no Aseprite; exigem o pixel-plugin (docs/avatar-kit.md §6).
"""

from __future__ import annotations

import hashlib
import json
import pathlib
import sys
import tempfile

from PIL import Image, ImageDraw

import boneco
from animacoes import ANIMACOES, conferir, quadros
from boneco import CELULA, CELULA as N, CORES, DIRECOES as NOMES
from grade import FUNDO, desenhar as grade

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent.parent / "avatar-base"))
from aseprite_mcp import Aseprite  # noqa: E402

DIRECOES = ["sul", "sudeste", "leste", "nordeste", "norte", "noroeste", "oeste", "sudoeste"]
COLUNAS, LINHAS = 9, 1 + 8 * len(ANIMACOES)
ESCALA = 8
LADO = CELULA * ESCALA
TAGS = ["south", "south-east", "east", "north-east", "north", "north-west", "west", "south-west"]


def build() -> None:
    """A folha do Jogo: saida/<nome>.png, <nome>-importar.png (indexado), <nome>.json, preview/folha-*.gif e
    preview/animacoes-8x.gif."""
    aqui, nome_ = boneco.PASTA, boneco.NOME
    sys.stdout.reconfigure(encoding="utf-8")
    g = boneco._grades()
    linhas = [[grade(g[d], CORES) for d in NOMES]]
    meta = {"celula": N, "ancora": {"x": N // 2, "y": linhas[0][0].getbbox()[3] - 1}, "direcoes": DIRECOES,
            "animacoes": {"rotacao": {"linha": 0, "quadros": 1, "ms": None}}}
    for nome, qt, ms in ANIMACOES:
        meta["animacoes"][nome] = {"linha": len(linhas), "quadros": qt, "ms": ms}
        for d, linha in enumerate(quadros(nome)):
            for k, q in enumerate(linha):
                caixa = q.getbbox()
                if caixa and (caixa[0] == 0 or caixa[1] == 0 or caixa[2] == N or caixa[3] == N):
                    print(f"aviso: {nome} {DIRECOES[d]} quadro {k + 1}: o desenho encosta na borda da célula")
            linhas.append(list(linha))

    folha = Image.new("RGBA", (COLUNAS * N, LINHAS * N), (0, 0, 0, 0))
    for j, linha in enumerate(linhas):
        for i, q in enumerate(linha):
            folha.paste(q, (i * N, j * N))
    if any(0 < p[3] < 255 for p in folha.get_flattened_data()):
        sys.exit("pixel semitransparente na folha")
    saida = aqui / "saida"
    saida.mkdir(exist_ok=True)
    folha.save(saida / f"{nome_}.png", optimize=True)

    cores = sorted({p for p in folha.get_flattened_data() if p[3]})
    indice = {c: i + 1 for i, c in enumerate(cores)}
    ind = Image.new("P", folha.size, 0)
    ind.putpalette([0, 0, 0] + [v for c in cores for v in c[:3]])
    ind.putdata([indice[p] if p[3] else 0 for p in folha.get_flattened_data()])
    importar = saida / f"{nome_}-importar.png"
    ind.save(importar, optimize=True, transparency=0)
    if Image.open(importar).convert("RGBA").tobytes() != folha.tobytes():
        sys.exit("a versão indexada difere da folha")
    kb = importar.stat().st_size / 1024
    if kb > 1000:
        sys.exit(f"{importar.name}: {kb:.0f} KB, acima do limite de 1000 KB")

    meta = {"largura": folha.width, "altura": folha.height, **meta,
            "sha256": hashlib.sha256(folha.tobytes()).hexdigest()}
    (saida / f"{nome_}.json").write_text(json.dumps(meta, ensure_ascii=False, indent=2) + "\n", encoding="utf-8",
                                       newline="\n")

    prev = aqui / "preview"
    prev.mkdir(exist_ok=True)
    fundo = (0x2B, 0x30, 0x42, 255)
    folha.crop((12, 10, 36, 34)).resize((24 * 8, 24 * 8), Image.NEAREST).save(prev / "retrato.png")
    for nome, info in meta["animacoes"].items():
        if nome == "rotacao":
            continue
        telas = []
        for i in range(info["quadros"]):
            tela = Image.new("RGBA", (8 * N, N), fundo)
            for k in range(8):
                tela.alpha_composite(linhas[info["linha"] + k][i], (k * N, 0))
            telas.append(tela.resize((tela.width * 3, tela.height * 3), Image.NEAREST))
        telas[0].save(prev / f"folha-{nome}.gif", save_all=True, append_images=telas[1:], duration=info["ms"], loop=0,
                      disposal=2)
    todas(prev / "animacoes-8x.gif", linhas, meta["animacoes"], cores)
    print(f"{importar.relative_to(aqui).as_posix()}: {folha.width}×{folha.height}, {kb:.1f} KB, {len(cores)} cores; "
          f"âncora {meta['ancora']}")


def todas(saida: pathlib.Path, linhas: list, animacoes: dict, cores: list) -> None:
    """Um GIF só, com as 8 direções lado a lado (4 × 2, como o rotacao-8x.png) e todas as animações em sequência.

    Cada animação repete até passar de 1,6 s, com o nome dela no canto.
    """
    texto = (0xC8, 0xCC, 0xDA)
    paleta = Image.new("P", (1, 1))
    paleta.putpalette(list(FUNDO[:3]) + list(texto) + [v for c in cores for v in c[:3]])
    telas, tempos = [], []
    for nome, info in animacoes.items():
        if nome == "rotacao":
            continue
        qt, ms = info["quadros"], info["ms"]
        for i in list(range(qt)) * -(-1600 // (qt * ms)):
            tela = Image.new("RGBA", (4 * N, 2 * N), FUNDO)
            for k in range(8):
                tela.alpha_composite(linhas[info["linha"] + k][i], (k % 4 * N, k // 4 * N))
            tela = tela.resize((tela.width * ESCALA, tela.height * ESCALA), Image.NEAREST).convert("RGB")
            ImageDraw.Draw(tela).text((16, 12), nome, fill=texto, font_size=28)
            telas.append(tela.quantize(palette=paleta, dither=Image.Dither.NONE))
            tempos.append(ms)
    telas[0].save(saida, save_all=True, append_images=telas[1:], duration=tempos, loop=0, optimize=False)


def rotacao() -> list[Image.Image]:
    """As 8 direções aprovadas, na célula de 48×48."""
    g = boneco._grades()
    return [grade(g[d], CORES) for d in NOMES]


def ampliar(q: Image.Image) -> Image.Image:
    return q.resize((LADO, LADO), Image.NEAREST)


def gravar(saida: pathlib.Path, lista: list[tuple[str, int, list[Image.Image]]], lado: int) -> int:
    """Grava um .aseprite de quadros lado×lado, numa camada só, com uma tag por item da lista."""
    with Aseprite() as a, tempfile.TemporaryDirectory() as t:
        tmp = pathlib.Path(t)
        r = a("create_canvas", width=lado, height=lado, color_mode="rgb")
        saida.parent.mkdir(parents=True, exist_ok=True)
        s = str(saida)
        a("save_as", sprite_path=r["file_path"], output_path=s)
        padrao = a("get_sprite_info", sprite_path=s)["layers"]
        a("add_layer", sprite_path=s, layer_name=boneco.NOME)
        for camada in padrao:
            a("delete_layer", sprite_path=s, layer_name=camada)
        total = sum(len(q) for _, _, q in lista)
        i = 0
        for _, ms, qs in lista:
            for q in qs:
                i += 1
                if i == 1:
                    a("set_frame_duration", sprite_path=s, frame_number=1, duration_ms=ms)
                else:
                    a("add_frame", sprite_path=s, duration_ms=ms)
                png = tmp / "quadro.png"
                q.save(png)
                a("import_image", sprite_path=s, image_path=str(png), layer_name=boneco.NOME, frame_number=i)
        # As tags vêm depois de todos os quadros: uma tag que termina no último quadro cresce a cada add_frame.
        inicio = 1
        for nome, _, qs in lista:
            a("create_tag", sprite_path=s, tag_name=nome, from_frame=inicio, to_frame=inicio + len(qs) - 1,
              direction="forward")
            inicio += len(qs)
    return total


def montar_hd() -> None:
    """saida/hd/<animacao>.aseprite, ampliado 8×, pelo servidor MCP do pixel-plugin; argumentos: as animações."""
    sys.stdout.reconfigure(encoding="utf-8")
    pedidas = set(sys.argv[1:])
    trabalhos = [("rotacao", lambda: [("rotacao", 200, [ampliar(q) for q in rotacao()])])]
    for nome, _, ms in ANIMACOES:
        trabalhos.append((nome, lambda nome=nome, ms=ms: [
            (f"{nome}-{tag}", ms, [ampliar(q) for q in quadros(nome)[d]]) for d, tag in enumerate(TAGS)]))
    for nome, fazer in trabalhos:
        if pedidas and nome not in pedidas:
            continue
        lista = fazer()
        total = gravar(boneco.PASTA / "saida" / "hd" / f"{nome}.aseprite", lista, LADO)
        print(f"gerado: saida/hd/{nome}.aseprite ({total} quadros, {len(lista)} tags)", flush=True)


def previas() -> None:
    """preview/boneco-4x.png e, das animações pedidas nos argumentos (ou de todas), preview/anim-*."""
    sys.stdout.reconfigure(encoding="utf-8")
    boneco.conferir()
    for nome in sys.argv[1:] or [n for n, _, _ in ANIMACOES]:
        conferir(nome)
