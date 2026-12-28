using Npgsql;
using Wrexercise.Features.Progresso.Contracts;

namespace Wrexercise.Features.Usuarios.Contracts;

/// <summary>Uma conquista, liberada ou não, com o progresso da pessoa (<c>Atual</c> de <c>Alvo</c>).</summary>
/// <param name="Falta">O que falta para liberar, por extenso; nulo se liberada.</param>
/// <param name="Descricao">Como se ganha a conquista, como o Perfil a mostra.</param>
internal readonly record struct ProgressoConquista(
    string Codigo,
    string Titulo,
    int Atual,
    int Alvo,
    bool Liberada,
    string? Falta = null,
    string Descricao = "");

/// <summary>
/// As conquistas de uma pessoa, calculadas na leitura sobre as atividades <c>Verificada</c> de todos os
/// grupos (inclusive os que ela deixou), com horários no fuso do grupo de cada atividade.
/// O Perfil e o Jogo (Enfeites) usam a mesma regra.
/// </summary>
internal static class ConquistasDoUsuario
{
    /// <summary>Todas as conquistas, liberadas ou não, com o progresso da pessoa.</summary>
    public static async Task<IReadOnlyList<ProgressoConquista>> LoadProgressoAsync(
        NpgsqlConnection connection,
        Guid usuarioId,
        CancellationToken cancellationToken)
    {
        var estatisticas = await LoadEstatisticasAsync(connection, usuarioId, cancellationToken);
        return ConquistasUsuario.Listar(estatisticas)
            .Select(c => new ProgressoConquista(c.Codigo, c.Titulo, c.Atual, c.Alvo, c.Liberada, c.Falta, c.Descricao))
            .ToList();
    }

    internal static async Task<EstatisticasConquistas> LoadEstatisticasAsync(
        NpgsqlConnection connection,
        Guid usuarioId,
        CancellationToken cancellationToken)
    {
        var porTipo = new Dictionary<string, int>();
        var antesDas7 = 0;
        var noturnos = 0;
        var notivagos = 0;
        var fimDeSemana = 0;

        await using (var command = new NpgsqlCommand($"""
            SELECT a.tipo,
                count(*)::int,
                count(*) FILTER (WHERE (a.started_at AT TIME ZONE g.fuso_horario)::time < time '07:00')::int,
                count(*) FILTER (WHERE (a.started_at AT TIME ZONE g.fuso_horario)::time >= time '{ConquistasUsuario.HoraNoturno}:00')::int,
                count(*) FILTER (WHERE (a.started_at AT TIME ZONE g.fuso_horario)::time >= time '{ConquistasUsuario.HoraNotivago}:00')::int,
                count(*) FILTER (WHERE extract(isodow FROM a.started_at AT TIME ZONE g.fuso_horario) >= 6)::int
            FROM atividades a
            JOIN grupos g ON g.id = a.grupo_id
            WHERE a.usuario_id = $1 AND a.situacao_verificacao = 'Verificada'
            GROUP BY a.tipo
            """, connection))
        {
            command.Parameters.AddWithValue(usuarioId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                porTipo[reader.GetString(0)] = reader.GetInt32(1);
                antesDas7 += reader.GetInt32(2);
                noturnos += reader.GetInt32(3);
                notivagos += reader.GetInt32(4);
                fimDeSemana += reader.GetInt32(5);
            }
        }

        int diasComTreino;
        await using (var command = new NpgsqlCommand("""
            SELECT (count(*) FILTER (WHERE d.dia < $2)
                + count(DISTINCT (d.grupo_id, d.dia)) FILTER (WHERE d.dia >= $2))::int
            FROM (
                SELECT a.grupo_id, (a.started_at AT TIME ZONE g.fuso_horario)::date AS dia
                FROM atividades a
                JOIN grupos g ON g.id = a.grupo_id
                WHERE a.usuario_id = $1 AND a.situacao_verificacao = 'Verificada'
            ) d
            """, connection))
        {
            command.Parameters.AddWithValue(usuarioId);
            command.Parameters.AddWithValue(ConquistasUsuario.InicioTreinosPorDia);
            diasComTreino = (int)(await command.ExecuteScalarAsync(cancellationToken))!;
        }

        // O Percurso (ADR 0084) é de outra fatia: SQL explícito, só a soma por tipo.
        var metrosPorTipo = new Dictionary<string, int>();
        await using (var command = new NpgsqlCommand("""
            SELECT a.tipo, sum(p.distancia_metros)::int
            FROM atividades a
            JOIN percursos p ON p.atividade_id = a.id
            WHERE a.usuario_id = $1 AND a.situacao_verificacao = 'Verificada'
            GROUP BY a.tipo
            """, connection))
        {
            command.Parameters.AddWithValue(usuarioId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                metrosPorTipo[reader.GetString(0)] = reader.GetInt32(1);
            }
        }

        var desafios = await DesafiosDaPessoa.LoadAsync(connection, null, usuarioId, cancellationToken);
        var diasSeguidos = await DiasSeguidosDoUsuario.LoadAsync(connection, null, usuarioId, cancellationToken);

        return new EstatisticasConquistas(
            porTipo.Values.Sum(),
            DesafiosDaPessoa.GetMelhorSequencia(desafios),
            antesDas7,
            noturnos,
            fimDeSemana,
            desafios.Count(d => d.IsConcluido()),
            porTipo,
            diasComTreino,
            metrosPorTipo,
            notivagos,
            diasSeguidos.Resultado.MelhorVerificado);
    }
}
