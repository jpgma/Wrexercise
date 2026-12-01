using Microsoft.Extensions.Options;

namespace Wrexercise.Infrastructure.FeatureFlags;

/// <summary>
/// Funcionalidades prontas no código, mas ainda não liberadas (ADR 0092).
/// Toda flag começa desligada: só o appsettings.Development.json e os testes a ligam.
/// Em produção, liga com a variável de ambiente <c>FeatureFlags__Nome=true</c>.
/// </summary>
internal sealed class FeatureFlagsOptions
{
    public const string Section = "FeatureFlags";

    /// <summary>A carta Global TODO MUNDO (ADR 0091). A Convocação vale também para o IMITA EU! (ADR 0094).</summary>
    public bool TodoMundo { get; set; }

    /// <summary>Os nomes das flags ligadas, para o frontend esconder o que está desligado.</summary>
    public IReadOnlyList<string> Ligadas() => TodoMundo ? ["TodoMundo"] : [];

    public static FeatureFlagsOptions From(HttpContext context) =>
        context.RequestServices.GetRequiredService<IOptions<FeatureFlagsOptions>>().Value;
}
