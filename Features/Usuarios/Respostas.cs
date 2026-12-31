namespace Wrexercise.Features.Usuarios;

/// <param name="Atual">O progresso da pessoa, limitado a <paramref name="Alvo"/>.</param>
/// <param name="Falta">O que falta para liberar, por extenso ("Faltam 2 treinos no fim de semana"); nulo se liberada.</param>
internal sealed record ConquistaResponse(
    string Codigo,
    string Titulo,
    string Descricao,
    int Atual,
    int Alvo,
    bool Liberada,
    string? Falta = null);

/// <param name="Verificado">Falso quando o dia só tem treinos que ainda esperam a avaliação.</param>
internal sealed record DiaCalendarioResponse(DateOnly Data, bool Verificado);

/// <param name="Inicio">A segunda-feira da primeira semana da grade.</param>
/// <param name="DiasSeguidos">Pode passar da grade: conta todos os dias seguidos até hoje (ou até ontem).</param>
/// <param name="Dias">Só os dias com treino dentro da grade, do mais antigo ao mais novo.</param>
/// <param name="Descansos">Os dias sem treino, dentro da grade, que um Descanso cobriu (ADR 0104).</param>
internal sealed record CalendarioResponse(
    DateOnly Hoje,
    DateOnly Inicio,
    int DiasSeguidos,
    IReadOnlyList<DiaCalendarioResponse> Dias,
    IReadOnlyList<DateOnly> Descansos);

/// <summary>O próprio perfil cruza todos os grupos, por isso só o dono o vê.</summary>
internal sealed record MeuPerfilResponse(
    DateTimeOffset MembroDesde,
    int TotalTreinos,
    long TotalSegundos,
    int MelhorSequencia,
    CalendarioResponse Calendario,
    IReadOnlyList<ConquistaResponse> Conquistas);

/// <param name="SemanasDisputadas">Semanas já iniciadas que contam para o membro.</param>
internal sealed record DesafioMembroResponse(
    Guid Id,
    string Nome,
    string FusoHorario,
    int SessoesPorSemana,
    int SessoesVerificadas,
    int SessoesProvisorias,
    bool EmAndamento,
    bool ContaNestaSemana,
    int SemanasCumpridas,
    int SemanasDisputadas,
    int SequenciaSemanas);

/// <summary>Só dados deste grupo: nada de e-mail, conquistas ou treinos de outros grupos.</summary>
/// <param name="Calendario">Só os treinos deste grupo, no fuso dele.</param>
internal sealed record PerfilMembroResponse(
    Guid UsuarioId,
    string NomeExibicao,
    string Papel,
    DateTimeOffset JoinedAt,
    int TotalTreinos,
    long TotalSegundos,
    CalendarioResponse Calendario,
    DesafioMembroResponse? Desafio);
