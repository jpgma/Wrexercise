namespace Wrexercise.Features.Reacoes.Contracts;

/// <summary>
/// Os limites da verificação comunitária, para outras fatias que avaliam algo junto com o treino: a pose do
/// IMITA EU! (decisão 0094) segue a mesma regra de rejeição e a mesma janela.
/// </summary>
internal static class LimitesRevisao
{
    public static TimeSpan DuracaoJanela => ConsensoAtividade.DuracaoJanela;

    public static int CalculateRejeicoesNecessarias(int totalRevisores) =>
        ConsensoAtividade.CalculateRejeicoesNecessarias(totalRevisores);
}
