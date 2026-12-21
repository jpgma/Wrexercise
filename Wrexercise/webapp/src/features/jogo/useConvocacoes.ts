import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import type { EvidenciaPreparada, TipoAtividade } from "@/features/atividades";
import { shouldRetry, useGrupo } from "@/features/grupos";
import { getJson, postFormData, postJson, putJson } from "@/services/api";

/** A Convocação, como um todo (decisão 0091). */
type SituacaoConvocacao = "Ativa" | "AguardandoVerificacao" | "Encerrada";

/** A participação de uma pessoa na Convocação. */
export type SituacaoParticipante =
  | "Pendente"
  | "Participando"
  | "AguardandoVerificacao"
  | "Concluida"
  | "Recusada"
  | "Desistiu"
  | "Falhou"
  | "Expirada"
  | "ForaDoGrupo";

type ParticipanteConvocacao = {
  usuarioId: string;
  nomeExibicao: string;
  situacao: SituacaoParticipante;
  anfitriao: boolean;
};

/** A avaliação "A pose vale?" de uma foto da pose (decisão 0094). */
export type SituacaoPose = "Pendente" | "Aprovada" | "Recusada";

type PoseConvocacao = {
  atividadeId: string;
  evidenciaId: string;
  usuarioId: string;
  situacao: SituacaoPose;
  vale: number;
  naoVale: number;
  /** Quantos "Não vale" recusam a pose. */
  necessarios: number;
  /** O voto de quem vê, ou `null` se não votou. */
  meuVoto: boolean | null;
};

/**
 * A pose de cada treino de quem participa do IMITA EU!: `SemPose` (falta mandar, até `prazoEm`), `PoseFaltou`
 * (com `prazoEm`, outro treino do dia ainda pode trazer a pose até lá), `Pendente`, `Aprovada`, `Refazer`
 * (recusada, dá para refazer até `prazoEm`), `Recusada` ou `DiaComPose` (sem foto, mas o dia já tem a pose).
 */
export type SituacaoTreinoPose =
  | "SemPose"
  | "PoseFaltou"
  | "Pendente"
  | "Aprovada"
  | "Refazer"
  | "Recusada"
  | "DiaComPose";

type TreinoPose = {
  atividadeId: string;
  usuarioId: string;
  situacao: SituacaoTreinoPose;
  /** A última foto da pose do treino. */
  evidenciaId: string | null;
  prazoEm: string | null;
};

export type FotoAlbum = {
  usuarioId: string;
  nomeExibicao: string;
  atividadeId: string;
  evidenciaId: string;
  /** Os votos na melhor pose, só depois que a votação fecha. */
  votos: number | null;
  vencedora: boolean;
};

type VotacaoMelhorPose = {
  abreEm: string;
  fechaEm: string;
  aberta: boolean;
  bonus: number;
  /** A foto (evidência) em que quem vê votou. */
  meuVoto: string | null;
};

export type Convocacao = {
  id: string;
  grupoId: string;
  codigo: "TodoMundo" | "ImitaEu";
  nome: string;
  /** O tipo do TODO MUNDO; `null` no IMITA EU!, que aceita qualquer treino. */
  tipoAtividade: TipoAtividade | null;
  anfitriaoId: string;
  anfitriaoNome: string;
  criadaEm: string;
  expiraEm: string;
  situacao: SituacaoConvocacao;
  concluidas: number;
  /** A participação de quem vê, ou `null` se não foi convidado. */
  minhaSituacao: SituacaoParticipante | null;
  minhaRecompensa: number;
  /** Só para o anfitrião: a Energia que já voltou da carta. */
  devolucao: number | null;
  /** Só para o anfitrião: a parte do preço que cada convidado devolve. */
  devolucaoPorPessoa: number | null;
  podeSair: boolean;
  participantes: ParticipanteConvocacao[];
  /** IMITA EU!: a foto da pose de quem convocou. */
  referenciaUrl: string | null;
  poses: PoseConvocacao[] | null;
  album: FotoAlbum[] | null;
  votacao: VotacaoMelhorPose | null;
  treinos: TreinoPose[] | null;
  /** IMITA EU!: a foto de quem vê que vai para o álbum. */
  minhaFotoAlbum: string | null;
  /** IMITA EU!: os dias (`AAAA-MM-DD`, no fuso do grupo) em que quem vê já tem a pose (decisão 0098). */
  diasComPose: string[] | null;
};

/** A foto de uma evidência, em miniatura ou inteira. */
export const urlEvidencia = (
  atividadeId: string,
  evidenciaId: string,
  miniatura = true,
) =>
  `/api/atividades/${atividadeId}/evidencias/${evidenciaId}${miniatura ? "/miniatura" : ""}`;

type Convocacoes = {
  /** A ativa, ou a última com votação da melhor pose aberta há até 3 dias: o painel da praça. */
  destaque: Convocacao | null;
  recentes: Convocacao[];
};

export type PreviaConvocacao = {
  tipos: TipoAtividade[];
  convidados: number;
  recompensa: number;
  devolucaoPorPessoa: number;
  duracaoDias: number;
  /** O código do que impede convocar agora, ou `null`. */
  bloqueio: string | null;
  mensagem: string | null;
};

type DecisaoConvocacao = "Aceita" | "Recusada" | "Desistiu";

const convocacoesKey = (grupoId: string) =>
  ["jogo", "convocacoes", grupoId] as const;

export function useConvocacoes(grupoId: string) {
  return useQuery({
    queryKey: convocacoesKey(grupoId),
    queryFn: ({ signal }) =>
      getJson<Convocacoes>(`/api/grupos/${grupoId}/convocacoes`, signal),
    retry: shouldRetry,
  });
}

export function useConvocacao(grupoId: string, convocacaoId: string) {
  return useQuery({
    queryKey: [...convocacoesKey(grupoId), convocacaoId],
    queryFn: ({ signal }) =>
      getJson<Convocacao>(
        `/api/grupos/${grupoId}/convocacoes/${convocacaoId}`,
        signal,
      ),
    retry: shouldRetry,
  });
}

export function usePreviaConvocacao(grupoId: string, cartaId: string | null) {
  return useQuery({
    // Fora da chave das Convocações: convocar gasta a carta, e a prévia não deve buscar de novo.
    queryKey: ["jogo", "previa-convocacao", grupoId, cartaId],
    enabled: cartaId !== null,
    queryFn: ({ signal }) =>
      getJson<PreviaConvocacao>(
        `/api/grupos/${grupoId}/convocacoes/previa?cartaId=${cartaId}`,
        signal,
      ),
    retry: shouldRetry,
  });
}

/** Depois de convocar ou responder: a Mão, a Energia e as Convocações mudam juntas. */
function useInvalidarJogo() {
  const queryClient = useQueryClient();
  return (grupoId: string) =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: convocacoesKey(grupoId) }),
      queryClient.invalidateQueries({ queryKey: ["jogo", "loja"] }),
      queryClient.invalidateQueries({ queryKey: ["jogo", "energia"] }),
      queryClient.invalidateQueries({ queryKey: ["jogo", "cena", grupoId] }),
      queryClient.invalidateQueries({ queryKey: ["notificacoes"] }),
    ]);
}

export function useConvocar(grupoId: string) {
  const invalidar = useInvalidarJogo();
  return useMutation({
    mutationFn: (dados: { cartaId: string; tipo: TipoAtividade }) =>
      postJson<Convocacao>(`/api/grupos/${grupoId}/convocacoes`, dados),
    onSuccess: () => invalidar(grupoId),
  });
}

/** O IMITA EU! vai com a foto da pose de quem convoca, tirada com a câmera do app (decisão 0094). */
export function useConvocarImitaEu(grupoId: string) {
  const invalidar = useInvalidarJogo();
  return useMutation({
    mutationFn: ({
      cartaId,
      foto,
    }: {
      cartaId: string;
      foto: EvidenciaPreparada;
    }) => {
      const form = new FormData();
      form.append("cartaId", cartaId);
      form.append("arquivo", foto.arquivo);
      if (foto.miniatura)
        form.append("miniatura", foto.miniatura, "miniatura.jpg");
      form.append("origemDataCaptura", "Camera");
      if (foto.sinais.capturadaEm)
        form.append("capturadaEm", foto.sinais.capturadaEm.toISOString());
      return postFormData<Convocacao>(
        `/api/grupos/${grupoId}/convocacoes/imita-eu`,
        form,
      );
    },
    onSuccess: () => invalidar(grupoId),
  });
}

/** Marca uma foto já anexada ao treino como a foto da pose. */
export function useRegistrarFotoPose(grupoId: string) {
  const invalidar = useInvalidarJogo();
  return useMutation({
    mutationFn: ({
      convocacaoId,
      evidenciaId,
    }: {
      convocacaoId: string;
      evidenciaId: string;
    }) =>
      postJson<Convocacao>(
        `/api/grupos/${grupoId}/convocacoes/${convocacaoId}/pose`,
        { evidenciaId },
      ),
    onSuccess: () => invalidar(grupoId),
  });
}

/** "A pose vale?": o voto de quem revisa o treino, depois de reagir. */
export function useVotarPose(grupoId: string, atividadeId: string) {
  const invalidar = useInvalidarJogo();
  return useMutation({
    mutationFn: (vale: boolean) =>
      putJson<Convocacao>(`/api/atividades/${atividadeId}/pose/voto`, {
        vale,
      }),
    onSuccess: () => invalidar(grupoId),
  });
}

export function useVotarMelhorPose(grupoId: string, convocacaoId: string) {
  const invalidar = useInvalidarJogo();
  return useMutation({
    mutationFn: (evidenciaId: string) =>
      putJson<Convocacao>(
        `/api/grupos/${grupoId}/convocacoes/${convocacaoId}/melhor-pose`,
        { evidenciaId },
      ),
    onSuccess: () => invalidar(grupoId),
  });
}

/**
 * A pose de um treino no IMITA EU!: procura nas Convocações recentes do grupo (as mesmas do painel), sem uma
 * busca a mais por atividade. `treino` é a situação da pose do treino (só de quem participa); `pose`, a última
 * foto da pose, se houver: a refeita substitui a recusada.
 */
export function usePoseDaAtividade(grupoId: string, atividadeId: string) {
  const convocacoes = useConvocacoes(grupoId);
  for (const c of convocacoes.data?.recentes ?? []) {
    const treino = c.treinos?.find((t) => t.atividadeId === atividadeId);
    const fotos = c.poses?.filter((p) => p.atividadeId === atividadeId) ?? [];
    const pose =
      fotos.find((p) => p.evidenciaId === treino?.evidenciaId) ??
      fotos.at(-1) ??
      null;
    if (treino || pose) return { convocacao: c, treino: treino ?? null, pose };
  }
  return null;
}

export function useEscolherFotoAlbum(grupoId: string, convocacaoId: string) {
  const invalidar = useInvalidarJogo();
  return useMutation({
    mutationFn: (evidenciaId: string) =>
      putJson<Convocacao>(
        `/api/grupos/${grupoId}/convocacoes/${convocacaoId}/album`,
        { evidenciaId },
      ),
    onSuccess: () => invalidar(grupoId),
  });
}

/**
 * O IMITA EU! em que quem vê manda a foto da pose de um treino novo: ativo, sem resposta ou participando.
 * Tirar a foto conta como "Tô dentro!". Com `inicio`, só se o treino começou no prazo da Convocação.
 * `undefined` enquanto carrega.
 */
export function useImitaEuAberto(grupoId: string, inicio?: Date) {
  const convocacoes = useConvocacoes(grupoId);
  if (convocacoes.isPending) return undefined;
  const destaque = convocacoes.data?.destaque;
  const noPrazo =
    !inicio ||
    Number.isNaN(inicio.getTime()) ||
    (inicio >= new Date(destaque?.criadaEm ?? 0) &&
      inicio < new Date(destaque?.expiraEm ?? 0));
  return destaque?.codigo === "ImitaEu" &&
    destaque.situacao === "Ativa" &&
    noPrazo &&
    (destaque.minhaSituacao === "Pendente" ||
      destaque.minhaSituacao === "Participando")
    ? destaque
    : null;
}

/** O dia (`AAAA-MM-DD`) de um instante no fuso do grupo. */
const getDiaNoFuso = (instante: Date, fusoHorario: string) =>
  new Intl.DateTimeFormat("en-CA", {
    timeZone: fusoHorario,
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
  }).format(instante);

/**
 * Se o dia do treino já tem a pose do IMITA EU! de quem vê (decisão 0098): basta uma pose por dia de treino, e
 * no dia em que convocou o anfitrião já tem a dele. `undefined` enquanto carrega.
 */
export function useDiaJaTemPose(grupoId: string, inicio?: Date) {
  const convocacao = useImitaEuAberto(grupoId, inicio);
  const fuso = useGrupo(grupoId).data?.fusoHorario;
  if (convocacao === null) return false;
  if (!convocacao || !fuso) return undefined;
  const instante =
    inicio && !Number.isNaN(inicio.getTime()) ? inicio : new Date();
  return (convocacao.diasComPose ?? []).includes(getDiaNoFuso(instante, fuso));
}

export function useResponderConvocacao(grupoId: string, convocacaoId: string) {
  const invalidar = useInvalidarJogo();
  return useMutation({
    mutationFn: (decisao: DecisaoConvocacao) =>
      putJson<Convocacao>(
        `/api/grupos/${grupoId}/convocacoes/${convocacaoId}/participacao`,
        { decisao },
      ),
    onSuccess: () => invalidar(grupoId),
  });
}
