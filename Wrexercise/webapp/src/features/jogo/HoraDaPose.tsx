import { Camera } from "lucide-react";
import { useEffect, useRef, useState } from "react";
import { Dialog } from "@/components/Dialog";
import { useToast } from "@/components/Toast";
import {
  type EvidenciaPreparada,
  anexarEvidencia,
} from "@/features/atividades";
import { useSessao } from "@/features/autenticacao";
import { getErrorMessage } from "@/services/api";
import { CapturaPose } from "./CapturaPose";
import { formatarPrazoCurto, primeiroNome } from "./textosCartas";
import {
  type Convocacao,
  useImitaEuAberto,
  useRegistrarFotoPose,
} from "./useConvocacoes";

/**
 * "Hora da pose!" (decisão 0094): no IMITA EU!, todo treino precisa da foto da pose. Quando ela não foi junto
 * com o treino, esse diálogo a pede logo depois do registro; na página do treino, manda a pose que falta ou
 * refaz a recusada. A foto vira evidência do treino e a foto da pose; tirar a foto conta como "Tô dentro!".
 * Sem IMITA EU! aberto, não mostra nada e chama `onFechar`.
 */
export function HoraDaPose({
  grupoId,
  atividadeId,
  convocacao: daAtividade,
  refazer = false,
  prazoEm,
  onFechar,
}: {
  grupoId: string;
  atividadeId: string;
  /** O IMITA EU! do treino, na página dele; sem ele, o aberto agora. */
  convocacao?: Convocacao;
  /** A pose foi recusada e esta é a única nova chance. */
  refazer?: boolean;
  /** Até quando dá para mandar a pose. */
  prazoEm?: string | null;
  onFechar: () => void;
}) {
  const imitaEuAberto = useImitaEuAberto(grupoId);
  const convocacao = daAtividade ?? imitaEuAberto;
  const [aberta, setAberta] = useState(true);
  const fechar = useRef(onFechar);
  useEffect(() => {
    fechar.current = onFechar;
  });

  // Sem IMITA EU! aberto, segue o fluxo normal: só depois de carregar, para não pular a pose.
  const semPose = convocacao === null;
  useEffect(() => {
    if (semPose) fechar.current();
  }, [semPose]);
  if (!convocacao) return null;

  return (
    <Dialog
      open={aberta}
      title="Hora da pose! 📸"
      onClose={() => {
        setAberta(false);
        onFechar();
      }}
    >
      <Conteudo
        grupoId={grupoId}
        atividadeId={atividadeId}
        convocacao={convocacao}
        refazer={refazer}
        prazoEm={prazoEm}
        onFechar={() => {
          setAberta(false);
          onFechar();
        }}
      />
    </Dialog>
  );
}

function Conteudo({
  grupoId,
  atividadeId,
  convocacao: c,
  refazer,
  prazoEm,
  onFechar,
}: {
  grupoId: string;
  atividadeId: string;
  convocacao: Convocacao;
  refazer: boolean;
  prazoEm?: string | null;
  onFechar: () => void;
}) {
  const registrar = useRegistrarFotoPose(grupoId);
  const souAnfitriao = useSessao().data?.id === c.anfitriaoId;
  const { showToast } = useToast();
  const [camera, setCamera] = useState(false);
  const [foto, setFoto] = useState<{
    preparada: EvidenciaPreparada;
    previa: string;
  } | null>(null);
  const [enviando, setEnviando] = useState(false);
  const [erro, setErro] = useState<string | null>(null);

  useEffect(
    () => () => {
      if (foto) URL.revokeObjectURL(foto.previa);
    },
    [foto],
  );

  const enviar = async () => {
    if (!foto) return;
    setEnviando(true);
    setErro(null);
    try {
      const evidencia = await anexarEvidencia(
        atividadeId,
        foto.preparada,
        false,
      );
      await registrar.mutateAsync({
        convocacaoId: c.id,
        evidenciaId: evidencia.id,
      });
      showToast("Pose enviada! Agora a galera avalia 📸");
      onFechar();
    } catch (error) {
      setErro(getErrorMessage(error));
    } finally {
      setEnviando(false);
    }
  };

  return (
    <div className="space-y-4">
      <p className="text-sm">
        {refazer ? (
          "Sua pose foi recusada: dá pra refazer uma vez. "
        ) : souAnfitriao ? (
          "Faz a sua pose de novo e tira a foto agora. "
        ) : (
          <>
            Imita a pose de <strong>{primeiroNome(c.anfitriaoNome)}</strong> e
            tira a foto agora.{" "}
          </>
        )}
        {prazoEm
          ? `Vale até ${formatarPrazoCurto(prazoEm)}.`
          : "Vale até 30 min depois do registro."}{" "}
        Todo treino precisa da pose aprovada para ganhar <strong>+30 EN</strong>
        .
      </p>

      <div className="grid grid-cols-2 gap-2">
        <FotoRotulada rotulo="Original" url={`${c.referenciaUrl}/miniatura`} />
        {foto ? (
          <FotoRotulada rotulo="Você" url={foto.previa} />
        ) : (
          <button
            type="button"
            onClick={() => setCamera(true)}
            className="grid aspect-[3/4] place-items-center rounded-xl border-2 border-dashed border-outline bg-surface-muted text-sm font-semibold tap"
          >
            <span className="flex flex-col items-center gap-2">
              <Camera aria-hidden="true" className="size-8" />
              Sua vez
            </span>
          </button>
        )}
      </div>

      {erro && (
        <p role="alert" className="form-error">
          {erro}
        </p>
      )}

      {foto ? (
        <div className="space-y-2">
          <button
            type="button"
            className="btn-primary h-12 w-full"
            disabled={enviando}
            onClick={() => void enviar()}
          >
            {enviando ? "Enviando…" : "Enviar a pose"}
          </button>
          <button
            type="button"
            className="btn-ghost w-full"
            disabled={enviando}
            onClick={() => {
              setFoto(null);
              setCamera(true);
            }}
          >
            Refazer
          </button>
        </div>
      ) : (
        <div className="space-y-2">
          <button
            type="button"
            className="btn-primary h-12 w-full"
            onClick={() => setCamera(true)}
          >
            Tirar a foto da pose
          </button>
          <button type="button" className="btn-ghost w-full" onClick={onFechar}>
            Agora não
          </button>
        </div>
      )}

      <CapturaPose
        aberta={camera}
        referenciaUrl={c.referenciaUrl}
        onFechar={() => setCamera(false)}
        onFoto={(preparada, previa) => setFoto({ preparada, previa })}
        onErro={setErro}
      />
    </div>
  );
}

/** Uma foto com a etiqueta embaixo: "Original" ou "Imitação". */
export function FotoRotulada({
  rotulo,
  url,
  destaque = false,
}: {
  rotulo: string;
  url: string;
  destaque?: boolean;
}) {
  return (
    <figure
      className={`relative overflow-hidden rounded-xl border-2 ${destaque ? "border-reward" : "border-outline"}`}
    >
      <img
        src={url}
        alt={rotulo}
        loading="lazy"
        className="aspect-[3/4] w-full bg-surface-muted object-cover"
      />
      <figcaption className="absolute inset-x-0 bottom-0 bg-scrim px-2 py-1 text-center text-xs font-semibold text-on-lightbox uppercase">
        {rotulo}
      </figcaption>
    </figure>
  );
}
