using Npgsql;
using Wrexercise.Features.Usuarios.Contracts;
using Wrexercise.Infrastructure.Authentication;
using Wrexercise.Infrastructure.Database;
using Wrexercise.Infrastructure.Json;

namespace Wrexercise.Features.Usuarios;

internal static class ObterMeuPerfil
{
    private const int SemanasNoCalendario = 5;

    public static async Task<IResult> HandleAsync(
        HttpContext context,
        NpgsqlDataSource dataSource,
        CancellationToken cancellationToken)
    {
        var usuarioId = context.GetSessaoAtual().UsuarioId;
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);

        DateTimeOffset membroDesde;
        await using (var usuario = new NpgsqlCommand("SELECT created_at FROM usuarios WHERE id = $1", connection))
        {
            usuario.Parameters.AddWithValue(usuarioId);
            membroDesde = TimestampLeitura.FromScalar((await usuario.ExecuteScalarAsync(cancellationToken))!);
        }

        long totalSegundos;
        await using (var totais = new NpgsqlCommand("""
            SELECT COALESCE(sum(duracao_segundos), 0)::bigint
            FROM atividades
            WHERE usuario_id = $1 AND situacao_verificacao = 'Verificada'
            """, connection))
        {
            totais.Parameters.AddWithValue(usuarioId);
            totalSegundos = (long)(await totais.ExecuteScalarAsync(cancellationToken))!;
        }

        var estatisticas = await ConquistasDoUsuario.LoadEstatisticasAsync(connection, usuarioId, cancellationToken);
        var calendario = await LoadCalendarioAsync(connection, usuarioId, cancellationToken);

        return Results.Json(
            new MeuPerfilResponse(
                membroDesde,
                estatisticas.TotalTreinos,
                totalSegundos,
                estatisticas.MelhorSequencia,
                calendario,
                ConquistasUsuario.Visiveis(ConquistasUsuario.Listar(estatisticas))),
            AppJsonContext.Default.MeuPerfilResponse);
    }

    private static async Task<CalendarioResponse> LoadCalendarioAsync(
        NpgsqlConnection connection,
        Guid usuarioId,
        CancellationToken cancellationToken)
    {
        // Hoje vem do fuso dos grupos da pessoa, como as atividades; com fusos diferentes, vale o
        // primeiro a virar o dia. Sem grupo, vale o UTC. Vêm todos os dias com treino, e não só os
        // da grade, porque a sequência pode começar antes dela; são poucas linhas por pessoa.
        await using var command = new NpgsqlCommand("""
            WITH hoje AS (
                SELECT COALESCE(
                    (SELECT max((now() AT TIME ZONE g.fuso_horario)::date)
                     FROM membros_grupo m
                     JOIN grupos g ON g.id = m.grupo_id
                     WHERE m.usuario_id = $1 AND m.removed_at IS NULL),
                    (now() AT TIME ZONE 'UTC')::date) AS dia
            ),
            dias AS (
                SELECT (a.started_at AT TIME ZONE g.fuso_horario)::date AS dia,
                    bool_or(a.situacao_verificacao = 'Verificada') AS verificado
                FROM atividades a
                JOIN grupos g ON g.id = a.grupo_id
                WHERE a.usuario_id = $1
                    AND a.situacao_verificacao NOT IN ('Rejeitada', 'Anulada', 'EmAndamento')
                GROUP BY 1
            )
            SELECT hoje.dia, d.dia, d.verificado
            FROM hoje
            LEFT JOIN dias d ON d.dia <= hoje.dia
            ORDER BY d.dia
            """, connection);
        command.Parameters.AddWithValue(usuarioId);

        var hoje = default(DateOnly);
        var dias = new List<DiaCalendarioResponse>();
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
        {
            while (await reader.ReadAsync(cancellationToken))
            {
                hoje = reader.GetFieldValue<DateOnly>(0);
                if (!reader.IsDBNull(1))
                {
                    dias.Add(new DiaCalendarioResponse(reader.GetFieldValue<DateOnly>(1), reader.GetBoolean(2)));
                }
            }
        }

        var inicio = SequenciaDias.GetSegunda(hoje).AddDays(-7 * (SemanasNoCalendario - 1));
        return new CalendarioResponse(
            hoje,
            inicio,
            SequenciaDias.Calcular(dias.Select(d => d.Data).ToList(), hoje),
            dias.Where(d => d.Data >= inicio).ToList());
    }
}
