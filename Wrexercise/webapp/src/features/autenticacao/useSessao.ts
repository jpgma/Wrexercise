import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  ApiError,
  getJson,
  postEmpty,
  postJson,
  postJsonEmpty,
  putJson,
} from "@/services/api";
import { desativarPush, reiniciarPush } from "@/services/push";
import { apagarTodosRascunhos } from "@/services/rascunhos";

type ModoInicio = "App" | "Jogo";

type Usuario = {
  id: string;
  nomeExibicao: string;
  email: string;
  modoInicio: ModoInicio;
};

type EntrarData = {
  email: string;
  senha: string;
};

type RegistrarData = EntrarData & {
  nomeExibicao: string;
  conviteToken?: string;
};

/** As feature flags ligadas no servidor (ADR 0092). Desligada, a funcionalidade some da interface. */
export type FeatureFlag = "TodoMundo";

type SessaoResponse = {
  usuario: Usuario;
  featureFlags: FeatureFlag[];
};

const basePath = "/api/autenticacao";
const sessaoKey = ["autenticacao", "sessao"] as const;

/** A resposta inteira da sessão fica no cache; cada hook lê só a parte que precisa. */
function useSessaoQuery<T>(select: (sessao: SessaoResponse | null) => T) {
  return useQuery({
    queryKey: sessaoKey,
    queryFn: async ({ signal }): Promise<SessaoResponse | null> => {
      try {
        return await getJson<SessaoResponse>(`${basePath}/sessao`, signal);
      } catch (error) {
        if (error instanceof ApiError && error.status === 401) return null;
        throw error;
      }
    },
    select,
    staleTime: 5 * 60 * 1000,
    retry: 1,
  });
}

const selectUsuario = (sessao: SessaoResponse | null) =>
  sessao?.usuario ?? null;

/** O usuário logado, ou `null` quando não há sessão. */
export function useSessao() {
  return useSessaoQuery(selectUsuario);
}

/**
 * Diz se a feature flag está ligada. Enquanto a sessão carrega, fica desligada.
 * Pode estar sem uso: é o passo 4 do roteiro de flags do AGENTS.md, para esconder a interface.
 */
export function useFeatureFlag(flag: FeatureFlag): boolean {
  const { data } = useSessaoQuery(
    (sessao) => sessao?.featureFlags.includes(flag) ?? false,
  );
  return data ?? false;
}

type ConfiguracaoInicialResponse = {
  pendente: boolean;
};

const configuracaoInicialKey = [
  "autenticacao",
  "configuracao-inicial",
] as const;

/**
 * Diz se o app ainda não tem nenhum usuário. Só vale a pena consultar sem sessão.
 * Depois que a configuração termina ela nunca volta a ficar pendente, então o valor não expira.
 */
export function useConfiguracaoInicial(enabled = true) {
  return useQuery({
    queryKey: configuracaoInicialKey,
    queryFn: ({ signal }) =>
      getJson<ConfiguracaoInicialResponse>(
        `${basePath}/configuracao-inicial`,
        signal,
      ),
    enabled,
    select: (data) => data.pendente,
    staleTime: (query) => (query.state.data?.pendente === false ? Infinity : 0),
    retry: 1,
  });
}

export function useConfigurarPrimeiroUsuario() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (data: Omit<RegistrarData, "conviteToken">) =>
      postJson<SessaoResponse>(`${basePath}/configuracao-inicial`, data),
    onSuccess: (sessao) => {
      queryClient.setQueryData<ConfiguracaoInicialResponse>(
        configuracaoInicialKey,
        { pendente: false },
      );
      queryClient.setQueryData(sessaoKey, sessao);
    },
  });
}

export function useEntrar() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (data: EntrarData) =>
      postJson<SessaoResponse>(`${basePath}/entrar`, data),
    onSuccess: (sessao) => queryClient.setQueryData(sessaoKey, sessao),
  });
}

export function useRegistrar() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (data: RegistrarData) =>
      postJson<SessaoResponse>(`${basePath}/registrar`, data),
    onSuccess: (sessao) => queryClient.setQueryData(sessaoKey, sessao),
  });
}

export function useSair() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async () => {
      // Antes de a sessão acabar: o servidor só apaga a inscrição de quem está na conta.
      await desativarPush().catch(() => undefined);
      await postEmpty(`${basePath}/sair`);
    },
    onSuccess: () => {
      void apagarTodosRascunhos();
      reiniciarPush();
      queryClient.setQueryData(sessaoKey, null);
      // Nada da conta anterior pode continuar disponível para a próxima.
      queryClient.removeQueries({
        predicate: (query) => query.queryKey[0] !== sessaoKey[0],
      });
    },
  });
}

export function useAlterarNome() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (nomeExibicao: string) =>
      putJson<SessaoResponse>("/api/usuarios/eu", { nomeExibicao }),
    onSuccess: (sessao) => {
      queryClient.setQueryData(sessaoKey, sessao);
      // O nome aparece nas listas e na classificação de todos os grupos.
      void queryClient.invalidateQueries({
        predicate: (query) => query.queryKey[0] !== sessaoKey[0],
      });
    },
  });
}

export function useAlterarModoInicio() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (modoInicio: ModoInicio) =>
      putJson<SessaoResponse>("/api/usuarios/eu/modo-inicio", { modoInicio }),
    // O modo só muda a tela inicial: não há nada a recarregar além da sessão.
    onSuccess: (sessao) => queryClient.setQueryData(sessaoKey, sessao),
  });
}

export function useAlterarSenha() {
  return useMutation({
    mutationFn: (data: { senhaAtual: string; novaSenha: string }) =>
      postJsonEmpty("/api/usuarios/eu/senha", data),
  });
}

export function useRedefinirSenha() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (data: { token: string; novaSenha: string }) =>
      postJsonEmpty(`${basePath}/redefinir-senha`, data),
    // Todas as sessões da conta foram encerradas, inclusive uma aberta neste navegador.
    onSuccess: () => {
      queryClient.setQueryData(sessaoKey, null);
      queryClient.removeQueries({
        predicate: (query) => query.queryKey[0] !== sessaoKey[0],
      });
    },
  });
}
