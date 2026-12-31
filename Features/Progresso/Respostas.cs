namespace Wrexercise.Features.Progresso;

internal sealed record ClassificacaoParticipanteResponse(
    int Posicao,
    Guid UsuarioId,
    string NomeExibicao,
    int SemanasCumpridas,
    int SessoesVerificadas,
    int SequenciaSemanas,
    int SegundosVerificados,
    int AtividadesVerificadas,
    int SemanasDisputadas,
    int DiasSeguidos = 0);

internal sealed record ClassificacaoResponse(
    int SessoesPorSemana,
    int TotalSemanas,
    IReadOnlyList<ClassificacaoParticipanteResponse> Participantes);

internal sealed record HistoricoSemanaResponse(
    int Numero,
    DateOnly Inicio,
    DateOnly Fim,
    int SessoesVerificadas,
    int SessoesProvisorias,
    bool MetaCumprida,
    bool Participou);

internal sealed record HistoricoSemanalResponse(
    int SessoesPorSemana,
    int TotalSemanas,
    IReadOnlyList<HistoricoSemanaResponse> Semanas);

internal sealed record DesafioDestaqueResponse(
    Guid Id,
    string Nome,
    string Situacao,
    int SessoesPorSemana,
    int DuracaoMinimaSegundos);

internal sealed record ProgressoResumoResponse(
    int SessoesVerificadas,
    int SessoesProvisorias,
    bool MetaCumprida,
    int? SemanaNumero,
    bool ContaNestaSemana,
    int DiasRestantes);

internal sealed record ClassificacaoResumoItemResponse(
    int Posicao,
    Guid UsuarioId,
    string NomeExibicao,
    int SemanasCumpridas,
    int SessoesVerificadas,
    int SequenciaSemanas,
    int SegundosVerificados,
    int AtividadesVerificadas,
    int SemanasDisputadas,
    int DiasSeguidos = 0);

/// <param name="MeusDiasSeguidos">Os dias seguidos de quem consulta, em todos os grupos (ADR 0104).</param>
internal sealed record ResumoGrupoResponse(
    Guid GrupoId,
    DesafioDestaqueResponse? Desafio,
    int? SessoesPorSemana,
    ProgressoResumoResponse? MeuProgresso,
    IReadOnlyList<ClassificacaoResumoItemResponse> Classificacao,
    ProximoClassificacaoResponse? Proximo,
    int MeusDiasSeguidos = 0);

internal sealed record ProximoClassificacaoResponse(string Tipo, string NomeExibicao, int Quantidade);
