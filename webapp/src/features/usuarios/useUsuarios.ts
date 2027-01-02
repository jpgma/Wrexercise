import { useQuery } from "@tanstack/react-query";
import { gruposKey, shouldRetry, type Papel } from "@/features/grupos";
import { getJson } from "@/services/api";

export type Conquista = {
  codigo: string;
  titulo: string;
  descricao: string;
  /** O progresso da pessoa, de 0 a `alvo`. */
  atual: number;
  alvo: number;
  liberada: boolean;
  /** O que falta para liberar, por extenso; nulo se liberada. */
  falta: string | null;
};

export type Calendario = {
  /** Hoje, no fuso dos grupos da pessoa. */
  hoje: string;
  /** A segunda-feira da primeira das 5 semanas. */
  inicio: string;
  /** Conta até hoje, ou até ontem se hoje ainda não teve treino; pode passar da grade. */
  diasSeguidos: number;
  /** Só os dias com treino na grade; `verificado` falso quando todos esperam a avaliação. */
  dias: { data: string; verificado: boolean }[];
  /** Os dias sem treino na grade que um Descanso cobriu (ADR 0104); na página do membro, só os que ligam treinos do grupo. */
  descansos: string[];
};

type MeuPerfil = {
  membroDesde: string;
  totalTreinos: number;
  totalSegundos: number;
  melhorSequencia: number;
  calendario: Calendario;
  conquistas: Conquista[];
};

type PerfilMembro = {
  usuarioId: string;
  nomeExibicao: string;
  papel: Papel;
  joinedAt: string;
  totalTreinos: number;
  totalSegundos: number;
  /** Só os treinos deste grupo. */
  calendario: Calendario;
  desafio: {
    id: string;
    nome: string;
    fusoHorario: string;
    sessoesPorSemana: number;
    sessoesVerificadas: number;
    sessoesProvisorias: number;
    emAndamento: boolean;
    contaNestaSemana: boolean;
    semanasCumpridas: number;
    semanasDisputadas: number;
    sequenciaSemanas: number;
  } | null;
};

export function useMeuPerfil() {
  return useQuery({
    queryKey: ["usuarios", "eu", "perfil"],
    queryFn: ({ signal }) =>
      getJson<MeuPerfil>("/api/usuarios/eu/perfil", signal),
    retry: shouldRetry,
  });
}

export function usePerfilMembro(grupoId: string, usuarioId: string) {
  return useQuery({
    queryKey: [...gruposKey, grupoId, "membros", usuarioId, "perfil"],
    queryFn: ({ signal }) =>
      getJson<PerfilMembro>(
        `/api/grupos/${grupoId}/membros/${usuarioId}/perfil`,
        signal,
      ),
    retry: shouldRetry,
  });
}
