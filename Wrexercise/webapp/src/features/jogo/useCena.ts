import { useQuery, useQueryClient } from "@tanstack/react-query";
import { shouldRetry } from "@/features/grupos";
import { getJson } from "@/services/api";

type PoseCena = "parado" | "treinando" | "comemorando" | "dormindo";

export type MembroCena = {
  usuarioId: string;
  nomeExibicao: string;
  pose: PoseCena;
  /** Está no modo Jogo: só assim recebe cartas. */
  recebeCartas: boolean;
  /** Só com a pose `dormindo`: desde quando, em ISO 8601. */
  dormindoDesde: string | null;
  /** Só com a pose `dormindo`: as cutucadas recebidas nas últimas 24 horas. */
  cutucadas: { total: number; ultimoTipo: string } | null;
  /** Só com a pose `dormindo`: quando quem vê cutucou este membro nas últimas 24 horas. */
  cutucadoPorMimEm: string | null;
  /** O treino ao vivo deste membro (ADR 0078); `null` quando não treina agora. */
  treinoAoVivo: TreinoAoVivo | null;
  /** A FADIGA deste membro, que todo o grupo vê (decisão 0089); `null` sem FADIGA. */
  fadiga: FadigaMembro | null;
  /** Os dias seguidos em todos os grupos, só o número (ADR 0104). A praça mostra o fogo a partir de 3. */
  diasSeguidos: number;
};

type MotivoFadiga = "Recusa" | "Falha" | "Expiracao";

export type FadigaMembro = {
  /** Quantos treinos verificados faltam para recarregar (1 a 5). */
  restantes: number;
  motivo: MotivoFadiga | null;
  /** O nome da carta, só quando a Jogada é deste grupo. */
  carta: string | null;
  /** Quem mandou a carta, só quando a Jogada é deste grupo. */
  remetenteNome: string | null;
};

type TreinoAoVivo = {
  atividadeId: string;
  tipo: string;
  startedAt: string;
  /** Quantas Torcidas o treino recebeu. */
  torcidas: number;
  /** Quando quem vê torceu por último: o botão "Torcer" espera o intervalo. */
  torcidaPorMimEm: string | null;
  /** A distância até agora, quando o treino grava o Percurso (ADR 0084); `null` sem percurso. */
  distanciaMetros: number | null;
};

export type Cena = {
  grupoId: string;
  membros: MembroCena[];
};

const cenaDoGrupo = (grupoId: string) => ({
  queryKey: ["jogo", "cena", grupoId],
  queryFn: ({ signal }: { signal: AbortSignal }) =>
    getJson<Cena>(`/api/grupos/${grupoId}/cena`, signal),
});

/**
 * Na troca de grupo: busca a cena do grupo novo enquanto os colegas saem da praça, para a praça nova
 * abrir sem o "Carregando a praça…". Não espera mais que `LimiteMs`: numa rede lenta, a troca segue.
 */
export function usePrepararCena() {
  const queryClient = useQueryClient();
  return (grupoId: string) =>
    Promise.race([
      queryClient.prefetchQuery({ ...cenaDoGrupo(grupoId), staleTime: 10_000 }),
      new Promise<void>((resolve) => window.setTimeout(resolve, LimiteMs)),
    ]);
}
const LimiteMs = 1500;

export function useCena(grupoId: string) {
  return useQuery({
    ...cenaDoGrupo(grupoId),
    // Sem WebSocket: a praça se atualiza a cada 30 segundos enquanto está aberta, para mostrar quem
    // começou ou terminou um treino ao vivo (ADR 0078).
    refetchInterval: 30_000,
    refetchIntervalInBackground: false,
    retry: shouldRetry,
  });
}
