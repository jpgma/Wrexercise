using Wrexercise.Features.Jogo;

namespace Wrexercise.UnitTests.Features.Jogo;

public class AvaliacaoPoseTests
{
    private static readonly DateTimeOffset Enviada = new(2026, 12, 1, 9, 0, 0, TimeSpan.FromHours(-3));

    private static DateTimeOffset Hora(double horas) => Enviada.AddHours(horas);

    private static VotoPose Voto(bool vale, double horas) => new(Guid.NewGuid(), vale, Hora(horas));

    private static FotoPose Foto(int revisores, IReadOnlyList<VotoPose>? votos = null, int rejeitaram = 0) =>
        new(Guid.NewGuid(), Guid.NewGuid(), new AtividadeConvocacao(Guid.NewGuid(), "AguardandoFeedback", null),
            Enviada, Enviada, revisores, rejeitaram, votos ?? []);

    [Fact]
    public void SemRevisores_AprovadaNaHora()
    {
        var resultado = AvaliacaoPose.Avaliar(Foto(0), Hora(0));
        Assert.Equal(AvaliacaoPose.Aprovada, resultado.Situacao);
        Assert.Equal(Enviada, resultado.Em);
    }

    [Fact]
    public void NaoValeNoLimite_Recusada()
    {
        // Com 4 revisores, são precisos 2 "Não vale", como na rejeição do treino.
        var resultado = AvaliacaoPose.Avaliar(Foto(4, [Voto(false, 1), Voto(true, 2), Voto(false, 3)]), Hora(4));
        Assert.Equal(AvaliacaoPose.Recusada, resultado.Situacao);
        Assert.Equal(Hora(3), resultado.Em);
        Assert.Equal(2, resultado.Necessarios);
    }

    [Fact]
    public void UmNaoValeSoNaoRecusa()
    {
        var resultado = AvaliacaoPose.Avaliar(Foto(4, [Voto(false, 1)]), Hora(2));
        Assert.Equal(AvaliacaoPose.Pendente, resultado.Situacao);
        Assert.Equal(1, resultado.NaoVale);
    }

    [Fact]
    public void TodosVotaram_AprovadaNoUltimoVoto()
    {
        var resultado = AvaliacaoPose.Avaliar(Foto(3, [Voto(true, 1), Voto(false, 2), Voto(true, 5)]), Hora(6));
        Assert.Equal(AvaliacaoPose.Aprovada, resultado.Situacao);
        Assert.Equal(Hora(5), resultado.Em);
    }

    [Fact]
    public void QuemRejeitouOTreino_NaoPrecisaVotar()
    {
        var resultado = AvaliacaoPose.Avaliar(Foto(3, [Voto(true, 1), Voto(true, 2)], rejeitaram: 1), Hora(3));
        Assert.Equal(AvaliacaoPose.Aprovada, resultado.Situacao);
    }

    [Fact]
    public void Silencio_AprovaQuandoAJanelaFecha()
    {
        var foto = Foto(4, [Voto(true, 1)]);
        Assert.Equal(AvaliacaoPose.Pendente, AvaliacaoPose.Avaliar(foto, Hora(47)).Situacao);

        var fechada = AvaliacaoPose.Avaliar(foto, Hora(49));
        Assert.Equal(AvaliacaoPose.Aprovada, fechada.Situacao);
        Assert.Equal(Hora(48), fechada.Em);
    }

    [Theory]
    [InlineData(-6, 0, false)]
    [InlineData(-4, 0, true)]
    [InlineData(29, 0, true)]
    [InlineData(31, 0, false)]
    [InlineData(100, 90, true)] // registrado 90 min depois do fim: vale até 30 min depois do registro
    [InlineData(121, 90, false)]
    public void Foto_ValeAte30MinutosDepoisDoFimOuDoRegistro(int minutos, int registro, bool vale) =>
        Assert.Equal(vale, AvaliacaoPose.IsNoPrazo(Enviada, Enviada.AddMinutes(registro), Enviada.AddMinutes(minutos)));

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(24 * 60, true)]
    [InlineData(24 * 60 + 1, false)]
    public void Refazer_Ate24HorasDepoisDaRecusa(int minutos, bool vale) =>
        Assert.Equal(vale, AvaliacaoPose.IsNoPrazoRefazer(Enviada, Enviada.AddMinutes(minutos)));
}
