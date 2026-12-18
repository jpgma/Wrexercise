export type ClassificacaoParticipante = {
  /** Quem empata em tudo divide a posição: 1, 2, 2, 4 (ADR 0090). */
  posicao: number;
  usuarioId: string;
  nomeExibicao: string;
  semanasCumpridas: number;
  sessoesVerificadas: number;
  sequenciaSemanas: number;
  segundosVerificados: number;
  atividadesVerificadas: number;
  /** Semanas do desafio, até a atual, em que a pessoa já contava. */
  semanasDisputadas: number;
  /** Os dias seguidos da pessoa em todos os grupos (ADR 0104). Só mostra: não muda a ordem. */
  diasSeguidos: number;
};

export type Classificacao = {
  sessoesPorSemana: number;
  totalSemanas: number;
  participantes: ClassificacaoParticipante[];
};

export type HistoricoSemana = {
  numero: number;
  inicio: string;
  fim: string;
  sessoesVerificadas: number;
  sessoesProvisorias: number;
  metaCumprida: boolean;
  participou: boolean;
};

export type HistoricoSemanal = {
  sessoesPorSemana: number;
  totalSemanas: number;
  semanas: HistoricoSemana[];
};

export type ResumoGrupo = {
  grupoId: string;
  desafio: {
    id: string;
    nome: string;
    situacao: string;
    sessoesPorSemana: number;
    duracaoMinimaSegundos: number;
  } | null;
  sessoesPorSemana: number | null;
  meuProgresso: {
    sessoesVerificadas: number;
    sessoesProvisorias: number;
    metaCumprida: boolean;
    semanaNumero: number | null;
    contaNestaSemana: boolean;
    /** Dias até a semana fechar, contando hoje: 7 na segunda, 1 no domingo. */
    diasRestantes: number;
  } | null;
  /** Todos os participantes, na ordem da classificação (ADR 0066). */
  classificacao: ClassificacaoResumoItem[];
  /** A chamada de disputa de quem vê: só com o desafio `Ativo`. */
  proximo: ProximoClassificacao | null;
  /** Os dias seguidos de quem vê, em todos os grupos (ADR 0104), com e sem desafio. */
  meusDiasSeguidos: number;
};

type ClassificacaoResumoItem = ClassificacaoParticipante;

export type ProximoClassificacao = {
  tipo: "Lider" | "EmpateLider" | "Treinos";
  nomeExibicao: string;
  quantidade: number;
};
