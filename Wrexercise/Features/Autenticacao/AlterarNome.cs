using Npgsql;
using Wrexercise.Infrastructure.Authentication;
using Wrexercise.Infrastructure.Errors;
using Wrexercise.Infrastructure.Json;

namespace Wrexercise.Features.Autenticacao;

internal sealed record AlterarNomeRequest(string? NomeExibicao);

internal static class AlterarNome
{
    public static async Task<IResult> HandleAsync(
        AlterarNomeRequest request,
        HttpContext context,
        NpgsqlDataSource dataSource,
        CancellationToken cancellationToken)
    {
        if (!ValidacaoConta.IsValidNomeExibicao(request.NomeExibicao))
        {
            return ApiProblem.Create(
                StatusCodes.Status400BadRequest,
                "DADOS_INVALIDOS",
                "Verifique os dados informados.");
        }

        var usuarioId = context.GetSessaoAtual().UsuarioId;
        await using (var update = dataSource.CreateCommand("UPDATE usuarios SET nome_exibicao = $2 WHERE id = $1"))
        {
            update.Parameters.AddWithValue(usuarioId);
            update.Parameters.AddWithValue(ValidacaoConta.NormalizeNomeExibicao(request.NomeExibicao!));
            await update.ExecuteNonQueryAsync(cancellationToken);
        }

        var usuario = await Sessoes.GetUsuarioAsync(dataSource, usuarioId, cancellationToken);
        return usuario is null
            ? SessaoFilter.NotAuthenticated()
            : Results.Json(SessaoResponse.Of(usuario, context), AppJsonContext.Default.SessaoResponse);
    }
}
