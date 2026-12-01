using Npgsql;
using Wrexercise.Infrastructure.Authentication;
using Wrexercise.Infrastructure.FeatureFlags;
using Wrexercise.Infrastructure.Json;

namespace Wrexercise.Features.Jogo;

internal static class ObterLoja
{
    public static async Task<IResult> HandleAsync(
        HttpContext context,
        NpgsqlDataSource dataSource,
        CancellationToken cancellationToken)
    {
        var usuarioId = context.GetSessaoAtual().UsuarioId;
        var flags = FeatureFlagsOptions.From(context);
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var estado = await EstadoJogo.LoadAsync(connection, null, usuarioId, cancellationToken);

        return Results.Json(
            new LojaResponse(
                estado.Saldo,
                LimitesJogada.CartasNaMao,
                CatalogoCartas.Todas
                    .Where(carta => CatalogoCartas.IsLiberada(carta, flags))
                    .Select(ErrosJogo.ToResponse)
                    .ToList(),
                estado.Mao.Select(ToMaoResponse).ToList(),
                CatalogoCartas.TiposEscolhiveis),
            AppJsonContext.Default.LojaResponse);
    }

    public static CartaMaoResponse ToMaoResponse(CartaComprada comprada)
    {
        var carta = CatalogoCartas.Find(comprada.Codigo)!;
        // O preço pago fica na carta: mudar o catálogo não altera o que já foi comprado.
        return new CartaMaoResponse(comprada.Id, carta.Codigo, carta.Nome, carta.Tipo, comprada.Preco, carta.Efeito);
    }
}
