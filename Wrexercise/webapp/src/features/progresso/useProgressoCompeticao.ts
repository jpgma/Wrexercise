import { useQuery, useQueryClient } from "@tanstack/react-query";
import { shouldRetry } from "@/features/grupos";
import { getJson } from "@/services/api";
import type { Classificacao, HistoricoSemanal, ResumoGrupo } from "./types";

const progressoCompeticaoKey = ["progresso-competicao"] as const;

function classificacaoKey(desafioId: string) {
  return [...progressoCompeticaoKey, "classificacao", desafioId] as const;
}

function historicoKey(desafioId: string) {
  return [...progressoCompeticaoKey, "historico", desafioId] as const;
}

function resumoGrupoKey(grupoId: string) {
  return [...progressoCompeticaoKey, "resumo", grupoId] as const;
}

export function useClassificacao(desafioId: string) {
  return useQuery({
    queryKey: classificacaoKey(desafioId),
    queryFn: ({ signal }) =>
      getJson<Classificacao>(
        `/api/desafios/${desafioId}/classificacao`,
        signal,
      ),
    retry: shouldRetry,
  });
}

export function useHistoricoSemanal(desafioId: string) {
  return useQuery({
    queryKey: historicoKey(desafioId),
    queryFn: ({ signal }) =>
      getJson<HistoricoSemanal>(`/api/desafios/${desafioId}/historico`, signal),
    retry: shouldRetry,
  });
}

const resumoDoGrupo = (grupoId: string) => ({
  queryKey: resumoGrupoKey(grupoId),
  queryFn: ({ signal }: { signal: AbortSignal }) =>
    getJson<ResumoGrupo>(`/api/grupos/${grupoId}/resumo`, signal),
});

export function useResumoGrupo(grupoId: string, enabled = true) {
  return useQuery({ ...resumoDoGrupo(grupoId), enabled, retry: shouldRetry });
}

/** Na troca de grupo: busca o resumo do grupo novo antes, para o cabeçalho do Início abrir completo. */
export function usePrepararResumo() {
  const queryClient = useQueryClient();
  return (grupoId: string) =>
    queryClient.prefetchQuery({
      ...resumoDoGrupo(grupoId),
      staleTime: 10_000,
    });
}
