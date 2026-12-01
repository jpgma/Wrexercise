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
    [InlineData(-6, false)]
    [InlineData(-4, true)]
    [InlineData(29, true)]
    [InlineData(31, false)]
    public void Foto_ValeAte30MinutosDepoisDoFim(int minutos, bool vale) =>
        Assert.Equal(vale, AvaliacaoPose.IsNoPrazo(Enviada, Enviada.AddMinutes(minutos)));

    [Fact]
    public void PosePendente_SeguraOTreinoVerificado()
    {
        var foto = Foto(2) with { Atividade = new AtividadeConvocacao(Guid.NewGuid(), "Verificada", Hora(1)) };
        var atividade = AvaliacaoPose.ToAtividadeConvocacao(foto, AvaliacaoPose.Avaliar(foto, Hora(2)));
        Assert.True(SituacaoConvocacao.IsPendente(atividade));
    }

    [Fact]
    public void PoseAprovadaDepois_ConcluiNaAprovacao()
    {
        var foto = Foto(1, [Voto(true, 10)]) with
        {
            Atividade = new AtividadeConvocacao(Guid.NewGuid(), "Verificada", Hora(1)),
        };
        var atividade = AvaliacaoPose.ToAtividadeConvocacao(foto, AvaliacaoPose.Avaliar(foto, Hora(11)));
        Assert.Equal("Verificada", atividade.Situacao);
        Assert.Equal(Hora(10), atividade.VerificadaEm);
    }

    [Fact]
    public void PoseRecusada_TiraOTreinoComoUmaRejeicao()
    {
        var foto = Foto(2, [Voto(false, 1), Voto(false, 2)]) with
        {
            Atividade = new AtividadeConvocacao(Guid.NewGuid(), "Verificada", Hora(1)),
        };
        var atividade = AvaliacaoPose.ToAtividadeConvocacao(foto, AvaliacaoPose.Avaliar(foto, Hora(3)));
        Assert.False(SituacaoConvocacao.IsViva(atividade));
        Assert.Equal(Hora(2), atividade.ResolvidaEm);
    }
}
