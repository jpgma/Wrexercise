using Microsoft.Net.Http.Headers;
using Npgsql;
using Wrexercise.Infrastructure.Authentication;
using Wrexercise.Infrastructure.Errors;
using Wrexercise.Infrastructure.Files;

namespace Wrexercise.Features.Jogo;

/// <summary>A foto da pose do anfitrião no IMITA EU! e a miniatura, só para os membros do grupo (decisão 0094).</summary>
internal static class ObterReferenciaPose
{
    public static Task<IResult> ArquivoAsync(
        Guid grupoId,
        Guid convocacaoId,
        HttpContext context,
        NpgsqlDataSource dataSource,
        ArmazenamentoEvidencias armazenamento,
        CancellationToken cancellationToken) =>
        ServirAsync(grupoId, convocacaoId, miniatura: false, context, dataSource, armazenamento, cancellationToken);

    public static Task<IResult> MiniaturaAsync(
        Guid grupoId,
        Guid convocacaoId,
        HttpContext context,
        NpgsqlDataSource dataSource,
        ArmazenamentoEvidencias armazenamento,
        CancellationToken cancellationToken) =>
        ServirAsync(grupoId, convocacaoId, miniatura: true, context, dataSource, armazenamento, cancellationToken);

    private static async Task<IResult> ServirAsync(
        Guid grupoId,
        Guid convocacaoId,
        bool miniatura,
        HttpContext context,
        NpgsqlDataSource dataSource,
        ArmazenamentoEvidencias armazenamento,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand("""
            SELECT CASE WHEN $4 THEN coalesce(c.caminho_miniatura_referencia, c.caminho_referencia)
                ELSE c.caminho_referencia END
            FROM convocacoes c
            JOIN membros_grupo m ON m.grupo_id = c.grupo_id AND m.usuario_id = $3 AND m.removed_at IS NULL
            WHERE c.grupo_id = $1 AND c.id = $2
            """, connection);
        command.Parameters.AddWithValue(grupoId);
        command.Parameters.AddWithValue(convocacaoId);
        command.Parameters.AddWithValue(context.GetSessaoAtual().UsuarioId);
        command.Parameters.AddWithValue(miniatura);

        if (await command.ExecuteScalarAsync(cancellationToken) is not string caminho)
        {
            return NaoEncontrada();
        }

        string caminhoCompleto;
        try
        {
            caminhoCompleto = armazenamento.ResolverCaminhoCompleto(caminho);
        }
        catch (EvidenciaInvalidaException)
        {
            return NaoEncontrada();
        }

        if (!File.Exists(caminhoCompleto))
        {
            return NaoEncontrada();
        }

        // A referência não muda: pode ficar no navegador, mas nunca em cache compartilhado.
        context.Response.Headers[HeaderNames.CacheControl] = "private, max-age=604800, immutable";
        return Results.File(caminhoCompleto, ValidacaoMidiaEvidencia.TipoMimeMiniatura);
    }

    private static IResult NaoEncontrada() => ApiProblem.Create(
        StatusCodes.Status404NotFound,
        "MIDIA_NAO_ENCONTRADA",
        "Foto não encontrada.");
}
