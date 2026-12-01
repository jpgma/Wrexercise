using Wrexercise.Features.Jogo;

namespace Wrexercise.UnitTests.Features.Jogo;

/// <summary>O IMITA EU! na Convocação: a pose decide o treino, e o álbum e a melhor pose encerram (decisão 0094).</summary>
public class ImitaEuTests
{
    private static readonly Guid Anfitriao = Guid.NewGuid();
    private static readonly Guid Bia = Guid.NewGuid();
    private static readonly Guid Caio = Guid.NewGuid();
    private static readonly Guid Duda = Guid.NewGuid();

    private static readonly DateTimeOffset Criada = Fadiga.InicioRegras2.AddDays(2);

    private static readonly DateTimeOffset Prazo = Criada + SituacaoConvocacao.Duracao;

    private static DateTimeOffset Hora(double horas) => Criada.AddHours(horas);

    private static ParticipanteConvocacao P(Guid id, string? decisao = "Aceita") =>
        new(id, id == Anfitriao ? "Ana" : "Outro", decisao, decisao is null ? null : Hora(0));

    /// <summary>Uma pose num treino verificado, com 1 revisor; o voto decide.</summary>
    private static FotoPose Pose(Guid usuario, bool? vale, double horas = 1, string situacao = "Verificada") =>
        new(Guid.NewGuid(), Guid.NewGuid(),
            new AtividadeConvocacao(usuario, situacao, situacao == "Verificada" ? Hora(horas) : null),
            Hora(horas), Hora(horas), 1, 0,
            vale is { } v ? [new VotoPose(Guid.NewGuid(), v, Hora(horas + 1))] : []);

    private static ConvocacaoCarregada Avaliar(
        IReadOnlyList<ParticipanteConvocacao> outros,
        IReadOnlyList<FotoPose> poses,
        DateTimeOffset agora,
        IReadOnlyList<VotoMelhorPose>? votos = null)
    {
        var participantes = new List<ParticipanteConvocacao> { P(Anfitriao) };
        participantes.AddRange(outros);
        return SituacaoConvocacao.Avaliar(
            new ConvocacaoFatos(Guid.NewGuid(), Guid.NewGuid(), Anfitriao, Guid.NewGuid(), CodigoCarta.ImitaEu,
                120, null, Criada, Prazo, participantes, [], poses, votos ?? []),
            agora);
    }

    private static string Situacao(ConvocacaoCarregada c, Guid usuario) => c.Get(usuario)!.Situacao;

    [Fact]
    public void PoseAprovada_Conclui()
    {
        var c = Avaliar([P(Bia)], [Pose(Bia, true)], Hora(3));
        Assert.Equal(SituacaoConvocacao.Concluida, Situacao(c, Bia));
        Assert.Equal(Hora(2), c.GetCumprida(Bia));
        Assert.Equal(30, c.GetRecompensa(Bia));
    }

    [Fact]
    public void PoseEmAvaliacao_AguardaMesmoComOTreinoVerificado()
    {
        var c = Avaliar([P(Bia)], [Pose(Bia, null)], Hora(3));
        Assert.Equal(SituacaoConvocacao.AguardandoVerificacao, Situacao(c, Bia));
    }

    [Fact]
    public void PoseRecusada_DaPraTentarDeNovo()
    {
        var recusada = Pose(Bia, false);
        Assert.Equal(SituacaoConvocacao.Participando, Situacao(Avaliar([P(Bia)], [recusada], Hora(3)), Bia));

        var c = Avaliar([P(Bia)], [recusada, Pose(Bia, true, 30)], Hora(32));
        Assert.Equal(SituacaoConvocacao.Concluida, Situacao(c, Bia));
    }

    [Fact]
    public void PoseRecusada_FalhaNoPrazo()
    {
        var c = Avaliar([P(Bia)], [Pose(Bia, false)], Prazo.AddHours(1));
        Assert.Equal(SituacaoConvocacao.Falhou, Situacao(c, Bia));
        Assert.Equal(MotivoFadiga.Falha, c.GetGatilho(Bia)!.Motivo);
    }

    [Fact]
    public void TreinoSemFotoDaPose_NaoConta()
    {
        var c = Avaliar([P(Bia)], [], Prazo.AddHours(1));
        Assert.Equal(SituacaoConvocacao.Falhou, Situacao(c, Bia));
    }

    [Fact]
    public void Album_UmaFotoPorPessoaQueCumpriu()
    {
        var c = Avaliar([P(Bia), P(Caio)], [Pose(Bia, true, 1), Pose(Bia, true, 5), Pose(Caio, false)], Hora(10));
        var album = Assert.Single(c.Album!);
        Assert.Equal(Bia, album.UsuarioId);
    }

    [Fact]
    public void Votacao_SoComAConvocacaoEncerradaEDuasFotos()
    {
        Assert.Null(Avaliar([P(Bia)], [Pose(Bia, true), Pose(Anfitriao, true)], Hora(10)).Votacao);
        Assert.Null(Avaliar([P(Bia)], [Pose(Bia, true)], Prazo.AddHours(1)).Votacao);

        var c = Avaliar([P(Bia)], [Pose(Bia, true), Pose(Anfitriao, true)], Prazo.AddHours(1));
        Assert.True(c.Votacao!.Aberta);
        Assert.Equal(Prazo, c.Votacao.AbreEm);
        Assert.Equal(Prazo + MelhorPose.Duracao, c.Votacao.FechaEm);
    }

    [Fact]
    public void MelhorPose_EmpateDaBonusParaTodosEVotoNaPropriaFotoNaoConta()
    {
        var bia = Pose(Bia, true);
        var caio = Pose(Caio, true);
        var ana = Pose(Anfitriao, true);
        IReadOnlyList<VotoMelhorPose> votos =
        [
            new(Duda, bia.EvidenciaId),
            new(Anfitriao, caio.EvidenciaId),
            new(Bia, bia.EvidenciaId), // na própria foto: não conta
        ];

        var aberta = Avaliar([P(Bia), P(Caio)], [bia, caio, ana], Prazo.AddHours(1), votos);
        Assert.Empty(aberta.Votacao!.Vencedores);
        Assert.Equal(30, aberta.GetEnergia(Bia));

        var fechada = Avaliar([P(Bia), P(Caio)], [bia, caio, ana], Prazo.AddHours(49), votos);
        Assert.Equal(new[] { Bia, Caio }.Order(), fechada.Votacao!.Vencedores.Order());
        Assert.Equal(30 + MelhorPose.Bonus, fechada.GetEnergia(Bia));
        Assert.Equal(30 + MelhorPose.Bonus, fechada.GetEnergia(Caio));
        Assert.False(fechada.Votacao.IsVencedor(Anfitriao));
    }

    [Fact]
    public void MelhorPose_SemVotosNinguemGanha()
    {
        var c = Avaliar([P(Bia)], [Pose(Bia, true), Pose(Anfitriao, true)], Prazo.AddHours(60));
        Assert.Empty(c.Votacao!.Vencedores);
    }
}
