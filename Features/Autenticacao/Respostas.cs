using Wrexercise.Infrastructure.FeatureFlags;

namespace Wrexercise.Features.Autenticacao;

internal sealed record UsuarioResponse(Guid Id, string NomeExibicao, string Email, string ModoInicio);

/// <summary>A sessão e as feature flags ligadas (ADR 0092), para o frontend esconder o que está desligado.</summary>
internal sealed record SessaoResponse(UsuarioResponse Usuario, IReadOnlyList<string> FeatureFlags)
{
    public static SessaoResponse Of(UsuarioResponse usuario, HttpContext context) =>
        new(usuario, FeatureFlagsOptions.From(context).Ligadas());
}
