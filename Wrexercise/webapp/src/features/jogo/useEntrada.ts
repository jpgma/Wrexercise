import {
  useCallback,
  useEffect,
  useEffectEvent,
  useRef,
  useState,
} from "react";
import { getDirecao } from "./animacoes";
import type { Atuacao, Ponto } from "./useEncenacoes";

// O dia da última entrada fica num cookie comum, não em `localStorage`, que o ESLint proíbe.
const cookieEntrada = "wx_entrada_praca";
/** Velocidade da corrida, em px da praça por ms. */
const Velocidade = 0.3;
/** Intervalo entre a largada de um avatar e a do próximo, pela borda de baixo. */
const Intervalo = 120;
/** Intervalo entre um avatar e o próximo na porta: um de cada vez. */
const IntervaloPorta = 420;
/** O passo para fora da porta, andando, antes de correr até o lugar. */
const PassoPorta = 24;
const PassoPortaMs = 220;
/** Até 3 pessoas, todos saem pela porta. */
const MaxSoPelaPorta = 3;
/** A faixa da borda de baixo por onde se entra: fora dela, ficam as floreiras dos cantos. */
const MargemDeBaixo = 90;
/** A saída na troca de grupo é mais rápida que a entrada: a pessoa está esperando o outro grupo. */
const VelocidadeSaida = 0.5;
/** O quanto a troca espera pelos dados do grupo novo: numa rede lenta, ela segue sem eles. */
const LimitePreparoMs = 1500;
/** O passo de quem vê até o lugar dele na praça do grupo novo, em px por ms. */
const VelocidadeTroca = 0.1;
/** Onde quem vê estava na praça do grupo anterior: o lugar muda com o tamanho do grupo. */
let posicaoNaTroca: Ponto | null = null;

/** A saída da praça que está na tela, se há uma: quem troca de grupo espera por ela. */
let saidaDaPraca: (() => Promise<void>) | null = null;

/**
 * Na troca de grupo: os colegas da praça que está na tela saem correndo, e quem vê fica. Resolve
 * quando a praça esvaziou, ou na hora, se não há praça na tela.
 */
export async function sairDaPraca(
  /** O que adiantar enquanto os colegas saem; sem praça na tela, não roda. */
  preparar?: () => Promise<unknown>,
): Promise<void> {
  if (!saidaDaPraca) return;
  await Promise.all([
    saidaDaPraca(),
    preparar &&
      Promise.race([
        preparar(),
        new Promise((resolve) => window.setTimeout(resolve, LimitePreparoMs)),
      ]),
  ]);
}

function hoje(): string {
  const d = new Date();
  return `${d.getFullYear()}-${d.getMonth() + 1}-${d.getDate()}`;
}

function jaEntrouHoje(): boolean {
  return document.cookie
    .split(";")
    .some((parte) => parte.trim() === `${cookieEntrada}=${hoje()}`);
}

function registrarEntrada() {
  const seguro = window.location.protocol === "https:" ? "; Secure" : "";
  document.cookie = `${cookieEntrada}=${hoje()}; Max-Age=${2 * 24 * 60 * 60}; Path=/; SameSite=Lax${seguro}`;
}

type Chegada = {
  id: string;
  p: Ponto;
  /** Onde a corrida começa: na borda de baixo ou um passo à frente da porta. */
  de: Ponto;
  pelaPorta: boolean;
};

/**
 * Quem fica na metade de trás da elipse sai pela porta; quem fica na frente sobe pela borda de baixo.
 * Ninguém atravessa parede. Em grupos pequenos, todos usam a porta.
 */
function getChegadas(
  posicoes: Map<string, Ponto>,
  centroY: number,
  porta: Ponto,
  largura: number,
  altura: number,
): Chegada[] {
  const soPelaPorta = posicoes.size <= MaxSoPelaPorta;
  const fora = { x: porta.x, y: porta.y + PassoPorta };
  const chegadas = [...posicoes.entries()].map(([id, p]) => {
    const pelaPorta = soPelaPorta || p.y < centroY;
    const de = pelaPorta
      ? fora
      : {
          x: Math.min(Math.max(p.x, MargemDeBaixo), largura - MargemDeBaixo),
          y: altura + 60,
        };
    return { id, p, de, pelaPorta };
  });
  const distancia = (c: Chegada) => Math.hypot(c.p.x - c.de.x, c.p.y - c.de.y);
  return chegadas.sort((a, b) => distancia(a) - distancia(b));
}

/**
 * Na primeira visita do dia, cada avatar chega ao seu lugar: pela porta do fundo ou subindo pela
 * borda de baixo, correndo. A entrada não conta no limite de encenações: elas começam depois dela.
 * Na troca de grupo (`troca`), os colegas do grupo novo entram sempre. Quem vê ficou na praça quando
 * os colegas do grupo anterior saíram (`sairDaPraca`), e anda de lá até o lugar novo.
 */
export function useEntrada({
  posicoes,
  centroY,
  porta,
  largura,
  altura,
  reduzido,
  usuarioId,
  troca,
}: {
  posicoes: Map<string, Ponto>;
  /** O centro da elipse: quem fica acima dele está na metade de trás. */
  centroY: number;
  /** Os pés de quem está no vão da porta. */
  porta: Ponto;
  largura: number;
  altura: number;
  reduzido: boolean;
  usuarioId: string;
  /** A praça abriu por uma troca de grupo. */
  troca: boolean;
}) {
  /** Quem entra: todos, ou só os colegas na troca de grupo. Quem sai: sempre só os colegas. */
  const getColegas = useCallback(
    () =>
      getChegadas(posicoes, centroY, porta, largura, altura).filter(
        (c) => c.id !== usuarioId,
      ),
    [posicoes, centroY, porta, largura, altura, usuarioId],
  );
  const getQuemEntra = () =>
    troca
      ? getColegas()
      : getChegadas(posicoes, centroY, porta, largura, altura);
  // Na troca, quem vê anda do lugar que tinha na praça anterior até o lugar novo, sem pular.
  const [caminho] = useState(() => {
    const para = posicoes.get(usuarioId);
    const de = troca ? posicaoNaTroca : null;
    if (reduzido || document.visibilityState !== "visible" || !de || !para)
      return null;
    const distancia = Math.hypot(para.x - de.x, para.y - de.y);
    return distancia < 2
      ? null
      : {
          dx: de.x - para.x,
          dy: de.y - para.y,
          direcao: getDirecao(de, para),
          ms: Math.round(distancia / VelocidadeTroca),
        };
  });
  const [ativa, setAtiva] = useState(
    () =>
      !reduzido &&
      document.visibilityState === "visible" &&
      (troca
        ? getColegas().length > 0 || caminho !== null
        : posicoes.size > 0 && !jaEntrouHoje()),
  );
  const [saindo, setSaindo] = useState(false);
  // Todos começam fora da praça, sem transição: atrás da porta (escondidos) ou abaixo da borda.
  const [atuacoes, setAtuacoes] = useState<Map<string, Atuacao>>(() => {
    const inicial = new Map<string, Atuacao>();
    if (!ativa) return inicial;
    for (const { id, p, de, pelaPorta } of getQuemEntra()) {
      const inicio = pelaPorta ? porta : de;
      inicial.set(id, {
        animacao: "correr",
        dx: inicio.x - p.x,
        dy: inicio.y - p.y,
        direcao: "sul",
        passoMs: 0,
        oculto: pelaPorta,
      });
    }
    if (caminho) {
      inicial.set(usuarioId, {
        animacao: "andar",
        dx: caminho.dx,
        dy: caminho.dy,
        direcao: caminho.direcao,
        passoMs: 0,
      });
    }
    return inicial;
  });
  const [portaAberta, setPortaAberta] = useState(false);
  const temporizadores = useRef<number[]>([]);

  const encerrar = useCallback(() => {
    temporizadores.current.forEach((t) => window.clearTimeout(t));
    temporizadores.current = [];
    setAtuacoes(new Map());
    setPortaAberta(false);
    setAtiva(false);
  }, []);

  const entrar = useEffectEvent(() => {
    if (!ativa) return;
    registrarEntrada();
    const depois = (ms: number, executar: () => void) =>
      temporizadores.current.push(window.setTimeout(executar, ms));
    const atuar = (id: string, atuacao: Atuacao | null) =>
      setAtuacoes((atual) => {
        const proxima = new Map(atual);
        if (atuacao) proxima.set(id, atuacao);
        else proxima.delete(id);
        return proxima;
      });

    const chegadas = getQuemEntra();
    const pelaPorta = chegadas.filter((c) => c.pelaPorta);
    const deBaixo = chegadas.filter((c) => !c.pelaPorta);

    let fim = 0;
    posicaoNaTroca = null;
    if (caminho) {
      depois(60, () =>
        atuar(usuarioId, {
          animacao: "andar",
          dx: 0,
          dy: 0,
          direcao: caminho.direcao,
          passoMs: caminho.ms,
        }),
      );
      depois(60 + caminho.ms, () => atuar(usuarioId, null));
      fim = 60 + caminho.ms;
    }
    const correr = (c: Chegada, largada: number) => {
      const corrida = Math.round(
        Math.hypot(c.p.x - c.de.x, c.p.y - c.de.y) / Velocidade,
      );
      depois(largada, () =>
        atuar(c.id, {
          animacao: "correr",
          dx: 0,
          dy: 0,
          direcao: getDirecao(c.de, c.p),
          passoMs: corrida,
        }),
      );
      depois(largada + corrida, () => atuar(c.id, null));
      fim = Math.max(fim, largada + corrida);
    };

    // A porta abre, e cada um aparece no vão, dá um passo para fora e corre até o lugar.
    const abertura = 200;
    if (pelaPorta.length > 0) depois(60, () => setPortaAberta(true));
    pelaPorta.forEach((c, i) => {
      const saida = abertura + i * IntervaloPorta;
      depois(saida, () =>
        atuar(c.id, {
          animacao: "andar",
          dx: c.de.x - c.p.x,
          dy: c.de.y - c.p.y,
          direcao: "sul",
          passoMs: PassoPortaMs,
        }),
      );
      correr(c, saida + PassoPortaMs);
    });
    if (pelaPorta.length > 0) {
      const ultimo = abertura + (pelaPorta.length - 1) * IntervaloPorta;
      depois(ultimo + PassoPortaMs + 300, () => setPortaAberta(false));
    }
    deBaixo.forEach((c, i) => correr(c, 60 + i * Intervalo));
    depois(fim + 50, encerrar);

    const ativos = temporizadores;
    return () => {
      ativos.current.forEach((t) => window.clearTimeout(t));
      ativos.current = [];
    };
  });
  // Roda uma vez, com as posições do primeiro desenho da cena.
  useEffect(() => entrar(), [ativa]);

  // A saída: cada colega corre de volta por onde entraria, todos de uma vez. Quem dormia levanta
  // no mesmo instante: nenhum "Zzz" fica para trás.
  useEffect(() => {
    const sair = () =>
      new Promise<void>((resolve) => {
        posicaoNaTroca = posicoes.get(usuarioId) ?? null;
        const colegas = getColegas();
        if (
          reduzido ||
          document.visibilityState !== "visible" ||
          colegas.length === 0
        )
          return resolve();
        temporizadores.current.forEach((t) => window.clearTimeout(t));
        temporizadores.current = [];
        setAtiva(false);
        setSaindo(true);
        setPortaAberta(colegas.some((c) => c.pelaPorta));
        setAtuacoes(new Map());
        let fim = 0;
        colegas.forEach((c) => {
          const destino = c.pelaPorta ? porta : c.de;
          const corrida = Math.round(
            Math.hypot(destino.x - c.p.x, destino.y - c.p.y) / VelocidadeSaida,
          );
          const ate = (atuacao: Partial<Atuacao>) =>
            setAtuacoes((atual) =>
              new Map(atual).set(c.id, {
                animacao: "correr",
                dx: destino.x - c.p.x,
                dy: destino.y - c.p.y,
                direcao: getDirecao(c.p, destino),
                passoMs: corrida,
                ...atuacao,
              }),
            );
          ate({});
          temporizadores.current.push(
            window.setTimeout(() => ate({ passoMs: 0, oculto: true }), corrida),
          );
          fim = Math.max(fim, corrida);
        });
        temporizadores.current.push(window.setTimeout(resolve, fim + 80));
      });
    saidaDaPraca = sair;
    return () => {
      if (saidaDaPraca === sair) saidaDaPraca = null;
    };
  }, [getColegas, porta, reduzido, posicoes, usuarioId]);

  return {
    ativa: ativa || saindo,
    /** Os colegas estão saindo: os Enfeites deles somem junto. */
    saindo,
    atuacoes,
    portaAberta,
    // A saída é curta e a troca já está a caminho: não há o que pular.
    pular: saindo ? () => {} : encerrar,
  };
}
