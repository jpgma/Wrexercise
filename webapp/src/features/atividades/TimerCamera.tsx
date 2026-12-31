import {
  type MouseEvent,
  type PointerEvent,
  useEffect,
  useRef,
  useState,
} from "react";

/** Os segundos do timer da câmera; 0 é desligado. */
export type SegundosTimer = 0 | 3 | 5 | 10;

const ciclosDoTimer: readonly SegundosTimer[] = [0, 3, 5, 10];

/** O valor seguinte do botão do timer: desligado, 3, 5, 10 e de volta a desligado. */
export function proximoTimer(atual: SegundosTimer): SegundosTimer {
  return (
    ciclosDoTimer[(ciclosDoTimer.indexOf(atual) + 1) % ciclosDoTimer.length] ??
    0
  );
}

/** Onde cada parada fica na trilha, de 0 (embaixo, no botão) a 1 (no alto). */
const paradas: readonly { segundos: 3 | 5 | 10; posicao: number }[] = [
  { segundos: 3, posicao: 0.3 },
  { segundos: 5, posicao: 0.5 },
  { segundos: 10, posicao: 1 },
];

/** Quanto o dedo precisa subir para chegar ao alto da trilha. */
const alturaDaTrilhaPx = 180;
/** Quanto antes da parada o dedo já a escolhe. */
const folga = 0.1;
/** Quanto tempo o botão fica apertado até a trilha subir. */
const segurarMs = 350;

function paradaDaFracao(fracao: number): SegundosTimer {
  let escolhida: SegundosTimer = 0;
  for (const { segundos, posicao } of paradas) {
    if (fracao >= posicao - folga) escolhida = segundos;
  }
  return escolhida;
}

type SeguraParaTimerOpcoes = {
  /** Se o botão aceita segurar. Tocar sempre funciona. */
  permitido: boolean;
  /** Toque curto ou teclado. */
  onToque: () => void;
  /** Soltou numa parada da trilha. */
  onTimer: (segundos: 3 | 5 | 10) => void;
  /** Avisa que o botão foi apertado (para liberar o som no iOS). */
  onApertar?: () => void;
};

/**
 * Segurar o botão do obturador faz subir a trilha do timer: arrastar para cima escolhe 3, 5 ou 10 s, e soltar
 * dispara. Soltar abaixo de 3 s cancela. O toque curto e o teclado passam pelo `onClick`.
 */
export function useSeguraParaTimer({
  permitido,
  onToque,
  onTimer,
  onApertar,
}: SeguraParaTimerOpcoes) {
  const [segurando, setSegurando] = useState(false);
  const [fracao, setFracao] = useState(0);
  const inicioY = useRef(0);
  const espera = useRef<ReturnType<typeof setTimeout> | null>(null);
  const longo = useRef(false);
  const parada = useRef<SegundosTimer>(0);
  const suprimirClique = useRef(false);

  function limparEspera() {
    if (espera.current !== null) clearTimeout(espera.current);
    espera.current = null;
  }

  useEffect(() => limparEspera, []);

  function encerrar() {
    limparEspera();
    longo.current = false;
    parada.current = 0;
    setSegurando(false);
    setFracao(0);
  }

  function aoApertar(event: PointerEvent<HTMLButtonElement>) {
    onApertar?.();
    if (!permitido || (event.pointerType === "mouse" && event.button !== 0)) {
      return;
    }
    event.currentTarget.setPointerCapture(event.pointerId);
    inicioY.current = event.clientY;
    parada.current = 0;
    limparEspera();
    espera.current = setTimeout(() => {
      longo.current = true;
      setSegurando(true);
      navigator.vibrate?.(10);
    }, segurarMs);
  }

  function aoMover(event: PointerEvent<HTMLButtonElement>) {
    if (!longo.current) return;
    const nova = Math.min(
      1,
      Math.max(0, (inicioY.current - event.clientY) / alturaDaTrilhaPx),
    );
    setFracao(nova);
    const escolhida = paradaDaFracao(nova);
    if (escolhida !== parada.current) {
      parada.current = escolhida;
      navigator.vibrate?.(10);
    }
  }

  function aoSoltar() {
    const foiLongo = longo.current;
    const escolhida = parada.current;
    encerrar();
    if (!foiLongo) return;
    // O `click` que o navegador manda logo depois de soltar não é um toque.
    suprimirClique.current = true;
    setTimeout(() => {
      suprimirClique.current = false;
    }, 100);
    if (escolhida !== 0) onTimer(escolhida);
  }

  function aoClicar(event: MouseEvent<HTMLButtonElement>) {
    if (suprimirClique.current) {
      event.preventDefault();
      return;
    }
    onToque();
  }

  return {
    segurando,
    fracao,
    parada: paradaDaFracao(fracao),
    handlers: {
      onPointerDown: aoApertar,
      onPointerMove: aoMover,
      onPointerUp: aoSoltar,
      onPointerCancel: encerrar,
      onClick: aoClicar,
      onContextMenu: (event: MouseEvent) => event.preventDefault(),
    },
  };
}

/** A trilha que sobe do obturador enquanto ele está apertado. Só visual: o botão do timer é o caminho acessível. */
export function TrilhoTimer({
  fracao,
  parada,
}: {
  fracao: number;
  parada: SegundosTimer;
}) {
  return (
    <div
      aria-hidden="true"
      className="pointer-events-none absolute bottom-full left-1/2 mb-3 w-14 -translate-x-1/2"
      style={{ height: alturaDaTrilhaPx }}
    >
      <div className="absolute inset-y-0 left-1/2 w-1.5 -translate-x-1/2 rounded-full bg-lightbox/60" />
      <div
        className="absolute bottom-0 left-1/2 w-1.5 -translate-x-1/2 rounded-full bg-on-lightbox"
        style={{ height: `${fracao * 100}%` }}
      />
      {paradas.map(({ segundos, posicao }) => (
        <span
          key={segundos}
          className={`absolute left-1/2 grid h-9 min-w-11 -translate-x-1/2 translate-y-1/2 place-items-center rounded-full px-2 font-score text-lg tabular-nums transition-colors ${parada === segundos ? "bg-on-lightbox text-lightbox" : "bg-lightbox/70 text-on-lightbox"}`}
          style={{ bottom: `${posicao * 100}%` }}
        >
          {segundos}s
        </span>
      ))}
    </div>
  );
}

/** A contagem grande no meio da tela. Tocar em qualquer lugar cancela. */
export function ContagemTimer({
  restante,
  onCancelar,
}: {
  restante: number;
  onCancelar: () => void;
}) {
  return (
    <button
      type="button"
      onClick={onCancelar}
      aria-label="Cancelar o timer"
      className="absolute inset-0 z-20 grid place-items-center bg-lightbox/40 text-on-lightbox"
    >
      <span
        key={restante}
        role="timer"
        aria-live="assertive"
        className="animate-pop font-score text-[10rem] leading-none tabular-nums motion-reduce:animate-none"
      >
        {restante}
      </span>
      <span className="absolute inset-x-0 bottom-[30%] text-center text-sm">
        Toque para cancelar
      </span>
    </button>
  );
}

/** Os bipes da contagem. O som só liga depois de um toque, por isso `preparar` roda no toque. */
export function useBipe() {
  const contexto = useRef<AudioContext | null>(null);

  useEffect(
    () => () => {
      void contexto.current?.close().catch(() => undefined);
      contexto.current = null;
    },
    [],
  );

  function preparar() {
    try {
      if (typeof AudioContext === "undefined") return;
      contexto.current ??= new AudioContext();
      if (contexto.current.state === "suspended") {
        void contexto.current.resume().catch(() => undefined);
      }
    } catch {
      // Sem som: a contagem continua na tela.
    }
  }

  function bipe(tipo: "curto" | "final") {
    const ctx = contexto.current;
    if (!ctx || ctx.state !== "running") return;
    try {
      const final = tipo === "final";
      const duracao = final ? 0.15 : 0.08;
      const osc = ctx.createOscillator();
      const ganho = ctx.createGain();
      osc.frequency.value = final ? 1320 : 880;
      const agora = ctx.currentTime;
      ganho.gain.setValueAtTime(0.0001, agora);
      ganho.gain.exponentialRampToValueAtTime(0.25, agora + 0.01);
      ganho.gain.exponentialRampToValueAtTime(0.0001, agora + duracao);
      osc.connect(ganho).connect(ctx.destination);
      osc.start(agora);
      osc.stop(agora + duracao + 0.02);
    } catch {
      // Sem som: a contagem continua na tela.
    }
  }

  return { preparar, bipe };
}
