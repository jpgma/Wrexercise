using Wrexercise.Features.Usuarios;

namespace Wrexercise.UnitTests.Features.Usuarios;

public class SequenciaDiasTests
{
    private static readonly DateOnly Hoje = new(2026, 12, 18);

    private static int Calcular(params int[] diasAtras) =>
        SequenciaDias.Calcular(diasAtras.Select(d => Hoje.AddDays(-d)).ToList(), Hoje);

    [Fact]
    public void SemTreinos_EZero() => Assert.Equal(0, Calcular());

    [Fact]
    public void SoHoje_EUm() => Assert.Equal(1, Calcular(0));

    [Fact]
    public void HojeSemTreino_ContaAPartirDeOntem() => Assert.Equal(2, Calcular(1, 2));

    [Fact]
    public void UmDiaSemTreino_QuebraASequencia() => Assert.Equal(2, Calcular(0, 1, 3, 4, 5));

    [Fact]
    public void UltimoTreinoAnteontem_EZero() => Assert.Equal(0, Calcular(2, 3));

    [Theory]
    [InlineData(2026, 12, 14)] // segunda
    [InlineData(2026, 12, 18)] // sexta
    [InlineData(2026, 12, 20)] // domingo
    public void GetSegunda_VoltaParaASegundaDaSemana(int ano, int mes, int dia) =>
        Assert.Equal(new DateOnly(2026, 12, 14), SequenciaDias.GetSegunda(new DateOnly(ano, mes, dia)));
}
