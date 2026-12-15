namespace Wrexercise.Features.Jogo;

/// <summary>Uma Jogada já existente, do ponto de vista dos limites de envio.</summary>
/// <param name="RespondidaEm">Quando foi respondida: a recusa desde a decisão 0089 libera a Revanche.</param>
internal sealed record JogadaLimite(
    Guid RemetenteId,
    Guid DestinatarioId,
    DateTimeOffset EnviadaEm,
    string Situacao,
    DateTimeOffset? RespondidaEm = null);

/// <summary>
/// Os limites de envio (docs/gamificacao.md §6.3). Ficam em constantes para ajustar depois de observar o uso.
/// Não há teto de Jogadas enviadas nem recebidas (decisão 0100): uma Jogada ativa por pessoa, por sentido, já
/// limita cada um a uma carta aberta com cada colega.
/// </summary>
internal static class LimitesJogada
{
    public const int CartasNaMao = 5;
    public static readonly TimeSpan IntervaloMesmaPessoa = TimeSpan.FromHours(24);

    public const string ErroPar = "JOGADA_ATIVA_COM_PESSOA";
    public const string ErroRecente = "JOGADA_RECENTE";

    /// <param name="jogadas">As Jogadas em que o remetente ou o destinatário participam, em qualquer grupo.</param>
    /// <returns>O código do limite atingido, ou <c>null</c>.</returns>
    public static string? Verificar(
        Guid remetenteId,
        Guid destinatarioId,
        IReadOnlyList<JogadaLimite> jogadas,
        DateTimeOffset agora)
    {
        var ativas = jogadas.Where(j => SituacaoJogada.IsAtiva(j.Situacao)).ToList();

        // Por sentido (decisão 0069): uma Jogada ativa de lá para cá não impede o revide.
        if (ativas.Any(j => j.RemetenteId == remetenteId && j.DestinatarioId == destinatarioId))
        {
            return ErroPar;
        }

        if (!TemRevanche(remetenteId, destinatarioId, jogadas)
            && jogadas.Any(j => j.RemetenteId == remetenteId
                && j.DestinatarioId == destinatarioId
                && agora - j.EnviadaEm < IntervaloMesmaPessoa))
        {
            return ErroRecente;
        }

        return null;
    }

    /// <summary>
    /// A Revanche (decisão 0089): a última carta do remetente para esta pessoa foi recusada, então ele pode mandar
    /// outra sem esperar as 24 horas. Vale uma vez: a carta da Revanche passa a ser a última.
    /// </summary>
    public static bool TemRevanche(Guid remetenteId, Guid destinatarioId, IReadOnlyList<JogadaLimite> jogadas) =>
        jogadas
            .Where(j => j.RemetenteId == remetenteId && j.DestinatarioId == destinatarioId)
            .MaxBy(j => j.EnviadaEm) is { Situacao: SituacaoJogada.Recusada, RespondidaEm: { } respondidaEm }
        && respondidaEm >= Fadiga.InicioRegras2;
}
