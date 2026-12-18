namespace Wrexercise.Features.Jogo;

/// <summary>
/// O prazo de uma Jogada, no horário local do grupo (docs/gamificacao.md §6.4 e decisão 0035).
/// O SQL converte o resultado para <c>timestamptz</c> com o fuso do grupo.
/// </summary>
internal static class PrazoJogada
{
    public static readonly TimeSpan Padrao = TimeSpan.FromHours(48);

    /// <summary>O tempo a mais do PRAZO EXTRA, uma vez por Jogada.</summary>
    public static readonly TimeSpan Extra = TimeSpan.FromHours(24);

    /// <summary>
    /// O prazo depois da MUDANÇA DE PLANOS: o maior entre o atual e o da carta nova a partir do envio, para que
    /// a troca nunca encurte o prazo nem deixe o objetivo novo impossível (decisão 0036).
    /// </summary>
    public static DateTime ComMudanca(string novoCodigo, DateTime enviadaLocal, DateTime expiraLocalAtual)
    {
        var novo = Calcular(novoCodigo, enviadaLocal);
        return novo > expiraLocalAtual ? novo : expiraLocalAtual;
    }

    /// <summary>Numa Fusão, o maior dos prazos das duas cartas (decisão 0070).</summary>
    public static DateTime Calcular(string codigo, string? codigoFusao, DateTime enviadaLocal) =>
        codigoFusao is null ? Calcular(codigo, enviadaLocal) : ComMudanca(codigoFusao, enviadaLocal, Calcular(codigo, enviadaLocal));

    public static DateTime Calcular(string codigo, DateTime enviadaLocal) => codigo switch
    {
        // Até o fim do primeiro domingo depois do dia do envio: enviada num domingo, vale até o seguinte.
        CodigoCarta.FimDeSemana => enviadaLocal.Date.AddDays(DiasAteODomingoSeguinte(enviadaLocal.DayOfWeek) + 1),
        // Até as 08:00 da segunda manhã depois do envio: sempre há duas manhãs inteiras.
        CodigoCarta.AntesDas8 => enviadaLocal.Date.AddDays(2).AddHours(8),
        // Até a meia-noite do fim do segundo dia depois do envio: sempre há duas noites inteiras (decisão 0102).
        CodigoCarta.DepoisDas18 => enviadaLocal.Date.AddDays(3),
        _ => enviadaLocal + Padrao,
    };

    private static int DiasAteODomingoSeguinte(DayOfWeek dia) =>
        dia == DayOfWeek.Sunday ? 7 : 7 - (int)dia;
}
