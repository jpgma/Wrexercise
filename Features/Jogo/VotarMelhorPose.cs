using Npgsql;
using Wrexercise.Features.Grupos.Contracts;
using Wrexercise.Infrastructure.Authentication;
using Wrexercise.Infrastructure.Json;

namespace Wrexercise.Features.Jogo;

/// <summary>
/// O voto na melhor pose do IMITA EU! (decisão 0094): qualquer membro do grupo, numa foto do álbum que não é a
/// dele, enquanto a votação está aberta. Votar de novo troca o voto.
/// </summary>
internal static class VotarMelhorPose
{
    public static async Task<IResult> HandleAsync(
        Guid grupoId,
        Guid convocacaoId,
        VotarMelhorPoseRequest request,
        HttpContext context,
        NpgsqlDataSource dataSource,
        CancellationToken cancellationToken)
    {
        if (request.EvidenciaId is not { } evidenciaId)
        {
            return ErrosJogo.DadosInvalidos();
        }

        var usuarioId = context.GetSessaoAtual().UsuarioId;
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        if (await GrupoAcesso.GetPapelAsync(connection, transaction, grupoId, usuarioId, cancellationToken) is null)
        {
            return GrupoAcesso.GrupoNaoEncontrado();
        }

        var convocacao = await Convocacoes.LoadAsync(connection, transaction, grupoId, convocacaoId, cancellationToken);
        if (convocacao is null)
        {
            return ErrosJogo.ConvocacaoNaoEncontrada();
        }

        if (convocacao.Votacao is not { Aberta: true })
        {
            return ErrosJogo.VotacaoFechada();
        }

        var foto = convocacao.Album!.FirstOrDefault(p => p.EvidenciaId == evidenciaId);
        if (foto is null || foto.UsuarioId == usuarioId)
        {
            return ErrosJogo.DadosInvalidos();
        }

        await using (var upsert = new NpgsqlCommand("""
            INSERT INTO votos_melhor_pose (convocacao_id, usuario_id, evidencia_id) VALUES ($1, $2, $3)
            ON CONFLICT (convocacao_id, usuario_id) DO UPDATE SET evidencia_id = excluded.evidencia_id, created_at = now()
            """, connection, transaction))
        {
            upsert.Parameters.AddWithValue(convocacaoId);
            upsert.Parameters.AddWithValue(usuarioId);
            upsert.Parameters.AddWithValue(evidenciaId);
            await upsert.ExecuteNonQueryAsync(cancellationToken);
        }

        var resultado = (await Convocacoes.LoadAsync(connection, transaction, grupoId, convocacaoId, cancellationToken))!;
        await transaction.CommitAsync(cancellationToken);
        return Results.Json(Convocacoes.ToResponse(resultado, usuarioId), AppJsonContext.Default.ConvocacaoResponse);
    }
}
