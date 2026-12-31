using System.Threading.RateLimiting;
using Wrexercise.Infrastructure.Authentication;
using Wrexercise.Infrastructure.Files;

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
        // As Convocações valem para todas as cartas Globais; a flag TodoMundo só esconde a carta (decisão 0094).
        grupos.MapGet("/{grupoId:guid}/convocacoes", ListarConvocacoes.HandleAsync);
        grupos.MapPost("/{grupoId:guid}/convocacoes", Convocar.HandleAsync);
        // A foto da pose do anfitrião (decisão 0094): o corpo maior só nesta rota.
        grupos.MapPost("/{grupoId:guid}/convocacoes/imita-eu", ConvocarImitaEu.HandleAsync)
            .RequireRateLimiting(AvatarPolicy)
            .AddEndpointFilter<LimiteUploadFilter>();
        grupos.MapGet("/{grupoId:guid}/convocacoes/previa", PreverConvocacao.HandleAsync);
        grupos.MapGet("/{grupoId:guid}/convocacoes/{convocacaoId:guid}", ObterConvocacao.HandleAsync);
        grupos.MapPut(
            "/{grupoId:guid}/convocacoes/{convocacaoId:guid}/participacao",
            ResponderConvocacao.HandleAsync);
        grupos.MapGet(
            "/{grupoId:guid}/convocacoes/{convocacaoId:guid}/referencia",
            ObterReferenciaPose.ArquivoAsync);
        grupos.MapGet(
            "/{grupoId:guid}/convocacoes/{convocacaoId:guid}/referencia/miniatura",
            ObterReferenciaPose.MiniaturaAsync);
        grupos.MapPost("/{grupoId:guid}/convocacoes/{convocacaoId:guid}/pose", RegistrarFotoPose.HandleAsync);
        grupos.MapPut("/{grupoId:guid}/convocacoes/{convocacaoId:guid}/melhor-pose", VotarMelhorPose.HandleAsync);
        grupos.MapPut("/{grupoId:guid}/convocacoes/{convocacaoId:guid}/album", EscolherFotoAlbum.HandleAsync);

        grupos.MapDelete("/{grupoId:guid}/membros/{usuarioId:guid}/avatar", RedefinirAvatarMembro.HandleAsync);

        var jogo = routes.MapGroup("/api/jogo").RequireSessao();
        jogo.MapGet("/energia", ObterEnergia.HandleAsync);
        jogo.MapGet("/loja", ObterLoja.HandleAsync);
        jogo.MapPost("/cartas", ComprarCarta.HandleAsync);
        jogo.MapPost("/descansos", ComprarDescanso.HandleAsync);
        jogo.MapGet("/avatares", ObterAvatares.HandleAsync);
        jogo.MapGet("/avatar", ObterMeuAvatar.HandleAsync);
        jogo.MapPut("/avatar/vitrine", SalvarVitrine.HandleAsync);
        jogo.MapPost("/enfeites/vistos", MarcarEnfeitesVistos.HandleAsync);
        jogo.MapPut("/avatar/folha", EnviarFolhaAvatar.HandleAsync).RequireRateLimiting(AvatarPolicy);
        jogo.MapDelete("/avatar/folha", RestaurarAvatar.HandleAsync);

        routes.MapGroup("/api/avatares")
            .RequireSessao()
            .MapGet("/{arquivo}", ObterFolhaAvatar.HandleAsync);

        routes.MapGroup("/api/atividades")
            .RequireSessao()
            .MapPut("/{id:guid}/pose/voto", VotarPose.HandleAsync);

        var jogadas = routes.MapGroup("/api/jogadas").RequireSessao();
        jogadas.MapGet("/pendentes", ListarJogadasPendentes.HandleAsync);
        jogadas.MapPut("/{id:guid}/resposta", ResponderJogada.HandleAsync);
    }
}
