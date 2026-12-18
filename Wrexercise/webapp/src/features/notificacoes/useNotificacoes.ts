import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { getJson, postEmpty } from "@/services/api";
import { atualizarBadge } from "@/services/push";

export type Notificacao = {
  id: string;
  tipo:
    | "NovaAtividade"
    | "Reacao"
    | "Comentario"
    | "SituacaoAlterada"
    | "Disputa"
    | "CartaRecebida"
    | "CartaAceita"
    | "CartaRecusada"
    | "JogadaConcluida"
    | "RivalEscolhido"
    | "Cutucada"
    | "ComecouTreinar"
    | "Torcida"
    | "TreinoLongo"
    | "TreinoAppConcluido"
    | "CartaNaoCumprida"
    /** Alguém jogou o TODO MUNDO no grupo; `situacao` traz o tipo de treino (decisão 0091). */
    | "Convocacao"
    /** O grupo recusou a foto da pose do IMITA EU!; `situacao` `Falhou` na segunda recusa (decisão 0094). */
    | "PoseRecusada"
    /** Às 20h, os dias seguidos acabam hoje sem treino; `total` é o número e `situacao` `Descanso` quando um Descanso segura (ADR 0104). */
    | "SequenciaEmRisco";
  /** Nas notificações de Jogadas, vem `jogadaId` no lugar de `atividadeId`; no Rival e na Cutucada, nenhum dos dois. */
  atividadeId: string | null;
  jogadaId: string | null;
  grupoId: string;
  grupoNome: string;
  atorNome: string | null;
  situacao: string | null;
  total: number;
  lida: boolean;
  updatedAt: string;
  /** Só na `Cutucada`: o código da mensagem pronta, ou `Livre`. */
  cutucada: string | null;
  /** Só na `Cutucada` `Livre`: o texto que quem cutucou escreveu. */
  cutucadaTexto: string | null;
  /** Só em `CartaRecusada` e `CartaNaoCumprida`: a Energia que voltou para quem enviou (decisão 0087). */
  energia: number | null;
};

const notificacoesKey = ["notificacoes"] as const;

// Sem polling: as duas consultas se atualizam quando a janela volta ao foco, o padrão do TanStack Query.
export function useNotificacoes() {
  return useQuery({
    queryKey: [...notificacoesKey, "lista"],
    queryFn: async ({ signal }) => {
      const { notificacoes } = await getJson<{ notificacoes: Notificacao[] }>(
        "/api/notificacoes",
        signal,
      );
      return notificacoes;
    },
  });
}

export function useTotalNaoLidas() {
  return useQuery({
    queryKey: [...notificacoesKey, "nao-lidas"],
    queryFn: async ({ signal }) => {
      const { total } = await getJson<{ total: number }>(
        "/api/notificacoes/nao-lidas",
        signal,
      );
      atualizarBadge(total);
      return total;
    },
  });
}

export function useMarcarLida() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => postEmpty(`/api/notificacoes/${id}/lida`),
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: notificacoesKey }),
  });
}

export function useMarcarTodasLidas() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: () => postEmpty("/api/notificacoes/lidas"),
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: notificacoesKey }),
  });
}
