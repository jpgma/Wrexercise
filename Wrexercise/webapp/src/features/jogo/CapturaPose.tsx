import { useState } from "react";
import {
  CameraEvidencia,
  type EvidenciaPreparada,
  FotoNaoProcessadaError,
  marcarCapturaNoApp,
  prepararEvidencia,
} from "@/features/atividades";

/**
 * A câmera do IMITA EU! (decisão 0094): só foto, na câmera frontal, e com a pose a imitar num canto. A foto sai
 * preparada como uma evidência tirada no app, com a data da captura.
 */
export function CapturaPose({
  aberta,
  referenciaUrl,
  onFechar,
  onFoto,
  onErro,
}: {
  aberta: boolean;
  /** A pose a imitar; sem ela, é quem convoca fazendo a pose. */
  referenciaUrl?: string | null;
  onFechar: () => void;
  onFoto: (foto: EvidenciaPreparada, previa: string) => void;
  onErro: (mensagem: string) => void;
}) {
  return (
    <CameraEvidencia
      aberta={aberta}
      pedirLocalizacao={false}
      somenteFoto
      frontalInicial
      sobreposicao={(frontal) =>
        referenciaUrl ? (
          <ReferenciaFantasma url={referenciaUrl} espelhada={frontal} />
        ) : null
      }
      onFechar={onFechar}
      onVideo={onFechar}
      onFoto={(arquivo) => {
        const em = new Date();
        onFechar();
        prepararEvidencia(arquivo)
          .then((preparada) => {
            const foto = marcarCapturaNoApp(preparada, em, null);
            onFoto(foto, URL.createObjectURL(foto.arquivo));
          })
          .catch((error: unknown) =>
            onErro(
              error instanceof FotoNaoProcessadaError
                ? "Não deu para preparar a foto. Tente de novo."
                : "Algo deu errado com a foto. Tente de novo.",
            ),
          );
      }}
    />
  );
}

/**
 * A pose a imitar, no canto da câmera: tocar aumenta ou diminui. Não entra na foto. Na câmera frontal, a imagem
 * da câmera aparece espelhada, e a pose também: assim o braço levantado fica do mesmo lado.
 */
function ReferenciaFantasma({
  url,
  espelhada,
}: {
  url: string;
  espelhada: boolean;
}) {
  const [grande, setGrande] = useState(false);
  return (
    <button
      type="button"
      onClick={() => setGrande((atual) => !atual)}
      aria-label={grande ? "Diminuir a pose" : "Aumentar a pose"}
      aria-pressed={grande}
      className={`absolute top-[max(calc(env(safe-area-inset-top)+4.5rem),5rem)] left-3 overflow-hidden rounded-xl border-2 border-on-lightbox/80 bg-lightbox/40 tap transition-[width] duration-200 motion-reduce:transition-none ${grande ? "w-44" : "w-24"}`}
    >
      <img
        src={`${url}/miniatura`}
        alt=""
        className={`aspect-[3/4] w-full object-cover opacity-85 ${espelhada ? "-scale-x-100" : ""}`}
      />
      <span className="absolute inset-x-0 bottom-0 bg-lightbox/70 py-0.5 text-center text-2xs font-semibold uppercase">
        A pose
      </span>
    </button>
  );
}
