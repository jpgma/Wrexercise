using Npgsql;

namespace Wrexercise.Features.Usuarios.Contracts;

/// <param name="Hoje">Hoje no fuso do grupo da pessoa que vira o dia primeiro; sem grupo, no UTC.</param>
/// <param name="Dias">Os dias com treino não rejeitado, com <c>true</c> quando algum treino do dia está verificado.</param>
internal sealed record DiasSeguidosCarregados(
    DateOnly Hoje,
    IReadOnlyDictionary<DateOnly, bool> Dias,
    ResultadoDiasSeguidos Resultado);

/// <summary>
/// Os dias seguidos de uma pessoa em todos os grupos (ADR 0103 e 0104), com os Descansos. O Perfil, o Jogo, a
/// classificação, o feed e o aviso das 20h usam a mesma conta.
/// </summary>
internal static class DiasSeguidosDoUsuario
{
    public static async Task<DiasSeguidosCarregados> LoadAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        Guid usuarioId,
        CancellationToken cancellationToken)
    {
        // Em todos os grupos, com fusos diferentes, vale o primeiro a virar o dia; sem grupo, o UTC. Os dias em
        // que os Descansos foram obtidos usam o mesmo fuso. Vêm todos os dias com treino, e não só os do
        // calendário, porque a sequência pode começar antes dele; são poucas linhas por pessoa.
        await using var command = new NpgsqlCommand("""
            WITH fuso AS (
                SELECT COALESCE((
                    SELECT g.fuso_horario
                    FROM membros_grupo m
                    JOIN grupos g ON g.id = m.grupo_id
                    WHERE m.usuario_id = $1 AND m.removed_at IS NULL
                    ORDER BY (now() AT TIME ZONE g.fuso_horario) DESC
                    LIMIT 1), 'UTC') AS nome
            )
            SELECT 'H', (now() AT TIME ZONE fuso.nome)::date, NULL::boolean FROM fuso
            UNION ALL
            SELECT 'T', (a.started_at AT TIME ZONE g.fuso_horario)::date,
                bool_or(a.situacao_verificacao = 'Verificada')
            FROM atividades a
            JOIN grupos g ON g.id = a.grupo_id
            WHERE a.usuario_id = $1 AND a.situacao_verificacao NOT IN ('Rejeitada', 'Anulada', 'EmAndamento')
            GROUP BY 2
            UNION ALL
            SELECT 'D', (d.created_at AT TIME ZONE fuso.nome)::date, NULL
            FROM descansos d, fuso
            WHERE d.usuario_id = $1
            """, connection, transaction);
        command.Parameters.AddWithValue(usuarioId);

        var hoje = default(DateOnly);
        var dias = new Dictionary<DateOnly, bool>();
        var descansos = new List<DateOnly>();
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
        {
            while (await reader.ReadAsync(cancellationToken))
            {
                var dia = reader.GetFieldValue<DateOnly>(1);
                switch (reader.GetString(0))
                {
                    case "H":
                        hoje = dia;
                        break;
                    case "T":
                        dias[dia] = reader.GetBoolean(2);
                        break;
                    default:
                        descansos.Add(dia);
                        break;
                }
            }
        }

        return new DiasSeguidosCarregados(hoje, dias, SequenciaDias.Calcular(dias, descansos, hoje));
    }

    /// <summary>
    /// Os dias seguidos do calendário (pendente conta) de várias pessoas, para as telas do grupo. Só o número sai
    /// daqui: nenhuma data de outro grupo (ADR 0104).
    /// </summary>
    public static async Task<IReadOnlyDictionary<Guid, int>> LoadNumerosAsync(
        NpgsqlConnection connection,
        IEnumerable<Guid> usuarioIds,
        CancellationToken cancellationToken)
    {
        // Os grupos são pequenos (poucos membros): uma consulta por pessoa basta.
        var numeros = new Dictionary<Guid, int>();
        foreach (var usuarioId in usuarioIds.Distinct())
        {
            numeros[usuarioId] = (await LoadAsync(connection, null, usuarioId, cancellationToken)).Resultado.DiasSeguidos;
        }

        return numeros;
    }
}
