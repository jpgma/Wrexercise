using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;
using Wrexercise.Infrastructure.Authentication;
using Wrexercise.Infrastructure.FeatureFlags;

namespace Wrexercise.Features.Jogo;

internal static class JogoRoutes
{
    public const string AvatarPolicy = "avatar";

    public static void AddJogoRateLimiter(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
            options.AddPolicy(AvatarPolicy, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 10,
                    Window = TimeSpan.FromMinutes(1),
                })));

    public static void MapJogoRoutes(this IEndpointRouteBuilder routes)
    {
        var grupos = routes.MapGroup("/api/grupos").RequireSessao();
        grupos.MapGet("/{grupoId:guid}/cena", ObterCena.HandleAsync);
        grupos.MapGet("/{grupoId:guid}/jogadas", ListarJogadas.HandleAsync);
        grupos.MapPost("/{grupoId:guid}/jogadas", JogarCarta.HandleAsync);
        grupos.MapGet("/{grupoId:guid}/jogadas/previa", PreverJogada.HandleAsync);
        grupos.MapPost("/{grupoId:guid}/jogadas/vistas", MarcarJogadasVistas.HandleAsync);
        grupos.MapGet("/{grupoId:guid}/rivais", ListarRivais.HandleAsync);
        grupos.MapPost("/{grupoId:guid}/rivais", EscolherRival.HandleAsync);
        grupos.MapPost("/{grupoId:guid}/rivais/vistos", MarcarRivaisVistos.HandleAsync);
        grupos.MapPost("/{grupoId:guid}/cutucadas", Cutucar.HandleAsync);
        // A Convocação só existe com a flag TodoMundo ligada (decisão 0092); desligada, as rotas respondem 404.
        if (routes.ServiceProvider.GetRequiredService<IOptions<FeatureFlagsOptions>>().Value.TodoMundo)
        {
            grupos.MapGet("/{grupoId:guid}/convocacoes", ListarConvocacoes.HandleAsync);
            grupos.MapPost("/{grupoId:guid}/convocacoes", Convocar.HandleAsync);
            grupos.MapGet("/{grupoId:guid}/convocacoes/previa", PreverConvocacao.HandleAsync);
            grupos.MapGet("/{grupoId:guid}/convocacoes/{convocacaoId:guid}", ObterConvocacao.HandleAsync);
            grupos.MapPut(
                "/{grupoId:guid}/convocacoes/{convocacaoId:guid}/participacao",
                ResponderConvocacao.HandleAsync);
        }

        grupos.MapDelete("/{grupoId:guid}/membros/{usuarioId:guid}/avatar", RedefinirAvatarMembro.HandleAsync);

        var jogo = routes.MapGroup("/api/jogo").RequireSessao();
        jogo.MapGet("/energia", ObterEnergia.HandleAsync);
        jogo.MapGet("/loja", ObterLoja.HandleAsync);
        jogo.MapPost("/cartas", ComprarCarta.HandleAsync);
        jogo.MapGet("/avatares", ObterAvatares.HandleAsync);
        jogo.MapGet("/avatar", ObterMeuAvatar.HandleAsync);
        jogo.MapPut("/avatar/vitrine", SalvarVitrine.HandleAsync);
        jogo.MapPost("/enfeites/vistos", MarcarEnfeitesVistos.HandleAsync);
        jogo.MapPut("/avatar/folha", EnviarFolhaAvatar.HandleAsync).RequireRateLimiting(AvatarPolicy);
        jogo.MapDelete("/avatar/folha", RestaurarAvatar.HandleAsync);

        routes.MapGroup("/api/avatares")
            .RequireSessao()
            .MapGet("/{arquivo}", ObterFolhaAvatar.HandleAsync);

        var jogadas = routes.MapGroup("/api/jogadas").RequireSessao();
        jogadas.MapGet("/pendentes", ListarJogadasPendentes.HandleAsync);
        jogadas.MapPut("/{id:guid}/resposta", ResponderJogada.HandleAsync);
    }
}
