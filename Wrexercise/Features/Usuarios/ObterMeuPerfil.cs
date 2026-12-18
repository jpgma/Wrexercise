using Npgsql;
using Wrexercise.Features.Usuarios.Contracts;
using Wrexercise.Infrastructure.Authentication;
using Wrexercise.Infrastructure.Database;
using Wrexercise.Infrastructure.Json;

namespace Wrexercise.Features.Usuarios;

internal static class ObterMeuPerfil
{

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
        var calendario = await CalendarioTreinos.LoadAsync(connection, usuarioId, null, cancellationToken);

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
}
