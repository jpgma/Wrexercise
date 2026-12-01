import { useSessao } from "@/features/autenticacao";
import { useReacoes } from "@/features/reacoes";
import { getErrorMessage } from "@/services/api";
import { FotoRotulada } from "./HoraDaPose";
import { primeiroNome } from "./textosCartas";
import {
  type SituacaoPose,
  urlEvidencia,
  usePoseDaAtividade,
  useVotarPose,
} from "./useConvocacoes";

const seloPose: Record<SituacaoPose, { texto: string; classe: string }> = {
  Pendente: {
    texto: "Pose em avaliação",
    classe: "bg-surface-muted text-foreground",
  },
  Aprovada: { texto: "Pose aprovada", classe: "bg-success text-surface" },
  Recusada: { texto: "Pose recusada", classe: "bg-danger text-surface" },
};

/**
 * Se quem vê ainda deve "A pose vale?" neste treino (decisão 0094): reagiu com 💪 ou 🤨, não votou, e a pose
 * está em avaliação. A fila de avaliação espera esse voto antes de seguir.
 */
export function usePoseEsperaMeuVoto(grupoId: string, atividadeId: string) {
  const pose = usePoseDaAtividade(grupoId, atividadeId)?.pose;
  const suaReacao = useReacoes(atividadeId).data?.suaReacao;
  const usuarioId = useSessao().data?.id;
  return (
    !!pose &&
    pose.situacao === "Pendente" &&
    pose.meuVoto === null &&
    pose.usuarioId !== usuarioId &&
    (suaReacao === "Kudos" || suaReacao === "Suspeito")
  );
}

/**
 * A foto da pose do IMITA EU! num treino (decisão 0094): a original e a imitação lado a lado e, para quem
 * revisa, "A pose vale?" — liberado só depois de avaliar o treino com 💪 ou 🤨. Quem rejeitou o treino não
 * avalia a pose. Sem foto da pose, não mostra nada.
 */
export function PoseAtividade({
  grupoId,
  atividadeId,
}: {
  grupoId: string;
  atividadeId: string;
}) {
  const encontrada = usePoseDaAtividade(grupoId, atividadeId);
  const reacoes = useReacoes(atividadeId);
  const usuarioId = useSessao().data?.id;
  const votar = useVotarPose(grupoId, atividadeId);
  if (!encontrada) return null;

  const { convocacao: c, pose } = encontrada;
  const autor = c.participantes.find((p) => p.usuarioId === pose.usuarioId);
  const souAutor = pose.usuarioId === usuarioId;
  const suaReacao = reacoes.data?.suaReacao ?? null;
  const selo = seloPose[pose.situacao];
  const podeVotar =
    !souAutor && pose.situacao === "Pendente" && pose.meuVoto === null;

  return (
    <section
      aria-labelledby={`pose-${atividadeId}`}
      className="card mt-4 border-2 border-outline p-4"
    >
      <div className="flex items-center justify-between gap-2">
        <h2
          id={`pose-${atividadeId}`}
          className="text-lg leading-tight uppercase"
        >
          IMITA EU! 📸
        </h2>
        <span className={`chip px-2 text-xs ${selo.classe}`} aria-live="polite">
          {selo.texto}
        </span>
      </div>
      <p className="mt-1 text-sm text-muted">
        {autor ? primeiroNome(autor.nomeExibicao) : "A pessoa"} imitou a pose de{" "}
        {primeiroNome(c.anfitriaoNome)}.
      </p>

      <div className="mt-3 grid grid-cols-2 gap-2">
        {c.referenciaUrl && (
          <FotoRotulada
            rotulo="Original"
            url={`${c.referenciaUrl}/miniatura`}
          />
        )}
        <FotoRotulada
          rotulo="Imitação"
          url={urlEvidencia(pose.atividadeId, pose.evidenciaId)}
        />
      </div>

      <p className="mt-2 text-xs text-muted tabular-nums">
        ✅ {pose.vale} · ❌ {pose.naoVale}
        {pose.situacao === "Pendente" &&
          ` · ${pose.necessarios === 1 ? "1 “Não vale” recusa" : `${pose.necessarios} “Não vale” recusam`}`}
      </p>

      {podeVotar && (
        <div className="mt-3 border-t border-border pt-3">
          {suaReacao === "Rejeitar" ? (
            <p className="text-xs text-muted">
              Você rejeitou o treino: a pose não precisa do seu voto.
            </p>
          ) : (
            <>
              <p className="text-sm font-semibold">A pose vale?</p>
              {suaReacao === null && (
                <p className="mt-1 text-xs text-muted">
                  Avalie o treino primeiro ☝️ Depois, a pose.
                </p>
              )}
              <div className="mt-2 flex gap-2">
                <button
                  type="button"
                  className="btn-primary h-11 flex-1"
                  disabled={suaReacao === null || votar.isPending}
                  onClick={() => votar.mutate(true)}
                >
                  ✅ Vale!
                </button>
                <button
                  type="button"
                  className="btn-secondary h-11 flex-1"
                  disabled={suaReacao === null || votar.isPending}
                  onClick={() => votar.mutate(false)}
                >
                  ❌ Não vale
                </button>
              </div>
            </>
          )}
          {votar.isError && (
            <p role="alert" className="form-error mt-2">
              {getErrorMessage(votar.error)}
            </p>
          )}
        </div>
      )}

      {pose.meuVoto !== null && (
        <p className="mt-2 text-xs font-semibold">
          Seu voto: {pose.meuVoto ? "✅ Vale" : "❌ Não vale"}
        </p>
      )}
    </section>
  );
}
