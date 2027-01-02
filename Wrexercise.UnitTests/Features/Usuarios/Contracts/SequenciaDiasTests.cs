using Wrexercise.Features.Usuarios.Contracts;

namespace Wrexercise.UnitTests.Features.Usuarios.Contracts;

public class SequenciaDiasTests
{
    // Sexta-feira.
    private static readonly DateOnly Hoje = new(2026, 12, 18);

    private static DateOnly Dia(int diasAtras) => Hoje.AddDays(-diasAtras);

    /// <param name="treinos">Os dias com treino verificado, em dias atrás.</param>
    /// <param name="descansos">O dia em que cada Descanso foi obtido, em dias atrás.</param>
    /// <param name="pendentes">Os dias só com treino pendente, em dias atrás.</param>
    private static ResultadoDiasSeguidos Calcular(int[] treinos, int[]? descansos = null, int[]? pendentes = null)
    {
        var dias = treinos.ToDictionary(Dia, _ => true);
        foreach (var d in pendentes ?? [])
        {
            dias[Dia(d)] = false;
        }

        return SequenciaDias.Calcular(dias, (descansos ?? []).Select(Dia).ToList(), Hoje);
    }

    [Fact]
    public void SemTreinos_EZero() => Assert.Equal(0, Calcular([]).DiasSeguidos);

    [Fact]
    public void SoHoje_EUm() => Assert.Equal(1, Calcular([0]).DiasSeguidos);

    [Fact]
    public void HojeSemTreino_ContaAPartirDeOntem() => Assert.Equal(2, Calcular([1, 2]).DiasSeguidos);

    [Fact]
    public void UmDiaSemTreino_QuebraASequencia() => Assert.Equal(2, Calcular([0, 1, 3, 4, 5]).DiasSeguidos);

    [Fact]
    public void UltimoTreinoAnteontem_EZero() => Assert.Equal(0, Calcular([2, 3]).DiasSeguidos);

    [Fact]
    public void PendenteConta_NoCalendario_MasNaoNoMelhorVerificado()
    {
        var resultado = Calcular([0, 2], pendentes: [1]);

        Assert.Equal(3, resultado.DiasSeguidos);
        Assert.Equal(1, resultado.MelhorVerificado);
    }

    [Fact]
    public void Descanso_CobreUmDia_ELigaSemSomar()
    {
        // 6, 7 e 8 de dezembro com treino; 9 sem; 10 com treino. O Descanso foi obtido antes.
        var resultado = Calcular([12, 11, 10, 8], descansos: [20]);

        Assert.Equal([Dia(9)], resultado.Descansos);
        Assert.Equal(0, resultado.Guardados);
        Assert.Equal(4, resultado.MelhorVerificado);
    }

    [Fact]
    public void Descanso_PrecisaDeTresDiasAntes()
    {
        var resultado = Calcular([8, 9, 11], descansos: [20]);

        Assert.Empty(resultado.Descansos);
        Assert.Equal(1, resultado.Guardados);
        Assert.Equal(2, resultado.MelhorVerificado);
    }

    [Fact]
    public void DoisDiasSemTreino_QuebramMesmoComDescanso()
    {
        var resultado = Calcular([0, 1, 2, 5, 6, 7], descansos: [20]);

        Assert.Empty(resultado.Descansos);
        Assert.Equal(3, resultado.DiasSeguidos);
        Assert.Equal(1, resultado.Guardados);
    }

    [Fact]
    public void SegundoDescanso_NaMesmaSemana_NaoCobre()
    {
        // Semana de 7 a 13 de dezembro: buracos na terça (8) e na sexta (11).
        var hoje = new DateOnly(2026, 12, 13);
        var dias = new[] { 1, 2, 3, 4, 5, 6, 7, 9, 10, 12, 13 }
            .ToDictionary(d => new DateOnly(2026, 12, d), _ => true);
        var resultado = SequenciaDias.Calcular(dias, [new(2026, 11, 1), new(2026, 11, 2)], hoje);

        Assert.Equal([new DateOnly(2026, 12, 8)], resultado.Descansos);
        Assert.Equal(2, resultado.DiasSeguidos);
        Assert.Equal(1, resultado.Guardados);
    }

    [Fact]
    public void DescansoComprado_NoDiaSeguinte_SalvaOntem()
    {
        // Treinou de anteontem para trás, ontem não, e comprou o Descanso hoje, antes de treinar.
        var resultado = Calcular([2, 3, 4], descansos: [0]);

        Assert.Equal([Dia(1)], resultado.Descansos);
        Assert.Equal(3, resultado.DiasSeguidos);
    }

    [Fact]
    public void DescansoObtido_DoisDiasDepois_NaoCobre()
    {
        var resultado = Calcular([0, 2, 3, 4], descansos: [-1]);

        Assert.Empty(resultado.Descansos);
        Assert.Equal(1, resultado.DiasSeguidos);
    }

    private static (int DiasSeguidos, IReadOnlyList<DateOnly> Descansos) CalcularDoGrupo(
        int[] treinos,
        int[] descansosUsados) =>
        SequenciaDias.CalcularDoGrupo(
            treinos.ToDictionary(Dia, _ => true),
            descansosUsados.Select(Dia).ToList(),
            Hoje);

    [Fact]
    public void DoGrupo_DescansoLigaSemSomar()
    {
        var (diasSeguidos, descansos) = CalcularDoGrupo([0, 1, 3, 4, 5], [2]);

        Assert.Equal(5, diasSeguidos);
        Assert.Equal([Dia(2)], descansos);
    }

    [Fact]
    public void DoGrupo_DescansoOntem_HojeSemTreino_MantemASequencia()
    {
        var (diasSeguidos, descansos) = CalcularDoGrupo([2, 3, 4], [1]);

        Assert.Equal(3, diasSeguidos);
        Assert.Equal([Dia(1)], descansos);
    }

    [Theory]
    [InlineData(new[] { 0, 1, 4, 5 })] // véspera só em outro grupo
    [InlineData(new[] { 0, 3, 4, 5 })] // dia seguinte só em outro grupo
    [InlineData(new int[0])]
    public void DoGrupo_DescansoSemTreinoDoGrupoAoLado_NaoAparece(int[] treinos)
    {
        var (diasSeguidos, descansos) = CalcularDoGrupo(treinos, [2]);

        Assert.Equal(treinos.TakeWhile((d, i) => d == i).Count(), diasSeguidos);
        Assert.Empty(descansos);
    }

    [Fact]
    public void Marcos_GuardamOPrimeiroDiaDeCada()
    {
        var treinos = Enumerable.Range(0, 15).Select(d => d + 1).ToArray();

        var resultado = Calcular(treinos);

        Assert.Equal(15, resultado.MelhorVerificado);
        Assert.Equal(Dia(9), resultado.Marcos[7]);
        Assert.Equal(Dia(2), resultado.Marcos[14]);
        Assert.False(resultado.Marcos.ContainsKey(30));
    }

    [Theory]
    [InlineData(2026, 12, 14)] // segunda
    [InlineData(2026, 12, 18)] // sexta
    [InlineData(2026, 12, 20)] // domingo
    public void GetSegunda_VoltaParaASegundaDaSemana(int ano, int mes, int dia) =>
        Assert.Equal(new DateOnly(2026, 12, 14), SequenciaDias.GetSegunda(new DateOnly(ano, mes, dia)));
}
