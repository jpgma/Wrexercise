using Wrexercise.Features.Jogo;

namespace Wrexercise.UnitTests.Features.Jogo;

/// <summary>
/// O IMITA EU! na Convocação (decisão 0094): todo treino de quem participa precisa da pose aprovada, a pose recusada
/// pode ser refeita uma vez, e o álbum e a melhor pose encerram.
/// </summary>
public class ImitaEuTests
{
    private static readonly Guid Anfitriao = Guid.NewGuid();
    private static readonly Guid Bia = Guid.NewGuid();
    private static readonly Guid Caio = Guid.NewGuid();
    private static readonly Guid Duda = Guid.NewGuid();

    private static readonly DateTimeOffset Criada = Fadiga.InicioRegras2.AddDays(2);

    private static readonly DateTimeOffset Prazo = Criada + SituacaoConvocacao.Duracao;

    private static DateTimeOffset Hora(double horas) => Criada.AddHours(horas);

    private static ParticipanteConvocacao P(
        Guid id, string? decisao = "Aceita", double entrou = 0, Guid? album = null) =>
        new(id, id == Anfitriao ? "Ana" : "Outro", decisao, decisao is null ? null : Hora(entrou),
            EvidenciaAlbumId: album);

    /// <summary>Um treino terminado e registrado na mesma hora.</summary>
    private static AtividadeConvocacao Treino(Guid usuario, double horas, string situacao = "Verificada") =>
        new(usuario, situacao, situacao == "Verificada" ? Hora(horas) : null, null, Guid.NewGuid(), Hora(horas),
            Hora(horas));

    /// <summary>Uma pose com 1 revisor: o voto, uma hora depois do envio, decide.</summary>
    private static FotoPose Pose(AtividadeConvocacao treino, bool? vale, double? enviada = null)
    {
        var em = enviada is { } h ? Hora(h) : treino.SubmittedAt!.Value;
        return new FotoPose(treino.AtividadeId, Guid.NewGuid(), treino, em, treino.SubmittedAt!.Value, 1, 0,
            vale is { } v ? [new VotoPose(Guid.NewGuid(), v, em.AddHours(1))] : []);
    }

    private static ConvocacaoCarregada Avaliar(
        IReadOnlyList<ParticipanteConvocacao> outros,
        IReadOnlyList<AtividadeConvocacao> treinos,
        IReadOnlyList<FotoPose> poses,
        DateTimeOffset agora,
        IReadOnlyList<VotoMelhorPose>? votos = null,
        ParticipanteConvocacao? anfitriao = null)
    {
        var participantes = new List<ParticipanteConvocacao> { anfitriao ?? P(Anfitriao) };
        participantes.AddRange(outros);
        return SituacaoConvocacao.Avaliar(
            new ConvocacaoFatos(Guid.NewGuid(), Guid.NewGuid(), Anfitriao, Guid.NewGuid(), CodigoCarta.ImitaEu,
                120, null, Criada, Prazo, participantes, treinos, poses, votos ?? []),
            agora);
    }

    private static string Situacao(ConvocacaoCarregada c, Guid usuario) => c.Get(usuario)!.Situacao;

    private static TreinoPose TreinoDe(ConvocacaoCarregada c, AtividadeConvocacao treino) =>
        c.Treinos!.Single(t => t.AtividadeId == treino.AtividadeId);

    [Fact]
    public void TodosOsTreinosComPoseAprovada_ConcluiSoNoPrazo()
    {
        var t1 = Treino(Bia, 1);
        var t2 = Treino(Bia, 30);
        var c = Avaliar([P(Bia)], [t1, t2], [Pose(t1, true), Pose(t2, true)], Hora(40));
        Assert.Equal(SituacaoConvocacao.Participando, Situacao(c, Bia));
        Assert.Equal(0, c.GetRecompensa(Bia));

        c = Avaliar([P(Bia)], [t1, t2], [Pose(t1, true), Pose(t2, true)], Prazo.AddHours(1));
        Assert.Equal(SituacaoConvocacao.Concluida, Situacao(c, Bia));
        Assert.Equal(Prazo, c.GetCumprida(Bia));
        Assert.Equal(30, c.GetRecompensa(Bia));
    }

    [Fact]
    public void TreinoSemPose_FalhaQuandoOPrazoDaFotoAcaba()
    {
        var feito = Treino(Bia, 1);
        var semPose = Treino(Bia, 5);
        var ainda = Avaliar([P(Bia)], [feito, semPose], [Pose(feito, true)], Hora(5.4));
        Assert.Equal(SituacaoConvocacao.Participando, Situacao(ainda, Bia));
        Assert.Equal(AvaliacaoPose.SemPose, TreinoDe(ainda, semPose).Situacao);
        Assert.Equal(Hora(5.5), TreinoDe(ainda, semPose).PrazoEm);

        var c = Avaliar([P(Bia)], [feito, semPose], [Pose(feito, true)], Hora(6));
        Assert.Equal(SituacaoConvocacao.Falhou, Situacao(c, Bia));
        Assert.Equal(Hora(5.5) + AvaliacaoPose.FolgaEnvio, c.Get(Bia)!.Em);
        Assert.Equal(MotivoFadiga.Falha, c.GetGatilho(Bia)!.Motivo);
        Assert.Equal(AvaliacaoPose.PoseFaltou, TreinoDe(c, semPose).Situacao);
    }

    [Fact]
    public void PoseRecusada_RefeitaEAprovada_Conclui()
    {
        var treino = Treino(Bia, 1);
        var recusada = Pose(treino, false);
        var c = Avaliar([P(Bia)], [treino], [recusada], Hora(3));
        Assert.Equal(SituacaoConvocacao.Participando, Situacao(c, Bia));
        Assert.Equal(AvaliacaoPose.Refazer, TreinoDe(c, treino).Situacao);
        Assert.Equal(Hora(2) + AvaliacaoPose.PrazoRefazer, TreinoDe(c, treino).PrazoEm);

        c = Avaliar([P(Bia)], [treino], [recusada, Pose(treino, true, 10)], Prazo.AddHours(1));
        Assert.Equal(SituacaoConvocacao.Concluida, Situacao(c, Bia));
    }

    [Fact]
    public void PoseRecusada_SemRefazerEm24Horas_Falha()
    {
        var treino = Treino(Bia, 1);
        var c = Avaliar([P(Bia)], [treino], [Pose(treino, false)], Hora(27));
        Assert.Equal(SituacaoConvocacao.Falhou, Situacao(c, Bia));
        Assert.Equal(Hora(26) + AvaliacaoPose.FolgaEnvio, c.Get(Bia)!.Em);
    }

    [Fact]
    public void PoseRecusadaDuasVezes_FalhaNaSegundaRecusa()
    {
        var treino = Treino(Bia, 1);
        var c = Avaliar([P(Bia)], [treino], [Pose(treino, false), Pose(treino, false, 10)], Hora(12));
        Assert.Equal(SituacaoConvocacao.Falhou, Situacao(c, Bia));
        Assert.Equal(Hora(11), c.Get(Bia)!.Em);
        Assert.Equal(AvaliacaoPose.Recusada, TreinoDe(c, treino).Situacao);
    }

    [Fact]
    public void PoseEmAvaliacao_AguardaDepoisDoPrazo()
    {
        var treino = Treino(Bia, 160);
        var c = Avaliar([P(Bia)], [treino], [Pose(treino, null)], Prazo.AddHours(1));
        Assert.Equal(SituacaoConvocacao.AguardandoVerificacao, Situacao(c, Bia));
        Assert.Equal(SituacaoConvocacao.AguardandoVerificacao, c.Situacao);
    }

    [Fact]
    public void PoseAprovadaComOTreinoAindaEmAvaliacao_Aguarda()
    {
        var treino = Treino(Bia, 1, "AguardandoFeedback");
        var c = Avaliar([P(Bia)], [treino], [Pose(treino, true)], Prazo.AddHours(1));
        Assert.Equal(SituacaoConvocacao.AguardandoVerificacao, Situacao(c, Bia));
    }

    [Fact]
    public void TreinoRejeitado_FicaDeFora()
    {
        var bom = Treino(Bia, 1);
        var rejeitado = Treino(Bia, 5, "Rejeitada");
        var c = Avaliar([P(Bia)], [bom, rejeitado], [Pose(bom, true)], Prazo.AddHours(1));
        Assert.Equal(SituacaoConvocacao.Concluida, Situacao(c, Bia));
    }

    [Fact]
    public void TreinoDeAntesDoToDentro_SemPose_NaoPedePose()
    {
        var antes = Treino(Bia, 2);
        var depois = Treino(Bia, 10);
        var c = Avaliar([P(Bia, entrou: 5)], [antes, depois], [Pose(depois, true)], Prazo.AddHours(1));
        Assert.Equal(SituacaoConvocacao.Concluida, Situacao(c, Bia));
        Assert.DoesNotContain(c.Treinos!, t => t.AtividadeId == antes.AtividadeId);
    }

    [Fact]
    public void TreinoRegistradoDepoisDoPrazo_NaoEntra()
    {
        var bom = Treino(Bia, 1);
        var tarde = Treino(Bia, 160) with { SubmittedAt = Prazo.AddHours(2) };
        var c = Avaliar([P(Bia)], [bom, tarde], [Pose(bom, true)], Prazo.AddHours(3));
        Assert.Equal(SituacaoConvocacao.Concluida, Situacao(c, Bia));
    }

    [Fact]
    public void SemTreino_FalhaNoPrazo()
    {
        var c = Avaliar([P(Bia)], [], [], Prazo.AddHours(1));
        Assert.Equal(SituacaoConvocacao.Falhou, Situacao(c, Bia));
        Assert.Equal(Prazo, c.Get(Bia)!.Em);
    }

    [Fact]
    public void Album_AEscolhidaOuAMaisRecente()
    {
        var b1 = Treino(Bia, 1);
        var b2 = Treino(Bia, 5);
        var c1 = Treino(Caio, 1);
        var c2 = Treino(Caio, 5);
        var poses = new[] { Pose(b1, true), Pose(b2, true), Pose(c1, true), Pose(c2, true) };
        var c = Avaliar(
            [P(Bia), P(Caio, album: poses[2].EvidenciaId)], [b1, b2, c1, c2], poses, Prazo.AddHours(1));

        Assert.Equal(poses[1].EvidenciaId, c.Album!.Single(p => p.UsuarioId == Bia).EvidenciaId);
        Assert.Equal(poses[2].EvidenciaId, c.Album!.Single(p => p.UsuarioId == Caio).EvidenciaId);
    }

    [Fact]
    public void Votacao_SoComAConvocacaoEncerradaEDuasFotos()
    {
        var bia = Treino(Bia, 1);
        var ana = Treino(Anfitriao, 1);
        IReadOnlyList<AtividadeConvocacao> treinos = [bia, ana];
        IReadOnlyList<FotoPose> poses = [Pose(bia, true), Pose(ana, true)];
        Assert.Null(Avaliar([P(Bia)], treinos, poses, Hora(10)).Votacao);
        Assert.Null(Avaliar([P(Bia)], [bia], [poses[0]], Prazo.AddHours(1)).Votacao);

        var c = Avaliar([P(Bia)], treinos, poses, Prazo.AddHours(1));
        Assert.True(c.Votacao!.Aberta);
        Assert.Equal(Prazo, c.Votacao.AbreEm);
        Assert.Equal(Prazo + MelhorPose.Duracao, c.Votacao.FechaEm);
    }

    [Fact]
    public void MelhorPose_EmpateDaBonusParaTodosEVotoNaPropriaFotoNaoConta()
    {
        var tb = Treino(Bia, 1);
        var tc = Treino(Caio, 1);
        var ta = Treino(Anfitriao, 1);
        var bia = Pose(tb, true);
        var caio = Pose(tc, true);
        var ana = Pose(ta, true);
        IReadOnlyList<VotoMelhorPose> votos =
        [
            new(Duda, bia.EvidenciaId),
            new(Anfitriao, caio.EvidenciaId),
            new(Bia, bia.EvidenciaId), // na própria foto: não conta
        ];

        var aberta = Avaliar([P(Bia), P(Caio)], [tb, tc, ta], [bia, caio, ana], Prazo.AddHours(1), votos);
        Assert.Empty(aberta.Votacao!.Vencedores);
        Assert.Equal(30, aberta.GetEnergia(Bia));

        var fechada = Avaliar([P(Bia), P(Caio)], [tb, tc, ta], [bia, caio, ana], Prazo.AddHours(49), votos);
        Assert.Equal(new[] { Bia, Caio }.Order(), fechada.Votacao!.Vencedores.Order());
        Assert.Equal(30 + MelhorPose.Bonus, fechada.GetEnergia(Bia));
        Assert.Equal(30 + MelhorPose.Bonus, fechada.GetEnergia(Caio));
        Assert.False(fechada.Votacao.IsVencedor(Anfitriao));
    }
}
