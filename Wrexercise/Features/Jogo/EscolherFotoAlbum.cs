using Npgsql;
using Wrexercise.Features.Grupos.Contracts;
using Wrexercise.Infrastructure.Authentication;
using Wrexercise.Infrastructure.Errors;
using Wrexercise.Infrastructure.Json;

namespace Wrexercise.Features.Jogo;

/// <summary>
/// "⭐ Essa vai pro álbum" (decisão 0094): quem participa do IMITA EU! escolhe qual das suas poses aprovadas vai para
/// o álbum. Vale até a Convocação encerrar, quando o álbum fecha e a votação da melhor pose abre. Sem escolha, vai a
/// pose aprovada mais recente.
/// </summary>
internal static class EscolherFotoAlbum
{
    public static async Task<IResult> HandleAsync(
        Guid grupoId,
        Guid convocacaoId,
        EscolherFotoAlbumRequest request,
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
        if (convocacao?.Treinos is not { } treinos || convocacao.Get(usuarioId) is null)
        {
            return ErrosJogo.ConvocacaoNaoEncontrada();
        }

        if (convocacao.Situacao == SituacaoConvocacao.Encerrada)
        {
            return ApiProblem.Create(
                StatusCodes.Status409Conflict,
                "ALBUM_FECHADO",
                "O álbum já fechou: a votação da melhor pose começou.");
        }

        // Só uma pose aprovada de quem escolhe, num treino verificado.
        if (!treinos.Any(t => t.UsuarioId == usuarioId && t.CumpridoEm is not null && t.Pose?.EvidenciaId == evidenciaId))
        {
            return ErrosJogo.DadosInvalidos();
        }

        await using (var update = new NpgsqlCommand("""
            UPDATE participantes_convocacao
            SET evidencia_album_id = $3
            WHERE convocacao_id = $1 AND usuario_id = $2
            """, connection, transaction))
        {
            update.Parameters.AddWithValue(convocacaoId);
            update.Parameters.AddWithValue(usuarioId);
            update.Parameters.AddWithValue(evidenciaId);
            await update.ExecuteNonQueryAsync(cancellationToken);
        }

        var resultado = (await Convocacoes.LoadAsync(connection, transaction, grupoId, convocacaoId, cancellationToken))!;
        await transaction.CommitAsync(cancellationToken);
        return Results.Json(Convocacoes.ToResponse(resultado, usuarioId), AppJsonContext.Default.ConvocacaoResponse);
    }
}
