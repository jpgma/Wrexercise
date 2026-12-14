import { Camera, X } from "lucide-react";
import { useEffect, useState } from "react";
import {
  type EvidenciaPreparada,
  anexarEvidencia,
} from "@/features/atividades";
import { useSessao } from "@/features/autenticacao";
import { CapturaPose } from "./CapturaPose";
import { FotoRotulada } from "./HoraDaPose";
import { primeiroNome } from "./textosCartas";
import {
  useDiaJaTemPose,
  useImitaEuAberto,
  useRegistrarFotoPose,
} from "./useConvocacoes";

/** A foto da pose tirada no registro do treino, antes de enviar. */
export type FotoPoseRegistro = {
  preparada: EvidenciaPreparada;
  previa: string;
};

/**
 * A pose no registro do treino (decisões 0094 e 0098): no IMITA EU!, todo dia de treino precisa da foto da pose.
 * Ela vai junto com o treino, em "Terminar treino" ou "Já treinei", como evidência no prazo. Com a pose do dia já
 * enviada, só avisa que não precisa de outra. Sem IMITA EU! aberto para esse treino, não mostra nada.
 */
export function PoseNoRegistro({
  grupoId,
  inicio,
  foto,
  onFoto,
}: {
  grupoId: string;
  /** O início do treino: só entra no IMITA EU! o treino que começou no prazo da Convocação. */
  inicio?: Date;
  foto: FotoPoseRegistro | null;
  onFoto: (foto: FotoPoseRegistro | null) => void;
}) {
  const convocacao = useImitaEuAberto(grupoId, inicio);
  const diaJaTemPose = useDiaJaTemPose(grupoId, inicio) === true;
  const usuarioId = useSessao().data?.id;
  const [camera, setCamera] = useState(false);
  const [erro, setErro] = useState<string | null>(null);

  // Sem IMITA EU! para esse treino (por exemplo, mudou a data), ou com a pose do dia já enviada, a foto não vai.
  const semPose = (convocacao === null || diaJaTemPose) && foto !== null;
  useEffect(() => {
    if (semPose) onFoto(null);
  }, [semPose, onFoto]);
  useEffect(
    () => () => {
      if (foto) URL.revokeObjectURL(foto.previa);
    },
    [foto],
  );
  if (!convocacao) return null;
  const c = convocacao;

  if (diaJaTemPose)
    return (
      <p className="mt-6 rounded-2xl border-2 border-outline bg-surface p-3 text-sm">
        <strong className="font-semibold">IMITA EU! 📸</strong>{" "}
        <span className="text-muted">
          · esse dia já tem a sua pose ✅ Não precisa de outra.
        </span>
      </p>
    );

  return (
    <section
      aria-labelledby="pose-registro"
      className="mt-6 rounded-2xl border-2 border-outline bg-surface p-3"
    >
      <h2 id="pose-registro" className="text-sm font-semibold">
        IMITA EU! 📸{" "}
        <span className="font-normal text-muted">
          · todo dia de treino precisa da pose
        </span>
      </h2>
      <p className="mt-1 text-xs text-muted">
        {c.anfitriaoId === usuarioId ? (
          "Faz a sua pose de novo."
        ) : (
          <>
            Imita a pose de <strong>{primeiroNome(c.anfitriaoNome)}</strong>.
          </>
        )}{" "}
        Uma por dia de treino: sem ela, o IMITA EU! não dá.
      </p>
      <div className="mt-2 grid grid-cols-2 gap-2">
        <FotoRotulada rotulo="Original" url={`${c.referenciaUrl}/miniatura`} />
        {foto ? (
          <div className="relative">
            <FotoRotulada rotulo="Você" url={foto.previa} />
            <button
              type="button"
              aria-label="Tirar a pose de novo"
              className="absolute top-1 right-1 grid size-11 place-items-center rounded-full bg-scrim text-on-lightbox tap"
              onClick={() => {
                onFoto(null);
                setCamera(true);
              }}
            >
              <X aria-hidden="true" className="size-5" />
            </button>
          </div>
        ) : (
          <button
            type="button"
            onClick={() => setCamera(true)}
            className="grid aspect-[3/4] place-items-center rounded-xl border-2 border-dashed border-outline bg-surface-muted text-sm font-semibold tap"
          >
            <span className="flex flex-col items-center gap-2">
              <Camera aria-hidden="true" className="size-8" />
              Tirar a foto da pose
            </span>
          </button>
        )}
      </div>
      {erro && (
        <p role="alert" className="input-error mt-2">
          {erro}
        </p>
      )}
      <CapturaPose
        aberta={camera}
        referenciaUrl={c.referenciaUrl}
        onFechar={() => setCamera(false)}
        onFoto={(preparada, previa) => {
          setErro(null);
          onFoto({ preparada, previa });
        }}
        onErro={setErro}
      />
    </section>
  );
}

/**
 * Envia a foto da pose de um treino em duas partes: `anexar` manda a foto como evidência (no treino ao vivo,
 * antes de terminar, para entrar no prazo) e `marcar` a marca como a foto da pose, depois que o treino terminou.
 */
export function useEnviarPose(grupoId: string) {
  const convocacao = useImitaEuAberto(grupoId);
  const registrar = useRegistrarFotoPose(grupoId);
  return {
    anexar: async (atividadeId: string, foto: FotoPoseRegistro) =>
      (await anexarEvidencia(atividadeId, foto.preparada, false)).id,
    marcar: async (evidenciaId: string) => {
      if (!convocacao) return;
      await registrar.mutateAsync({ convocacaoId: convocacao.id, evidenciaId });
    },
  };
}
