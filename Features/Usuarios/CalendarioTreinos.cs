using Npgsql;
using Wrexercise.Features.Usuarios.Contracts;

namespace Wrexercise.Features.Usuarios;

/// <summary>
/// O calendário de treinos (ADR 0103): as últimas 5 semanas e os dias seguidos. No próprio Perfil, ele
/// cruza todos os grupos da pessoa; na página do membro, só o grupo de quem vê. Os dois mostram os Descansos
/// (ADR 0104).
/// </summary>
internal static class CalendarioTreinos
{
    private const int SemanasNoCalendario = 5;

    /// <summary>O calendário do próprio Perfil, com todos os grupos.</summary>
    public static async Task<CalendarioResponse> LoadAsync(
        NpgsqlConnection connection,
        Guid usuarioId,
        CancellationToken cancellationToken)
    {
        var carregados = await DiasSeguidosDoUsuario.LoadAsync(connection, null, usuarioId, cancellationToken);
        return Criar(
            carregados.Hoje,
            carregados.Dias,
            carregados.Resultado.DiasSeguidos,
            carregados.Resultado.Descansos);
    }

    /// <summary>
    /// O calendário da página do membro: só os treinos deste grupo, no fuso dele, ligados pelos Descansos.
    /// </summary>
    public static async Task<CalendarioResponse> LoadDoGrupoAsync(
        NpgsqlConnection connection,
        Guid usuarioId,
        Guid grupoId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("""
            WITH hoje AS (
                SELECT COALESCE(
                    (SELECT (now() AT TIME ZONE fuso_horario)::date FROM grupos WHERE id = $2),
                    (now() AT TIME ZONE 'UTC')::date) AS dia
            ),
            dias AS (
                SELECT (a.started_at AT TIME ZONE g.fuso_horario)::date AS dia,
                    bool_or(a.situacao_verificacao = 'Verificada') AS verificado
                FROM atividades a
                JOIN grupos g ON g.id = a.grupo_id
                WHERE a.usuario_id = $1 AND a.grupo_id = $2
                    AND a.situacao_verificacao NOT IN ('Rejeitada', 'Anulada', 'EmAndamento')
                GROUP BY 1
            )
            SELECT hoje.dia, d.dia, d.verificado
            FROM hoje
            LEFT JOIN dias d ON d.dia <= hoje.dia
            ORDER BY d.dia
            """, connection);
        command.Parameters.AddWithValue(usuarioId);
        command.Parameters.AddWithValue(grupoId);

        var hoje = default(DateOnly);
        var dias = new Dictionary<DateOnly, bool>();
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
        {
            while (await reader.ReadAsync(cancellationToken))
            {
                hoje = reader.GetFieldValue<DateOnly>(0);
                if (!reader.IsDBNull(1))
                {
                    dias[reader.GetFieldValue<DateOnly>(1)] = reader.GetBoolean(2);
                }
            }
        }

        // O uso dos Descansos depende dos treinos de todos os grupos: a conta é a mesma do Perfil.
        var global = await DiasSeguidosDoUsuario.LoadAsync(connection, null, usuarioId, cancellationToken);
        var (diasSeguidos, descansos) = SequenciaDias.CalcularDoGrupo(dias, global.Resultado.Descansos, hoje);
        return Criar(hoje, dias, diasSeguidos, descansos);
    }

    private static CalendarioResponse Criar(
        DateOnly hoje,
        IReadOnlyDictionary<DateOnly, bool> dias,
        int diasSeguidos,
        IReadOnlyList<DateOnly> descansos)
    {
        var inicio = SequenciaDias.GetSegunda(hoje).AddDays(-7 * (SemanasNoCalendario - 1));
        return new CalendarioResponse(
            hoje,
            inicio,
            diasSeguidos,
            dias.Where(d => d.Key >= inicio && d.Key <= hoje)
                .OrderBy(d => d.Key)
                .Select(d => new DiaCalendarioResponse(d.Key, d.Value))
                .ToList(),
            descansos.Where(d => d >= inicio).ToList());
    }
}
