import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import type { TipoAtividade } from "@/features/atividades";
import { shouldRetry } from "@/features/grupos";
import { getJson, postJson, postJsonEmpty, putJsonEmpty } from "@/services/api";

export type CodigoProvocacao =
  | "Mais10Min"
  | "Mais20Min"
  | "Variedade"
  | "FimDeSemana"
  | "AntesDas8"
  /** Um treino que começa a partir das 18h e termina até a meia-noite (decisão 0102). */
  | "DepoisDas18"
  /** Quem joga escolhe o tipo do próximo treino (decisão 0093). */
  | "VoceVaiDe";

export type CodigoResposta =
  | "DesafioDuplo"
  | "Aposta"
  | "PrazoExtra"
  | "MudancaDePlanos"
  /** Troca o tipo escolhido pela VOCÊ VAI DE… (decisão 0093). */
  | "Contraproposta";

/** As cartas Globais valem para o grupo inteiro (decisão 0091). */
type CodigoGlobal = "TodoMundo" | "ImitaEu";

export type CodigoCarta = CodigoProvocacao | CodigoResposta | CodigoGlobal;

export type TipoCarta = "Provocacao" | "Resposta" | "Global";

export type Carta = {
  codigo: CodigoCarta;
  nome: string;
  tipo: TipoCarta;
  preco: number;
  efeito: string;
};

export type CartaMao = Carta & { id: string };

export type Loja = {
  saldo: number;
  limiteMao: number;
  catalogo: Carta[];
  mao: CartaMao[];
  /** Os tipos que a VOCÊ VAI DE… e a CONTRAPROPOSTA podem escolher (decisão 0093). */
  tiposEscolhiveis: TipoAtividade[];
  descanso: Descanso;
};

/** O Descanso da Loja (ADR 0104): segura os dias seguidos num dia sem treino. */
export type Descanso = {
  preco: number;
  /** Quantos a pessoa tem sem uso, de 0 a `maxGuardados`. */
  guardados: number;
  maxGuardados: number;
  /** Se um Descanso já cobriu um dia nesta semana (no máximo 1 por semana). */
  usadoEstaSemana: boolean;
  /** Fora do modo Jogo, a Loja não vende o Descanso. */
  modoJogo: boolean;
};

export type SituacaoJogada =
  | "Enviada"
  | "Recusada"
  | "Aceita"
  | "AguardandoVerificacao"
  | "Concluida"
  | "Expirada"
  /** O próximo treino depois do aceite não cumpriu o objetivo (decisão 0075). */
  | "Falhou";

export type Jogada = {
  id: string;
  grupoId: string;
  remetenteId: string;
  remetenteNome: string;
  destinatarioId: string;
  destinatarioNome: string;
  carta: Carta;
  /** O objetivo em vigor: o da carta ou o trocado pela MUDANÇA DE PLANOS. */
  objetivo: CodigoProvocacao;
  /** A Resposta usada no aceite, se houver. */
  cartaResposta: Carta | null;
  /** A Jogada foi devolvida por um DESAFIO DUPLO. */
  desafioDuplo: boolean;
  /** Os objetivos que a MUDANÇA DE PLANOS pode escolher; só na Jogada recebida que espera resposta. */
  objetivosEquivalentes: CodigoProvocacao[];
  situacao: SituacaoJogada;
  enviadaEm: string;
  /** Quando a carta foi aceita ou recusada; o próximo treino conta a partir do aceite (decisão 0075). */
  respondidaEm: string | null;
  expiraEm: string;
  duracaoAlvoSegundos: number | null;
  tipoEvitar: string | null;
  /** Quem consulta é o destinatário. */
  recebida: boolean;
  /** Quem consulta ainda não viu a carta chegar (destinatário) ou a resposta (remetente). */
  nova: boolean;
  /** A segunda Provocação de uma Fusão, ou `null` (decisão 0070). */
  cartaFusao: Carta | null;
  /** A Energia de quem cumpre, já com o bônus da Fusão e a APOSTA. */
  recompensa: number;
  /**
   * Na carta recebida que espera resposta: um treino feito depois que ela chegou já cumpre o objetivo.
   * Aceitando, ela é cumprida na hora (decisão 0076).
   */
  jaCumpre: boolean;
  /**
   * Na carta enviada que foi recusada, não cumprida ou que expirou: a Energia que voltou para quem
   * enviou, metade do preço (decisão 0087). Senão, 0.
   */
  devolucao: number;
  /** O tipo exigido pela VOCÊ VAI DE…, sozinha ou numa Fusão (decisão 0093), ou `null`. */
  tipoAtividade: string | null;
  /** Em +10 MIN e +20 MIN: os alvos dos tipos com mínimo próprio no desafio (decisão 0097). */
  alvosPorTipo: AlvoPorTipo[];
};

/**
 * O que +10 MIN e +20 MIN pedem de um tipo com mínimo próprio: o mínimo do tipo mais os minutos da
 * carta (decisão 0097). Os outros tipos seguem o `duracaoAlvoSegundos` geral.
 */
export type AlvoPorTipo = {
  nome: string | null;
  tipos: TipoAtividade[];
  duracaoAlvoSegundos: number;
};

/** Uma carta recebida que espera resposta, em qualquer grupo: a Chegada (decisão 0076). */
export type JogadaPendente = {
  id: string;
  grupoId: string;
  enviadaEm: string;
  expiraEm: string;
};

const lojaKey = ["jogo", "loja"] as const;
export const pendentesKey = ["jogo", "pendentes"] as const;
const energiaKey = ["jogo", "energia"] as const;
const jogadasKey = (grupoId: string) => ["jogo", "jogadas", grupoId] as const;
const notificacoesKey = ["notificacoes"] as const;

export function useLoja() {
  return useQuery({
    queryKey: lojaKey,
    queryFn: ({ signal }) => getJson<Loja>("/api/jogo/loja", signal),
  });
}

export function useComprarCarta() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (codigo: CodigoCarta) =>
      postJson<CartaMao>("/api/jogo/cartas", { codigo }),
    onSuccess: async () => {
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: lojaKey }),
        queryClient.invalidateQueries({ queryKey: energiaKey }),
      ]);
    },
  });
}

export function useComprarDescanso() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: () => postJson<Descanso>("/api/jogo/descansos", {}),
    onSuccess: async () => {
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: lojaKey }),
        queryClient.invalidateQueries({ queryKey: energiaKey }),
        queryClient.invalidateQueries({ queryKey: ["usuarios"] }),
      ]);
    },
  });
}

export function useJogadas(grupoId: string, ativo = true) {
  return useQuery({
    queryKey: jogadasKey(grupoId),
    enabled: ativo,
    queryFn: async ({ signal }) => {
      const { jogadas } = await getJson<{ jogadas: Jogada[] }>(
        `/api/grupos/${grupoId}/jogadas`,
        signal,
      );
      return jogadas;
    },
    retry: shouldRetry,
  });
}

/**
 * As cartas recebidas que esperam resposta, em todos os grupos, da mais antiga para a mais nova. Lidas ao
 * abrir o aplicativo e ao voltar para ele, sem polling.
 */
export function useJogadasPendentes(ativo = true) {
  return useQuery({
    queryKey: pendentesKey,
    enabled: ativo,
    queryFn: ({ signal }) => buscarPendentes(signal),
    retry: shouldRetry,
  });
}

export async function buscarPendentes(
  signal?: AbortSignal,
): Promise<JogadaPendente[]> {
  const { jogadas } = await getJson<{ jogadas: JogadaPendente[] }>(
    "/api/jogadas/pendentes",
    signal,
  );
  return jogadas;
}

/** O que o arremesso fixaria agora: objetivo, prazo e recompensas (`PreverJogada.cs`). */
export type PreviaJogada = {
  duracaoAlvoSegundos: number | null;
  tipoEvitar: string | null;
  expiraEm: string;
  recompensaDestinatario: number;
  recompensaRemetente: number;
  alvosPorTipo: AlvoPorTipo[];
};

/**
 * A prévia de uma carta para um colega, pedida só com os dois escolhidos. A chave fica sob a das
 * Jogadas do grupo: o que renova as Jogadas renova a prévia.
 */
export function usePreviaJogada(
  grupoId: string,
  destinatarioId: string | undefined,
  cartaId: string | undefined,
  cartaFusaoId: string | undefined,
) {
  return useQuery({
    queryKey: [
      ...jogadasKey(grupoId),
      "previa",
      destinatarioId,
      cartaId,
      cartaFusaoId ?? null,
    ],
    queryFn: ({ signal }) =>
      getJson<PreviaJogada>(
        `/api/grupos/${grupoId}/jogadas/previa?destinatarioId=${destinatarioId}&cartaId=${cartaId}${cartaFusaoId ? `&cartaFusaoId=${cartaFusaoId}` : ""}`,
        signal,
      ),
    enabled: destinatarioId !== undefined && cartaId !== undefined,
    retry: shouldRetry,
  });
}

export function useJogarCarta(grupoId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (dados: {
      cartaId: string;
      destinatarioId: string;
      /** A segunda Provocação, para jogar uma Fusão. */
      cartaFusaoId?: string;
      /** O tipo escolhido, só na VOCÊ VAI DE… (decisão 0093). */
      tipoAtividade?: string;
    }) =>
      postJson<{ id: string; expiraEm: string }>(
        `/api/grupos/${grupoId}/jogadas`,
        dados,
      ),
    onSuccess: async () => {
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: lojaKey }),
        queryClient.invalidateQueries({ queryKey: jogadasKey(grupoId) }),
      ]);
    },
  });
}

export type RespostaJogada = {
  id: string;
  resposta: "Aceita" | "Recusada";
  /** A Resposta da Mão usada para aceitar. */
  cartaRespostaId?: string;
  /** O objetivo novo, só com a MUDANÇA DE PLANOS. */
  objetivo?: CodigoProvocacao;
  /**
   * Na VOCÊ VAI DE… (decisão 0093): o tipo novo da CONTRAPROPOSTA, ou o tipo de quem enviou no
   * DESAFIO DUPLO.
   */
  tipoAtividade?: string;
};

export function useResponderJogada(grupoId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ id, ...corpo }: RespostaJogada) =>
      putJsonEmpty(`/api/jogadas/${id}/resposta`, corpo),
    onSuccess: async () => {
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: jogadasKey(grupoId) }),
        queryClient.invalidateQueries({ queryKey: notificacoesKey }),
        queryClient.invalidateQueries({ queryKey: lojaKey }),
        // Recusar pode dar FADIGA.
        queryClient.invalidateQueries({ queryKey: energiaKey }),
        queryClient.invalidateQueries({ queryKey: pendentesKey }),
      ]);
    },
  });
}

/** Registra que a chegada da carta ou a resposta já apareceu para quem consulta. */
export function useMarcarJogadasVistas(grupoId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (ids: string[]) =>
      postJsonEmpty(`/api/grupos/${grupoId}/jogadas/vistas`, { ids }),
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: jogadasKey(grupoId) }),
  });
}
