import { useEffect, useRef, useState } from "react";
import { useSessao } from "@/features/autenticacao";
import { useReacoes } from "@/features/reacoes";
import { getErrorMessage } from "@/services/api";
import { FotoRotulada, HoraDaPose } from "./HoraDaPose";
import { formatarPrazoCurto, primeiroNome } from "./textosCartas";
import {
  type SituacaoPose,
  type SituacaoTreinoPose,
  urlEvidencia,
  useEscolherFotoAlbum,
  usePoseDaAtividade,
  useVotarPose,
} from "./useConvocacoes";

const seloPose: Record<
  SituacaoPose | SituacaoTreinoPose,
  { texto: string; classe: string }
> = {
  SemPose: {
    texto: "Falta a pose",
    classe: "bg-warning-soft text-on-warning-soft",
  },
  PoseFaltou: { texto: "A pose não veio", classe: "bg-danger text-surface" },
  Refazer: { texto: "Pose recusada", classe: "bg-danger text-surface" },
  Pendente: {
    texto: "Pose em avaliação",
    classe: "bg-surface-muted text-foreground",
  },
  Aprovada: { texto: "Pose aprovada", classe: "bg-success text-surface" },
  Recusada: { texto: "Pose recusada", classe: "bg-danger text-surface" },
  DiaComPose: {
    texto: "O dia já tem pose",
    classe: "bg-surface-muted text-foreground",
  },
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
 * A pose do IMITA EU! num treino (decisão 0094): a original e a imitação lado a lado e, para quem revisa,
 * "A pose vale?" — liberado só depois de avaliar o treino com 💪 ou 🤨. Quem rejeitou o treino não avalia a
 * pose. Todo dia de treino de quem participa precisa da pose (decisão 0098): sem ela, o autor vê "Falta a pose"
 * e o prazo; com a pose recusada, "Refazer a pose" uma vez; no treino sem foto de um dia que já tem a pose,
 * "O dia já tem pose". Com a pose aprovada num treino verificado, o autor escolhe a foto do
 * álbum (⭐). Fora do IMITA EU!, não mostra nada.
 */
export function PoseAtividade({
  grupoId,
  atividadeId,
  verificada = false,
}: {
  grupoId: string;
  atividadeId: string;
  /** O treino já está verificado: a pose aprovada pode ir para o álbum. */
  verificada?: boolean;
}) {
  const encontrada = usePoseDaAtividade(grupoId, atividadeId);
  const reacoes = useReacoes(atividadeId);
  const usuarioId = useSessao().data?.id;
  const votar = useVotarPose(grupoId, atividadeId);
  const escolher = useEscolherFotoAlbum(
    grupoId,
    encontrada?.convocacao.id ?? "",
  );
  const [tirando, setTirando] = useState(false);
  // "A pose vale?" destrava com a reação ao treino: os botões sobem para a tela, senão a fila de
  // avaliação parece ter parado.
  const voto = useRef<HTMLDivElement>(null);
  const reacaoAtual = reacoes.data?.suaReacao;
  const reacaoAnterior = useRef(reacaoAtual);
  useEffect(() => {
    const destravou =
      reacaoAnterior.current === null &&
      (reacaoAtual === "Kudos" || reacaoAtual === "Suspeito");
    reacaoAnterior.current = reacaoAtual;
    if (!destravou) return;
    const reduzir = window.matchMedia(
      "(prefers-reduced-motion: reduce)",
    ).matches;
    voto.current?.scrollIntoView({
      behavior: reduzir ? "auto" : "smooth",
      block: "end",
    });
  }, [reacaoAtual]);
  if (!encontrada) return null;

  const { convocacao: c, treino, pose } = encontrada;
  const autorId = treino?.usuarioId ?? pose?.usuarioId;
  const autor = c.participantes.find((p) => p.usuarioId === autorId);
  const souAutor = autorId === usuarioId;
  const suaReacao = reacoes.data?.suaReacao ?? null;
  const situacao = treino?.situacao ?? pose?.situacao ?? "Pendente";
  const selo = seloPose[situacao];
  const podeVotar =
    !!pose &&
    !souAutor &&
    pose.situacao === "Pendente" &&
    pose.meuVoto === null;
  const prazoEm = treino?.prazoEm ?? null;
  // O servidor só diz SemPose ou Refazer enquanto o prazo está aberto.
  const podeTirar =
    souAutor && (situacao === "SemPose" || situacao === "Refazer");
  const noAlbum = !!pose && c.minhaFotoAlbum === pose.evidenciaId;
  const podeEscolher =
    souAutor &&
    verificada &&
    !!pose &&
    situacao === "Aprovada" &&
    c.situacao !== "Encerrada" &&
    !noAlbum;
  const nomeAutor = autor ? primeiroNome(autor.nomeExibicao) : "A pessoa";
  const daPose =
    autorId === c.anfitriaoId
      ? "a própria pose"
      : `a pose de ${primeiroNome(c.anfitriaoNome)}`;
  const ate = prazoEm ? ` até ${formatarPrazoCurto(prazoEm)}` : "";

  return (
    <section
      aria-labelledby={`pose-${atividadeId}`}
      className="card border-2 border-outline p-4"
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
        {pose
          ? `${nomeAutor} imitou ${daPose}.`
          : situacao === "DiaComPose"
            ? `${souAutor ? "Esse dia já tem a sua pose" : `Esse dia de ${nomeAutor} já tem a pose`}: esse treino não precisa de outra.`
            : situacao === "PoseFaltou"
              ? prazoEm
                ? `A pose desse treino não veio. Outro treino${ate} ainda salva o dia.`
                : `${nomeAutor} não mandou a pose desse dia a tempo.`
              : `Falta a pose do dia: dá pra tirar nesse treino${ate}.`}
      </p>

      <div className="mt-3 grid grid-cols-2 gap-2">
        {c.referenciaUrl && (
          <FotoRotulada
            rotulo="Original"
            url={`${c.referenciaUrl}/miniatura`}
          />
        )}
        {pose && (
          <FotoRotulada
            rotulo={noAlbum ? "⭐ Imitação" : "Imitação"}
            url={urlEvidencia(pose.atividadeId, pose.evidenciaId)}
            destaque={noAlbum}
          />
        )}
      </div>

      {pose && (
        <p className="mt-2 text-xs text-muted tabular-nums">
          ✅ {pose.vale} · ❌ {pose.naoVale}
          {pose.situacao === "Pendente" &&
            ` · ${pose.necessarios === 1 ? "1 “Não vale” recusa" : `${pose.necessarios} “Não vale” recusam`}`}
        </p>
      )}

      {podeTirar && (
        <div className="mt-3 border-t border-border pt-3">
          {situacao === "Refazer" && (
            <p className="mb-2 text-xs text-muted">
              Dá pra refazer uma vez. Se recusarem de novo, o IMITA EU! não dá.
            </p>
          )}
          <button
            type="button"
            className="btn-primary h-11 w-full"
            onClick={() => setTirando(true)}
          >
            {situacao === "Refazer" ? "Refazer a pose" : "Tirar a foto da pose"}
            {ate}
          </button>
        </div>
      )}
      {tirando && (
        <HoraDaPose
          grupoId={grupoId}
          atividadeId={atividadeId}
          convocacao={c}
          refazer={situacao === "Refazer"}
          prazoEm={prazoEm}
          onFechar={() => setTirando(false)}
        />
      )}

      {noAlbum && souAutor && (
        <p className="mt-2 text-xs font-semibold">⭐ Essa vai pro álbum</p>
      )}
      {podeEscolher && (
        <button
          type="button"
          className="btn-secondary mt-3 h-11 w-full"
          disabled={escolher.isPending}
          onClick={() => escolher.mutate(pose.evidenciaId)}
        >
          ⭐ Essa vai pro álbum
        </button>
      )}
      {escolher.isError && (
        <p role="alert" className="form-error mt-2">
          {getErrorMessage(escolher.error)}
        </p>
      )}

      {podeVotar && (
        <div
          ref={voto}
          className="mt-3 scroll-mb-28 border-t border-border pt-3"
        >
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

      {pose && pose.meuVoto !== null && (
        <p className="mt-2 text-xs font-semibold">
          Seu voto: {pose.meuVoto ? "✅ Vale" : "❌ Não vale"}
        </p>
      )}
    </section>
  );
}
