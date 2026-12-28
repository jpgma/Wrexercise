import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { avataresKey, type Enfeite } from "@/components/folhaAvatar";
import {
  deleteEmpty,
  getJson,
  postEmpty,
  putJsonEmpty,
  putFormData,
} from "@/services/api";

const meuAvatarKey = ["jogo", "meu-avatar"] as const;

type FolhaEnviada = { folha: string };

/** Depois de qualquer troca, o mapa de folhas e o avatar de quem vê são buscados de novo. */
function useInvalidarAvatares() {
  const queryClient = useQueryClient();
  return () =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: avataresKey }),
      queryClient.invalidateQueries({ queryKey: meuAvatarKey }),
    ]);
}

export function useEnviarFolha() {
  const invalidar = useInvalidarAvatares();
  return useMutation({
    mutationFn: (folha: Blob) => {
      const formulario = new FormData();
      formulario.append("arquivo", folha, "folha.png");
      return putFormData<FolhaEnviada>("/api/jogo/avatar/folha", formulario);
    },
    onSuccess: invalidar,
  });
}

export function useRestaurarFolha() {
  const invalidar = useInvalidarAvatares();
  return useMutation({
    mutationFn: () => deleteEmpty("/api/jogo/avatar/folha"),
    onSuccess: invalidar,
  });
}

/** O `Proprietario` ou um `Administrador` volta ao padrão o avatar de um membro do grupo. */
export function useRedefinirAvatarMembro(grupoId: string) {
  const invalidar = useInvalidarAvatares();
  return useMutation({
    mutationFn: (usuarioId: string) =>
      deleteEmpty(`/api/grupos/${grupoId}/membros/${usuarioId}/avatar`),
    onSuccess: invalidar,
  });
}

/** Um nível de um Enfeite: a conquista que o libera, como ganhá-la e o progresso de quem vê. */
export type NivelEnfeite = {
  /** A conquista do nível; define o desenho. */
  conquista: string;
  nome: string;
  tituloConquista: string;
  /** Como se ganha a conquista: "10 treinos verificados de corrida". */
  descricao: string;
  atual: number;
  alvo: number;
  liberada: boolean;
  falta: string | null;
};

/** Um Enfeite que a pessoa já tem, no nível mais alto que liberou, com todos os níveis dele. */
export type EnfeiteLiberado = Enfeite & { niveis: NivelEnfeite[] };

/** Um Enfeite que a pessoa ainda não tem, com o progresso na conquista que o libera. */
export type EnfeiteBloqueado = Enfeite & {
  tituloConquista: string;
  atual: number;
  alvo: number;
  /** O que falta para liberar, por extenso: "Faltam 2 treinos no fim de semana". */
  falta: string | null;
  /** Os níveis do Enfeite, do mais baixo ao mais alto. */
  niveis: NivelEnfeite[];
};

/** Uma conquista que a pessoa ainda não comemorou, com o Enfeite que ela liberou ou evoluiu. */
export type ConquistaNova = {
  conquista: string;
  titulo: string;
  /** O código do Enfeite. */
  enfeite: string;
  nomeEnfeite: string;
};

export type MeuAvatar = {
  folha: string | null;
  vitrine: Enfeite[];
  liberados: EnfeiteLiberado[];
  /** Códigos dos Enfeites que a pessoa ainda não viu. */
  novos: string[];
  bloqueados: EnfeiteBloqueado[];
  conquistasNovas: ConquistaNova[];
};

export function useMeuAvatar() {
  return useQuery({
    queryKey: meuAvatarKey,
    queryFn: ({ signal }) => getJson<MeuAvatar>("/api/jogo/avatar", signal),
  });
}

function useInvalidarVitrine() {
  const queryClient = useQueryClient();
  return () =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: avataresKey }),
      queryClient.invalidateQueries({ queryKey: meuAvatarKey }),
    ]);
}

export function useSalvarVitrine() {
  const invalidar = useInvalidarVitrine();
  return useMutation({
    // Na praça, cada toque salva: os envios seguem em fila, e o último toque é o que fica.
    scope: { id: "vitrine" },
    mutationFn: (enfeites: string[]) =>
      putJsonEmpty("/api/jogo/avatar/vitrine", { enfeites }),
    onSuccess: invalidar,
  });
}

/** Depois da encenação de Enfeite novo. */
export function useMarcarEnfeitesVistos() {
  const invalidar = useInvalidarVitrine();
  return useMutation({
    mutationFn: () => postEmpty("/api/jogo/enfeites/vistos"),
    onSuccess: invalidar,
  });
}
