import type { Enfeite } from "@/components/folhaAvatar";
import { objetosPraca, peDaMureta, vaoDaPorta } from "./ObjetosPraca";
import type { Ponto } from "./useEncenacoes";

/**
 * O atlas `enfeites.png` (pixel-art/enfeites/build.py, que imprime esta lista): uma linha por Enfeite,
 * 4 quadros de 40×40, com o objeto apoiado na base da célula. `esquerda`, `largura` e `altura` são a
 * caixa do objeto na célula, em px do mestre 1×. Se a arte mudar, rode o build.py e cole a lista nova.
 */
const atlas = {
  sequencia4: { linha: 0, esquerda: 13, largura: 13, altura: 15, ms: 320 },
  sequencia8: { linha: 1, esquerda: 10, largura: 18, altura: 26, ms: 320 },
  sequencia12: { linha: 2, esquerda: 7, largura: 27, altura: 32, ms: 320 },
  treinos10: { linha: 3, esquerda: 13, largura: 13, altura: 16, ms: 260 },
  treinos50: { linha: 4, esquerda: 12, largura: 15, altura: 18, ms: 260 },
  treinos100: { linha: 5, esquerda: 12, largura: 16, altura: 20, ms: 260 },
  desafiocompleto: { linha: 6, esquerda: 10, largura: 20, altura: 26, ms: 260 },
  ratodeacademia: { linha: 7, esquerda: 5, largura: 30, altura: 23, ms: 260 },
  corredor: { linha: 8, esquerda: 2, largura: 37, altura: 16, ms: 220 },
  andarilho: { linha: 9, esquerda: 10, largura: 21, altura: 24, ms: 200 },
  ciclista: { linha: 10, esquerda: 0, largura: 40, altura: 25, ms: 160 },
  peixe: { linha: 11, esquerda: 4, largura: 31, altura: 20, ms: 260 },
  boleiro: { linha: 12, esquerda: 3, largura: 34, altura: 23, ms: 240 },
  zen: { linha: 13, esquerda: 3, largura: 34, altura: 18, ms: 360 },
  pesodocorpo: { linha: 14, esquerda: 3, largura: 34, altura: 20, ms: 260 },
  madrugador: { linha: 15, esquerda: 6, largura: 27, altura: 27, ms: 240 },
  noturno: { linha: 16, esquerda: 15, largura: 10, altura: 33, ms: 140 },
  fimdesemana: { linha: 17, esquerda: 10, largura: 19, altura: 29, ms: 150 },
  ecletico: { linha: 18, esquerda: 4, largura: 31, altura: 21, ms: 200 },
  craque: { linha: 19, esquerda: 6, largura: 27, altura: 13, ms: 240 },
  levantador: { linha: 20, esquerda: 4, largura: 32, altura: 24, ms: 260 },
  faixapreta: { linha: 21, esquerda: 12, largura: 18, altura: 32, ms: 260 },
  notivago: { linha: 22, esquerda: 1, largura: 38, altura: 32, ms: 220 },
  fundista: { linha: 23, esquerda: 12, largura: 25, altura: 28, ms: 220 },
  peregrino: { linha: 24, esquerda: 6, largura: 27, altura: 31, ms: 320 },
  estradeiro: { linha: 25, esquerda: 5, largura: 30, altura: 22, ms: 260 },
  diasseguidos7: { linha: 26, esquerda: 12, largura: 16, altura: 19, ms: 160 },
  diasseguidos30: { linha: 27, esquerda: 6, largura: 29, altura: 27, ms: 160 },
  diasseguidos100: { linha: 28, esquerda: 9, largura: 23, altura: 37, ms: 160 },
  "andarilho-andando": {
    linha: 29,
    esquerda: 9,
    largura: 22,
    altura: 20,
    ms: 140,
  },
  "zen-aberto": { linha: 30, esquerda: 1, largura: 38, altura: 18, ms: 160 },
  "craque-sem-bola": {
    linha: 31,
    esquerda: 13,
    largura: 20,
    altura: 13,
    ms: 240,
  },
} as const satisfies Record<string, DesenhoEnfeite>;

type DesenhoEnfeite = {
  linha: number;
  esquerda: number;
  largura: number;
  altura: number;
  ms: number;
};

/** O lado da célula do atlas e a quantidade de quadros por linha. */
export const atlasEnfeites = { celula: 40, quadros: 4, linhas: 32 } as const;

/**
 * As linhas extras do atlas, que não são Enfeites do catálogo: outra forma de um Enfeite no treino ao vivo
 * (ADR 0082). O cachorro andando é de lado, para a direita; o tapete se abre do quadro 1 ao 4 e fica no 4;
 * os cones sem a bola ficam no chão enquanto a bola da cena passa entre eles.
 */
export const cachorroAndando = atlas["andarilho-andando"];
export const tapeteAberto = atlas["zen-aberto"];
export const conesSemBola = atlas["craque-sem-bola"];

/** Outra forma de um Enfeite no chão durante o treino ao vivo. */
export type FormaEnfeite = "aberto" | "semBola";

/**
 * Nos cones (`craque`), em px da célula de 40×40: o centro da base de cada cone, da esquerda para a
 * direita, e o da bola. Se a arte mudar, meça de novo em `saida/enfeites.png`.
 */
export const conesDoCraque: readonly Ponto[] = [
  { x: 16, y: 39 },
  { x: 22.5, y: 36 },
  { x: 29, y: 33 },
];
export const bolaDoCraque: Ponto = { x: 9.5, y: 39 };

/** A praça é mostrada em 2×. */
const escalaPraca = 2;

/** Um ponto da célula do atlas (px do mestre 1×) no chão da praça, para um Enfeite colocado. */
export function getPontoNoEnfeite(e: EnfeiteColocado, p: Ponto): Ponto {
  return {
    x:
      e.x +
      escalaPraca * (p.x - e.desenho.esquerda) -
      (e.desenho.largura * escalaPraca) / 2,
    y: e.y - atlasEnfeites.celula * escalaPraca + escalaPraca * p.y,
  };
}

/** O desenho de um Enfeite pela conquista do nível que aparece; `undefined` se o atlas não o tiver. */
export function getDesenhoEnfeite(
  conquista: string,
): DesenhoEnfeite | undefined {
  return (atlas as Record<string, DesenhoEnfeite>)[conquista.toLowerCase()];
}

/** O poste acende como as luminárias: o quadro 1 é o poste apagado, e os quadros 2 a 4, aceso. */
export const enfeiteAceso = "noturno";

/** Um Enfeite no chão da praça: `x` é o centro do objeto, e `y` a base, em px da praça. */
export type EnfeiteColocado = {
  chave: string;
  usuarioId: string;
  enfeite: Enfeite;
  desenho: DesenhoEnfeite;
  x: number;
  y: number;
  /** Só aparece agora: no Foco do dono ou como Enfeite novo. Ele surge no chão. */
  extra: boolean;
};

type Caixa = { x0: number; y0: number; x1: number; y1: number };

/** A praça é mostrada em 2×. */
const escala = 2;
/** Distância entre os pés do dono e a base do Enfeite (de lado, mais meia largura do objeto). */
const Afastamento = 14 * escala;
/**
 * Os ângulos que cada vaga tenta, a partir da direção do dono: as duas primeiras em diagonal, a
 * terceira bem atrás. Sem chão livre, a vaga tenta o outro lado e ângulos mais abertos.
 */
const AngulosDasVagas = [
  [40, -40, 0, 75, -75],
  [-40, 40, 0, -75, 75],
  [0, 75, -75, 40, -40],
].map((angulos) => angulos.map((g) => (g * Math.PI) / 180));
/** Tentativas de cada vaga quando a primeira posição está ocupada: mais longe, depois mais perto. */
const Recuos = [0, 10, 20, -6];
/**
 * Sem chão livre no cantinho, o Enfeite procura em volta do dono: primeiro perto da direção do
 * cantinho, depois abrindo até o lado oposto, cada vez mais longe. Assim ele só some da praça quando
 * não há mesmo chão livre por perto.
 */
const AngulosEmVolta = [20, 60, 90, 105, 120, 135, 150, 165, 180]
  .flatMap((g) => (g === 180 ? [g] : [g, -g]))
  .map((g) => (g * Math.PI) / 180);
const RecuosEmVolta = [0, 10, 20, 32, 44];
/** Altura da faixa de chão que um Enfeite ocupa: dois Enfeites nunca dividem o mesmo chão. */
const FaixaDeChao = 10 * escala;
/**
 * A cabeça e o tronco de um avatar (px da praça), acima dos pés: um Enfeite na frente de alguém pode
 * cobrir as pernas, nunca isso.
 */
const corpo = {
  meiaLargura: 12 * escala,
  topo: 36 * escala,
  cintura: 14 * escala,
};
/**
 * O selo sob os pés de um avatar (medalha, dias seguidos, FADIGA, Rival), em px da praça a partir dos
 * pés: nenhum Enfeite fica por baixo dele.
 */
const selo = { meiaLargura: 24, topo: 2, base: 18 };
const MargemLateral = 18;
/**
 * O miolo da elipse dos avatares é o palco das encenações: nenhum Enfeite fica nele. Fração da elipse
 * que passa pelos avatares; os raios mínimos são os da praça (CenaGrupo.tsx).
 */
const Miolo = 0.8;
const raioMinimo = { x: 60, y: 48 };
/** O caminho de quem sai pela porta na entrada do dia fica livre. */
const caminhoDaPorta: Caixa = {
  x0: vaoDaPorta.x - 32,
  y0: peDaMureta - 4,
  x1: vaoDaPorta.x + 32,
  y1: vaoDaPorta.y + 30,
};
/** O chão sob os objetos da praça; atrás deles, a ordem pela base já esconde o que fica atrás. */
const obstaculos: Caixa[] = [
  caminhoDaPorta,
  ...objetosPraca.map((o) => ({
    x0: o.x * escala,
    y0: (o.y + o.altura) * escala - FaixaDeChao,
    x1: (o.x + o.largura) * escala,
    y1: (o.y + o.altura) * escala,
  })),
];

/** Quantos Enfeites cada pessoa mostra: com mais gente na praça, menos objetos por pessoa. */
function getEnfeitesPorPessoa(membros: number): number {
  if (membros <= 4) return 3;
  if (membros <= 6) return 2;
  return 1;
}

function cruza(a: Caixa, b: Caixa): boolean {
  return a.x0 < b.x1 && b.x0 < a.x1 && a.y0 < b.y1 && b.y0 < a.y1;
}

/** A fração de `a` que fica sob `b`. */
function getCoberto(a: Caixa, b: Caixa): number {
  const w = Math.min(a.x1, b.x1) - Math.max(a.x0, b.x0);
  const h = Math.min(a.y1, b.y1) - Math.max(a.y0, b.y0);
  if (w <= 0 || h <= 0) return 0;
  return (w * h) / ((a.x1 - a.x0) * (a.y1 - a.y0));
}

/** A direção do cantinho do dono: para fora da elipse atrás; para o lado na metade da frente. */
function getDirecaoDoCantinho(posicao: Ponto, centro: Ponto): Ponto {
  const dx = posicao.x - centro.x;
  const dy = posicao.y - centro.y;
  if (dy > 0 || Math.hypot(dx, dy) < 1) return { x: dx < 0 ? -1 : 1, y: 0 };
  const d = Math.hypot(dx, dy);
  return { x: dx / d, y: dy / d };
}

/**
 * Onde cada Enfeite fica no chão (docs/gamificacao.md §3.1): no cantinho do dono, fora da elipse,
 * sem cobrir ninguém, sem dividir o chão com outro Enfeite e longe da porta, da barra e das floreiras.
 * As vagas são preenchidas por ordem (a primeira de todos, depois a segunda...), de quem está na frente
 * para quem está atrás: quando falta chão, quem cede é a vaga maior de quem está mais atrás.
 * Quem vê (`quemVe`) tem sempre a Vitrine inteira no chão, qualquer que seja o tamanho do grupo.
 * `extras` mostra mais Enfeites de uma pessoa (o Foco: todos; o Enfeite novo: os códigos dados), sem
 * mudar o lugar dos que já estão no chão.
 */
export function posicionarEnfeites({
  membros,
  posicoes,
  centro,
  vitrines,
  largura,
  altura,
  extras,
  quemVe,
}: {
  membros: { usuarioId: string }[];
  posicoes: Map<string, Ponto>;
  centro: Ponto;
  vitrines: Map<string, Enfeite[]>;
  largura: number;
  altura: number;
  extras: Map<string, "todos" | string[]>;
  quemVe?: string;
}): EnfeiteColocado[] {
  const porPessoa = getEnfeitesPorPessoa(membros.length);
  const corpos: { pes: Ponto; caixa: Caixa }[] = [];
  const selos: Caixa[] = [];
  for (const m of membros) {
    const p = posicoes.get(m.usuarioId);
    if (!p) continue;
    corpos.push({
      pes: p,
      caixa: {
        x0: p.x - corpo.meiaLargura,
        y0: p.y - corpo.topo,
        x1: p.x + corpo.meiaLargura,
        y1: p.y - corpo.cintura,
      },
    });
    selos.push({
      x0: p.x - selo.meiaLargura,
      y0: p.y + selo.topo,
      x1: p.x + selo.meiaLargura,
      y1: p.y + selo.base,
    });
  }
  const pessoas = membros
    .flatMap((m) => {
      const p = posicoes.get(m.usuarioId);
      return p ? [{ usuarioId: m.usuarioId, posicao: p }] : [];
    })
    .sort((a, b) => b.posicao.y - a.posicao.y);
  const chaos: Caixa[] = [];
  /** O desenho inteiro de cada Enfeite colocado: um não esconde mais da metade do outro. */
  const inteiros: Caixa[] = [];
  const colocados: EnfeiteColocado[] = [];
  const raio = {
    x: Math.max(
      raioMinimo.x,
      ...pessoas.map((p) => Math.abs(p.posicao.x - centro.x)),
    ),
    y: Math.max(
      raioMinimo.y,
      ...pessoas.map((p) => Math.abs(p.posicao.y - centro.y)),
    ),
  };
  const noMiolo = (x: number, y: number) =>
    pessoas.length > 1 &&
    ((x - centro.x) / raio.x) ** 2 + ((y - centro.y) / raio.y) ** 2 <
      Miolo ** 2;

  const colocar = (
    usuarioId: string,
    posicao: Ponto,
    enfeite: Enfeite,
    vaga: number,
    extra: boolean,
  ) => {
    const desenho = getDesenhoEnfeite(enfeite.conquista);
    if (!desenho) return;
    const meia = (desenho.largura * escala) / 2;
    const alto = desenho.altura * escala;
    const base = getDirecaoDoCantinho(posicao, centro);
    const tentar = (angulo: number, recuo: number): boolean => {
      const cos = Math.cos(angulo);
      const sen = Math.sin(angulo);
      const direcao = {
        x: base.x * cos - base.y * sen,
        y: base.x * sen + base.y * cos,
      };
      // De lado, o Enfeite também precisa sair de baixo do corpo do dono.
      const distancia = Afastamento + recuo + Math.abs(direcao.x) * meia;
      const x = Math.round(
        Math.min(
          Math.max(posicao.x + direcao.x * distancia, MargemLateral + meia),
          largura - MargemLateral - meia,
        ),
      );
      const y = Math.round(
        Math.min(
          Math.max(posicao.y + direcao.y * distancia, peDaMureta + 6),
          altura - 2,
        ),
      );
      const chao: Caixa = {
        x0: x - meia,
        y0: y - FaixaDeChao,
        x1: x + meia,
        y1: y,
      };
      const inteiro: Caixa = { ...chao, y0: y - alto };
      const livre =
        !noMiolo(x, y) &&
        !obstaculos.some((o) => cruza(chao, o)) &&
        !chaos.some((c) => cruza(chao, c)) &&
        !selos.some((s) => cruza(inteiro, s)) &&
        !inteiros.some((outro) =>
          outro.y1 > y
            ? getCoberto(inteiro, outro) > 0.5
            : getCoberto(outro, inteiro) > 0.5,
        ) &&
        // Na frente de alguém (base mais abaixo que os pés), não cobre a cabeça nem o tronco.
        !corpos.some((c) =>
          y > c.pes.y - 6
            ? cruza(inteiro, c.caixa)
            : // Atrás de alguém, ao menos metade do Enfeite aparece.
              getCoberto(inteiro, { ...c.caixa, y1: c.pes.y }) > 0.5,
        );
      if (!livre) return false;
      chaos.push(chao);
      inteiros.push(inteiro);
      colocados.push({
        chave: `${usuarioId}:${enfeite.codigo}`,
        usuarioId,
        enfeite,
        desenho,
        x,
        y,
        extra,
      });
      return true;
    };
    for (const angulo of AngulosDasVagas[vaga] ?? AngulosDasVagas[0]!)
      for (const recuo of Recuos) if (tentar(angulo, recuo)) return;
    for (const recuo of RecuosEmVolta)
      for (const angulo of AngulosEmVolta) if (tentar(angulo, recuo)) return;
  };

  for (let vaga = 0; vaga < AngulosDasVagas.length; vaga++) {
    for (const { usuarioId, posicao } of pessoas) {
      if (vaga >= porPessoa && usuarioId !== quemVe) continue;
      const enfeite = vitrines.get(usuarioId)?.[vaga];
      if (enfeite) colocar(usuarioId, posicao, enfeite, vaga, false);
    }
  }
  for (const { usuarioId, posicao } of pessoas) {
    const quais = extras.get(usuarioId);
    if (!quais) continue;
    (vitrines.get(usuarioId) ?? []).forEach((enfeite, vaga) => {
      const mostrado = colocados.some(
        (c) => c.usuarioId === usuarioId && c.enfeite.codigo === enfeite.codigo,
      );
      if (!mostrado && (quais === "todos" || quais.includes(enfeite.codigo)))
        colocar(usuarioId, posicao, enfeite, vaga, true);
    });
  }
  return colocados;
}

/** A faixa de chão dos Enfeites colocados: o pombo não pousa nelas. */
export function getChaoDosEnfeites(enfeites: EnfeiteColocado[]): Caixa[] {
  return enfeites.map((e) => {
    const meia = (e.desenho.largura * escala) / 2;
    return { x0: e.x - meia, y0: e.y - FaixaDeChao, x1: e.x + meia, y1: e.y };
  });
}
