using Npgsql;
using Wrexercise.Features.Usuarios.Contracts;

namespace Wrexercise.Features.Notificacoes;

/// <summary>
/// O aviso das 20h (ADR 0104): quem tem 3 ou mais dias seguidos e ainda não treinou hoje recebe, uma vez por dia,
/// "Seus N dias seguidos acabam hoje 🔥". Com um Descanso guardado que ainda pode valer nesta semana, o texto diz
/// que ele segura a sequência. O "hoje" e as 20h são os do fuso dos dias seguidos da pessoa.
/// </summary>
internal static class AvisoSequencia
{
    public const string Tipo = "SequenciaEmRisco";

    /// <summary>A hora local a partir da qual o aviso sai.</summary>
    public static readonly TimeOnly Hora = new(20, 0);

    /// <summary>A partir de quantos dias seguidos vale avisar.</summary>
    public const int Minimo = 3;

    /// <param name="aPartirDe">A hora local do aviso: <see cref="Hora"/>, ou outra nos testes.</param>
    /// <returns>Quantos avisos foram gravados.</returns>
    public static async Task<int> ProcessarAsync(
        NpgsqlDataSource dataSource,
        TimeOnly aPartirDe,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);

        // Candidatos: já passou da hora no fuso da pessoa (o mesmo da conta dos dias seguidos), ainda sem aviso
        // hoje e com treino nos últimos 3 dias (sem isso, não há sequência a perder). O grupo do aviso é o do
        // treino mais recente.
        var candidatos = new List<(Guid UsuarioId, Guid GrupoId)>();
        await using (var command = new NpgsqlCommand("""
            WITH pessoas AS (
                SELECT u.id,
                    (SELECT g.fuso_horario
                     FROM membros_grupo m
                     JOIN grupos g ON g.id = m.grupo_id
                     WHERE m.usuario_id = u.id AND m.removed_at IS NULL
                     ORDER BY (now() AT TIME ZONE g.fuso_horario) DESC
                     LIMIT 1) AS fuso
                FROM usuarios u
                WHERE EXISTS (
                    SELECT 1 FROM atividades a
                    WHERE a.usuario_id = u.id
                      AND a.started_at > now() - interval '4 days'
                      AND a.situacao_verificacao NOT IN ('Rejeitada', 'Anulada'))
            )
            SELECT p.id, (
                SELECT a.grupo_id
                FROM atividades a
                JOIN membros_grupo m ON m.grupo_id = a.grupo_id AND m.usuario_id = a.usuario_id AND m.removed_at IS NULL
                WHERE a.usuario_id = p.id
                ORDER BY a.started_at DESC
                LIMIT 1)
            FROM pessoas p
            WHERE p.fuso IS NOT NULL
              AND (now() AT TIME ZONE p.fuso)::time >= $1
              AND NOT EXISTS (
                  SELECT 1 FROM avisos_sequencia s
                  WHERE s.usuario_id = p.id AND s.dia = (now() AT TIME ZONE p.fuso)::date)
            """, connection))
        {
            command.Parameters.AddWithValue(aPartirDe);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                if (!reader.IsDBNull(1))
                {
                    candidatos.Add((reader.GetGuid(0), reader.GetGuid(1)));
                }
            }
        }

        var total = 0;
        foreach (var (usuarioId, grupoId) in candidatos)
        {
            if (await AvisarAsync(connection, usuarioId, grupoId, cancellationToken))
            {
                total++;
            }
        }

        return total;
    }

    private static async Task<bool> AvisarAsync(
        NpgsqlConnection connection,
        Guid usuarioId,
        Guid grupoId,
        CancellationToken cancellationToken)
    {
        var dias = await DiasSeguidosDoUsuario.LoadAsync(connection, null, usuarioId, cancellationToken);
        var resultado = dias.Resultado;
        if (resultado.DiasSeguidos < Minimo || dias.Dias.ContainsKey(dias.Hoje)
            || await TreinaAgoraAsync(connection, usuarioId, cancellationToken))
        {
            return false;
        }

        // O Descanso guardado só segura se a semana de hoje ainda não usou um.
        var semana = SequenciaDias.GetSegunda(dias.Hoje);
        var descansoSegura = resultado.Guardados > 0
            && !resultado.Descansos.Any(d => SequenciaDias.GetSegunda(d) == semana);

        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await using (var marcar = new NpgsqlCommand("""
            INSERT INTO avisos_sequencia (usuario_id, dia) VALUES ($1, $2) ON CONFLICT DO NOTHING
            """, connection, transaction))
        {
            marcar.Parameters.AddWithValue(usuarioId);
            marcar.Parameters.AddWithValue(dias.Hoje);
            if (await marcar.ExecuteNonQueryAsync(cancellationToken) == 0)
            {
                return false;
            }
        }

        await using (var notificar = new NpgsqlCommand($"""
            INSERT INTO notificacoes (usuario_id, grupo_id, tipo, situacao, total)
            VALUES ($1, $2, '{Tipo}', $3, $4)
            """, connection, transaction))
        {
            notificar.Parameters.AddWithValue(usuarioId);
            notificar.Parameters.AddWithValue(grupoId);
            notificar.Parameters.AddWithValue(descansoSegura ? "Descanso" : DBNull.Value);
            notificar.Parameters.AddWithValue(resultado.DiasSeguidos);
            await notificar.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    /// <summary>Quem está num treino ao vivo agora não precisa do aviso: ele conta ao terminar.</summary>
    private static async Task<bool> TreinaAgoraAsync(
        NpgsqlConnection connection,
        Guid usuarioId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("""
            SELECT EXISTS (SELECT 1 FROM atividades WHERE usuario_id = $1 AND situacao_verificacao = 'EmAndamento')
            """, connection);
        command.Parameters.AddWithValue(usuarioId);
        return await command.ExecuteScalarAsync(cancellationToken) is true;
    }
}

internal sealed class AvisoSequenciaBackgroundService(
    IServiceScopeFactory scopeFactory,
    ILogger<AvisoSequenciaBackgroundService> logger) : BackgroundService
{
    private static readonly TimeSpan Intervalo = TimeSpan.FromMinutes(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var avisos = await AvisoSequencia.ProcessarAsync(
                    scope.ServiceProvider.GetRequiredService<NpgsqlDataSource>(),
                    AvisoSequencia.Hora,
                    stoppingToken);
                if (avisos > 0)
                {
                    logger.LogInformation("Dias seguidos: {Avisos} avisos das 20h.", avisos);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Falha no aviso dos dias seguidos.");
            }

            await Task.Delay(Intervalo, stoppingToken);
        }
    }
}
