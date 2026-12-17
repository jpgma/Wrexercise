import { RefreshCw, Timer, X } from "lucide-react";
import { type ReactNode, useEffect, useRef, useState } from "react";
import { duracaoMaximaS, duracaoMinimaS } from "./prepararVideo";
import {
  ContagemTimer,
  proximoTimer,
  type SegundosTimer,
  TrilhoTimer,
  useBipe,
  useSeguraParaTimer,
} from "./TimerCamera";

type Modo = "Foto" | "Video";

/** Onde o aparelho estava na captura, pela geolocalização do navegador (ADR 0061). */
export type LocalCaptura = { latitude: number; longitude: number };

type CameraEvidenciaProps = {
  aberta: boolean;
  /** O autor quer mostrar o local: a câmera pede a geolocalização enquanto está aberta (ADR 0061). */
  pedirLocalizacao: boolean;
  onFechar: () => void;
  /** A foto capturada, ainda sem processar; quem recebe prepara como as da galeria. */
  onFoto: (arquivo: File, local: LocalCaptura | null) => void;
  /** O vídeo gravado (WebM ou MP4, conforme o navegador) e o instante em que a gravação começou. */
  onVideo: (
    arquivo: File,
    iniciadoEm: Date,
    local: LocalCaptura | null,
  ) => void;
  /** Só foto, sem o botão de vídeo (a foto da pose do IMITA EU!, decisão 0094). */
  somenteFoto?: boolean;
  /** Abre na câmera frontal: a pose é uma selfie. */
  frontalInicial?: boolean;
  /**
   * Algo por cima da imagem da câmera, como a pose a imitar. Não entra na foto. A função recebe se a câmera é a
   * frontal, cuja imagem aparece espelhada.
   */
  sobreposicao?: ReactNode | ((frontal: boolean) => ReactNode);
};

/**
 * Câmera dentro do aplicativo (ADR 0058). Abrir o aplicativo de câmera do sistema tira o PWA da tela, e o
 * Android pode encerrá-lo nesse meio-tempo: a foto voltava para uma página que já não existia.
 */
export function CameraEvidencia({ aberta, ...props }: CameraEvidenciaProps) {
  if (!aberta) return null;
  return <Camera {...props} />;
}

/** `mediaDevices` só existe em contexto seguro (HTTPS ou localhost). */
function temCamera(): boolean {
  return typeof navigator.mediaDevices?.getUserMedia === "function";
}

function podeGravar(): boolean {
  return typeof MediaRecorder !== "undefined";
}

function mensagemDeErro(error: unknown): string {
  const nome = error instanceof DOMException ? error.name : "";
  if (nome === "NotAllowedError" || nome === "SecurityError") {
    return "Sem permissão para usar a câmera ou o microfone. Libere o acesso nas configurações do navegador ou use a Galeria.";
  }
  if (nome === "NotFoundError" || nome === "OverconstrainedError") {
    return "Nenhuma câmera encontrada neste aparelho. Use a Galeria.";
  }
  if (nome === "NotReadableError") {
    return "A câmera está em uso por outro aplicativo. Feche-o e tente de novo, ou use a Galeria.";
  }
  return "Não foi possível abrir a câmera. Use a Galeria.";
}

/** MP4 quando o navegador grava assim (Safari); senão WebM. A conversão depois uniformiza tudo em MP4. */
function formatoDeGravacao(): { mimeType?: string; extensao: string } {
  const opcoes = [
    { mimeType: "video/mp4;codecs=avc1,mp4a", extensao: ".mp4" },
    { mimeType: "video/mp4", extensao: ".mp4" },
    { mimeType: "video/webm;codecs=vp8,opus", extensao: ".webm" },
    { mimeType: "video/webm", extensao: ".webm" },
  ];
  return (
    opcoes.find(({ mimeType }) => MediaRecorder.isTypeSupported(mimeType)) ?? {
      extensao: ".webm",
    }
  );
}

function capturarQuadro(video: HTMLVideoElement): Promise<Blob | null> {
  const canvas = document.createElement("canvas");
  canvas.width = video.videoWidth;
  canvas.height = video.videoHeight;
  const ctx = canvas.getContext("2d");
  if (!ctx || canvas.width === 0) return Promise.resolve(null);
  ctx.drawImage(video, 0, 0);
  return new Promise((resolve) => canvas.toBlob(resolve, "image/jpeg", 0.92));
}

function formatarSegundos(total: number) {
  return `${Math.floor(total / 60)}:${String(total % 60).padStart(2, "0")}`;
}

type Gravacao = {
  recorder: MediaRecorder;
  iniciadoEm: Date;
  extensao: string;
  partes: Blob[];
};

/** Quanto a foto espera pela primeira posição do aparelho antes de seguir sem local. */
const esperaMaximaLocalMs = 6000;

/**
 * A última posição do aparelho enquanto a câmera está aberta. A foto da câmera não tem EXIF: sem isso, ela
 * nunca teria local. Sem permissão ou sem sinal, fica `null` e a captura segue sem local. O GPS desliga ao
 * fechar a câmera.
 *
 * A primeira posição do GPS pode levar vários segundos, e a foto costuma sair antes disso. Por isso a
 * posição aproximada (rede) é pedida logo de início, e `aguardar` espera a primeira posição por um tempo
 * curto. O vídeo não precisa esperar: dura pelo menos 2 segundos e pega a posição no fim.
 */
function useLocalAtual(ativo: boolean) {
  const local = useRef<LocalCaptura | null>(null);
  // `false` quando não há como obter a posição (sem permissão, sem suporte): ninguém espera à toa.
  const disponivel = useRef(ativo);
  const esperando = useRef(new Set<(valor: LocalCaptura | null) => void>());

  useEffect(() => {
    const avisar = () => {
      esperando.current.forEach((resolver) => resolver(local.current));
      esperando.current.clear();
    };
    if (!ativo || !("geolocation" in navigator)) {
      disponivel.current = false;
      avisar();
      return;
    }
    disponivel.current = true;
    const guardar = ({ coords }: GeolocationPosition, precisa: boolean) => {
      // A posição aproximada não substitui a do GPS.
      if (!precisa && local.current) return;
      local.current = {
        latitude: coords.latitude,
        longitude: coords.longitude,
      };
      avisar();
    };
    const falhar = (error: GeolocationPositionError) => {
      if (error.code === error.PERMISSION_DENIED) {
        disponivel.current = false;
        avisar();
      }
    };
    navigator.geolocation.getCurrentPosition(
      (posicao) => guardar(posicao, false),
      falhar,
      { enableHighAccuracy: false, maximumAge: 5 * 60_000 },
    );
    const id = navigator.geolocation.watchPosition(
      (posicao) => guardar(posicao, true),
      falhar,
      { enableHighAccuracy: true, maximumAge: 60_000 },
    );
    return () => {
      navigator.geolocation.clearWatch(id);
      avisar();
    };
  }, [ativo]);

  /** A posição atual; sem ela ainda, espera a primeira por até `esperaMaximaLocalMs`. */
  const aguardar = () => {
    if (local.current || !disponivel.current) {
      return Promise.resolve(local.current);
    }
    return new Promise<LocalCaptura | null>((resolver) => {
      const terminar = (valor: LocalCaptura | null) => {
        clearTimeout(limite);
        esperando.current.delete(terminar);
        resolver(valor);
      };
      const limite = setTimeout(() => terminar(null), esperaMaximaLocalMs);
      esperando.current.add(terminar);
    });
  };

  return { local, aguardar };
}

function Camera({
  pedirLocalizacao,
  onFechar,
  onFoto,
  onVideo,
  somenteFoto = false,
  frontalInicial = false,
  sobreposicao,
}: Omit<CameraEvidenciaProps, "aberta">) {
  const { local, aguardar: aguardarLocal } = useLocalAtual(pedirLocalizacao);
  const [buscandoLocal, setBuscandoLocal] = useState(false);
  const dialogRef = useRef<HTMLDialogElement>(null);
  const videoRef = useRef<HTMLVideoElement>(null);
  const streamRef = useRef<MediaStream | null>(null);
  const gravacao = useRef<Gravacao | null>(null);
  const [modo, setModo] = useState<Modo>("Foto");
  const [frontal, setFrontal] = useState(frontalInicial);
  const [pronta, setPronta] = useState(false);
  const [erro, setErro] = useState<string | null>(() =>
    temCamera() ? null : mensagemDeErro(null),
  );
  const [capturando, setCapturando] = useState(false);
  const [segundos, setSegundos] = useState<number | null>(null);
  const [timer, setTimer] = useState<SegundosTimer>(0);
  const [contagem, setContagem] = useState<number | null>(null);
  const [flash, setFlash] = useState(false);
  const { preparar: prepararSom, bipe } = useBipe();

  useEffect(() => {
    const dialog = dialogRef.current;
    if (dialog && !dialog.open) dialog.showModal();
  }, []);

  useEffect(() => {
    let cancelado = false;
    if (!temCamera()) return;

    navigator.mediaDevices
      .getUserMedia({
        video: {
          facingMode: frontal ? "user" : "environment",
          width: { ideal: 1920 },
          height: { ideal: 1080 },
        },
        // O microfone só é pedido para gravar vídeo.
        audio: modo === "Video",
      })
      .then((obtido) => {
        if (cancelado) {
          obtido.getTracks().forEach((track) => track.stop());
          return;
        }
        streamRef.current = obtido;
        const video = videoRef.current;
        if (video) {
          video.srcObject = obtido;
          void video.play().catch(() => undefined);
        }
        setErro(null);
      })
      .catch((error: unknown) => {
        if (!cancelado) setErro(mensagemDeErro(error));
      });

    // A luz da câmera só apaga quando todas as faixas param.
    return () => {
      cancelado = true;
      gravacao.current?.recorder.stop();
      gravacao.current = null;
      streamRef.current?.getTracks().forEach((track) => track.stop());
      streamRef.current = null;
    };
  }, [frontal, modo]);

  // Contagem da gravação; para sozinha no limite.
  useEffect(() => {
    if (segundos === null) return;
    if (segundos >= duracaoMaximaS) {
      gravacao.current?.recorder.stop();
      return;
    }
    const proximo = setTimeout(
      () => setSegundos((atual) => (atual === null ? null : atual + 1)),
      1000,
    );
    return () => clearTimeout(proximo);
  }, [segundos]);

  // Contagem do timer: um bipe por segundo; no zero, bipe agudo e o disparo.
  useEffect(() => {
    if (contagem === null) return;
    bipe("curto");
    const proximo = setTimeout(() => {
      if (contagem > 1) {
        setContagem(contagem - 1);
        return;
      }
      bipe("final");
      setContagem(null);
      if (modo === "Foto") void fotografar();
      else iniciarGravacao();
    }, 1000);
    return () => clearTimeout(proximo);
    // eslint-disable-next-line react-hooks/exhaustive-deps -- só a contagem reinicia o relógio
  }, [contagem]);

  // O clarão da foto some sozinho.
  useEffect(() => {
    if (!flash) return;
    const fim = setTimeout(() => setFlash(false), 60);
    return () => clearTimeout(fim);
  }, [flash]);

  async function fotografar() {
    const video = videoRef.current;
    if (!video || capturando) return;
    setCapturando(true);
    const foto = await capturarQuadro(video);
    if (!foto) {
      setCapturando(false);
      setErro("Não foi possível tirar a foto. Tente de novo ou use a Galeria.");
      return;
    }
    setFlash(true);
    // O quadro já foi capturado; só falta a posição, se ainda não chegou.
    setBuscandoLocal(local.current === null && pedirLocalizacao);
    const posicao = await aguardarLocal();
    setBuscandoLocal(false);
    setCapturando(false);
    onFoto(
      new File([foto], `camera-${Date.now()}.jpg`, { type: "image/jpeg" }),
      posicao,
    );
  }

  function iniciarGravacao() {
    const stream = streamRef.current;
    if (!stream || gravacao.current) return;
    const { mimeType, extensao } = formatoDeGravacao();
    let recorder: MediaRecorder;
    try {
      recorder = new MediaRecorder(stream, {
        mimeType,
        videoBitsPerSecond: 2_500_000,
        audioBitsPerSecond: 96_000,
      });
    } catch {
      setErro("Não foi possível gravar vídeo neste navegador. Use a Galeria.");
      return;
    }

    const atual: Gravacao = {
      recorder,
      iniciadoEm: new Date(),
      extensao,
      partes: [],
    };
    recorder.ondataavailable = (event) => {
      if (event.data.size > 0) atual.partes.push(event.data);
    };
    recorder.onstop = () => {
      setSegundos(null);
      // Desmontagem (fechar, trocar de câmera): nada é entregue.
      if (gravacao.current !== atual) return;
      gravacao.current = null;
      const tipo = recorder.mimeType || "video/webm";
      onVideo(
        new File(atual.partes, `camera-${Date.now()}${atual.extensao}`, {
          type: tipo.split(";")[0],
        }),
        atual.iniciadoEm,
        local.current,
      );
    };
    gravacao.current = atual;
    recorder.start(1000);
    setSegundos(0);
  }

  function pararGravacao() {
    // Menos de 2 segundos o servidor recusa; a contagem continua até lá.
    if (segundos !== null && segundos < duracaoMinimaS) return;
    gravacao.current?.recorder.stop();
  }

  const gravando = segundos !== null;
  const contando = contagem !== null;
  const bloqueada = !pronta || erro !== null;

  /** Dispara agora (0) ou depois da contagem. */
  function disparar(espera: number) {
    if (bloqueada || capturando || contando || gravando) return;
    if (espera > 0) setContagem(espera);
    else if (modo === "Foto") void fotografar();
    else iniciarGravacao();
  }

  const segura = useSeguraParaTimer({
    permitido: !bloqueada && !capturando && !contando && !gravando,
    onToque: () => (gravando ? pararGravacao() : disparar(timer)),
    onTimer: disparar,
    onApertar: prepararSom,
  });

  return (
    <dialog
      ref={dialogRef}
      aria-label="Câmera"
      onCancel={(event) => {
        event.preventDefault();
        if (contando) setContagem(null);
        else if (!gravando) onFechar();
      }}
      className="m-0 h-dvh max-h-none w-dvw max-w-none overflow-hidden bg-lightbox p-0 text-on-lightbox backdrop:bg-lightbox"
    >
      <video
        ref={videoRef}
        muted
        playsInline
        onLoadedData={() => setPronta(true)}
        className={`h-full w-full object-contain ${frontal ? "-scale-x-100" : ""}`}
      />
      {typeof sobreposicao === "function"
        ? sobreposicao(frontal)
        : sobreposicao}

      {erro && (
        <div
          role="alert"
          className="absolute inset-0 grid place-items-center px-8 text-center text-sm"
        >
          <p>{erro}</p>
        </div>
      )}
      {!erro && !pronta && (
        <p
          role="status"
          className="absolute inset-0 grid place-items-center text-sm text-on-lightbox/80"
        >
          Abrindo a câmera…
        </p>
      )}
      <div
        aria-hidden="true"
        className={`pointer-events-none absolute inset-0 bg-on-lightbox motion-reduce:hidden ${flash ? "opacity-80" : "opacity-0 transition-opacity duration-300"}`}
      />
      {contagem !== null && (
        <ContagemTimer
          restante={contagem}
          onCancelar={() => setContagem(null)}
        />
      )}
      {buscandoLocal && (
        <p
          role="status"
          className="absolute inset-x-0 top-1/2 mx-auto w-fit -translate-y-1/2 rounded-full bg-lightbox/70 px-4 py-2 text-sm"
        >
          Buscando o local…
        </p>
      )}

      <div className="absolute inset-x-0 top-0 flex items-center justify-between px-3 pt-[max(env(safe-area-inset-top),0.75rem)]">
        <span
          role="timer"
          aria-live="off"
          className={`rounded-full px-3 py-1 font-score text-lg tabular-nums ${gravando ? "bg-danger text-on-lightbox" : "invisible"}`}
        >
          {formatarSegundos(duracaoMaximaS - (segundos ?? 0))}
        </span>
        <button
          type="button"
          onClick={onFechar}
          disabled={gravando || contando}
          aria-label="Fechar câmera"
          className="grid size-12 place-items-center rounded-full bg-lightbox/50 tap hover:bg-lightbox/80 disabled:opacity-40"
        >
          <X aria-hidden="true" className="size-6" />
        </button>
      </div>

      <div className="absolute inset-x-0 bottom-0 bg-linear-to-t from-lightbox/80 to-transparent pt-10 pb-[max(env(safe-area-inset-bottom),1.5rem)]">
        {podeGravar() && !somenteFoto && (
          <div
            role="radiogroup"
            aria-label="Modo da câmera"
            // A trilha do timer sobe por cima dos botões enquanto o obturador está apertado.
            className={`mb-4 flex justify-center gap-2 text-sm font-semibold ${segura.segurando ? "invisible" : ""}`}
          >
            {(["Foto", "Video"] as const).map((opcao) => (
              <button
                key={opcao}
                type="button"
                role="radio"
                aria-checked={modo === opcao}
                disabled={gravando || contando}
                onClick={() => {
                  if (modo === opcao) return;
                  setPronta(false);
                  setModo(opcao);
                }}
                className={`h-11 rounded-full px-4 ${modo === opcao ? "bg-on-lightbox text-lightbox" : "bg-lightbox/50"}`}
              >
                {opcao === "Foto" ? "Foto" : "Vídeo"}
              </button>
            ))}
          </div>
        )}
        <div className="flex items-center justify-center gap-10">
          <button
            type="button"
            onClick={() => {
              prepararSom();
              setTimer(proximoTimer);
            }}
            disabled={gravando || contando}
            aria-label={
              timer === 0 ? "Timer: desligado" : `Timer: ${timer} segundos`
            }
            className={`relative grid size-12 place-items-center rounded-full tap disabled:opacity-40 ${timer === 0 ? "bg-lightbox/50 hover:bg-lightbox/80" : "bg-on-lightbox text-lightbox"}`}
          >
            <Timer aria-hidden="true" className="size-6" />
            {timer !== 0 && (
              <span
                aria-hidden="true"
                className="absolute -top-1 -right-1 grid h-5 min-w-5 place-items-center rounded-full bg-danger px-1 font-score text-xs text-on-lightbox tabular-nums"
              >
                {timer}
              </span>
            )}
          </button>
          <div className="relative">
            {segura.segurando && (
              <TrilhoTimer fracao={segura.fracao} parada={segura.parada} />
            )}
            {modo === "Foto" ? (
              <button
                type="button"
                {...segura.handlers}
                disabled={bloqueada || capturando || contando}
                aria-label="Tirar foto"
                className="block size-18 touch-none rounded-full border-4 border-on-lightbox bg-on-lightbox/30 tap select-none disabled:opacity-40 [-webkit-touch-callout:none]"
              />
            ) : (
              <button
                type="button"
                {...segura.handlers}
                disabled={bloqueada || contando}
                aria-label={gravando ? "Parar gravação" : "Gravar vídeo"}
                className="grid size-18 touch-none place-items-center rounded-full border-4 border-on-lightbox tap select-none disabled:opacity-40 [-webkit-touch-callout:none]"
              >
                <span
                  aria-hidden="true"
                  className={`bg-danger transition-all ${gravando ? "size-7 rounded-md" : "size-12 rounded-full"}`}
                />
              </button>
            )}
          </div>
          <button
            type="button"
            onClick={() => {
              setPronta(false);
              setFrontal((atual) => !atual);
            }}
            disabled={gravando || contando || (erro !== null && !frontal)}
            aria-label={
              frontal ? "Usar câmera traseira" : "Usar câmera frontal"
            }
            className="grid size-12 place-items-center rounded-full bg-lightbox/50 tap hover:bg-lightbox/80 disabled:opacity-40"
          >
            <RefreshCw aria-hidden="true" className="size-6" />
          </button>
        </div>
      </div>
    </dialog>
  );
}
