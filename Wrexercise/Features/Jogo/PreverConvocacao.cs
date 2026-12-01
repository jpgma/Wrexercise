using Npgsql;
using Wrexercise.Infrastructure.Authentication;
using Wrexercise.Infrastructure.FeatureFlags;
using Wrexercise.Infrastructure.Json;

namespace Wrexercise.Features.Jogo;

/// <summary>
/// A prévia de uma carta Global (decisões 0091 e 0094): os tipos (só no TODO MUNDO), quantos colegas serão convidados, as recompensas e o motivo,
/// se houver, que impede convocar agora. Usa a mesma conferência de <see cref="Convocar"/> e não grava nada.
/// </summary>
internal static class PreverConvocacao
{
    public static async Task<IResult> HandleAsync(
        Guid grupoId,
        Guid? cartaId,
        HttpContext context,
        NpgsqlDataSource dataSource,
        CancellationToken cancellationToken)
    {
        if (cartaId is not { } carta)
        {
            return ErrosJogo.DadosInvalidos();
        }

        var usuarioId = context.GetSessaoAtual().UsuarioId;
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        var (convidados, erro, bloqueio) =
            await Convocar.ValidarAsync(
                connection, transaction, grupoId, usuarioId, carta, FeatureFlagsOptions.From(context), cancellationToken);
        if (erro is not null)
        {
            return erro;
        }

        var codigo = await GetCodigoAsync(connection, transaction, carta, cancellationToken);
        var preco = CatalogoCartas.Find(codigo)!.Preco;
        return Results.Json(
            new PreviaConvocacaoResponse(
                codigo == CodigoCarta.TodoMundo ? SituacaoConvocacao.Tipos : [],
                convidados,
                SituacaoConvocacao.RecompensaParticipante,
                convidados == 0 ? 0 : preco / convidados,
                (int)SituacaoConvocacao.Duracao.TotalDays,
                bloqueio?.Codigo,
                bloqueio?.Mensagem),
            AppJsonContext.Default.PreviaConvocacaoResponse);
    }

    /// <summary>O código da carta: a validação já conferiu que ela é de quem convoca e é Global.</summary>
    private static async Task<string> GetCodigoAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid cartaId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("SELECT codigo FROM cartas WHERE id = $1", connection, transaction);
        command.Parameters.AddWithValue(cartaId);
        return (string)(await command.ExecuteScalarAsync(cancellationToken))!;
    }
}
