using Wrexercise.Features.Jogo;

namespace Wrexercise.UnitTests.Features.Jogo;

/// <summary>Decisão 0093: a VOCÊ VAI DE… pede que o próximo treino seja do tipo escolhido por quem jogou.</summary>
public class VoceVaiDeTests
{
    private static readonly TimeSpan Fuso = TimeSpan.FromHours(-3);

    // Segunda, 23/11/2026, 15:00 no fuso do grupo: na regra do próximo treino.
    private static readonly DateTimeOffset Envio = new(2026, 11, 23, 15, 0, 0, Fuso);
    private static readonly DateTimeOffset Aceite = Envio.AddHours(1);
    private static readonly DateTimeOffset Prazo = Envio.AddHours(48);

    private static JogadaEstado Jogada(string tipo = "Natacao", string? fusao = null, int? alvo = null) =>
        new(CodigoCarta.VoceVaiDe, Envio, Prazo, "Aceita", Aceite, alvo, null, fusao, tipo);

    private static AtividadeJogada Atividade(
        string tipo,
        int hora = 12,
        int duracao = 3600,
        bool verificada = true,
        int registro = 1,
        bool antes = false) =>
        new(new DateTime(2026, 11, antes ? 23 : 24, antes ? 15 : hora, antes ? 10 : 0, 0), tipo, duracao, verificada,
            Aceite.AddHours(registro), antes);

    private static DateTimeOffset Em(int dia, int hora) => new(2026, 11, dia, hora, 0, 0, Fuso);

    [Fact]
    public void ProximoTreinoDoTipoEscolhido_Concluida() =>
        Assert.Equal(
            SituacaoJogada.Concluida,
            SituacaoJogada.Calcular(Jogada(), [Atividade("Natacao")], Em(24, 13)));

    [Fact]
    public void ProximoTreinoDeOutroTipo_Falha_MesmoComOutroDepoisQueCumpre()
    {
        var (situacao, falhouEm) = SituacaoJogada.Avaliar(
            Jogada(),
            [Atividade("Corrida", registro: 1), Atividade("Natacao", registro: 2)],
            Em(24, 13));

        Assert.Equal(SituacaoJogada.Falhou, situacao);
        Assert.Equal(Aceite.AddHours(1), falhouEm);
    }

    [Fact]
    public void TreinoDeAntesDoAceite_DoTipoEscolhido_Cumpre() =>
        Assert.Equal(
            SituacaoJogada.Concluida,
            SituacaoJogada.Calcular(Jogada(), [Atividade("Natacao", antes: true)], Em(24, 13)));

    [Fact]
    public void TreinoDeAntesDoAceite_DeOutroTipo_NaoFazFalhar() =>
        Assert.Equal(
            SituacaoJogada.Aceita,
            SituacaoJogada.Calcular(Jogada(), [Atividade("Corrida", antes: true)], Em(24, 13)));

    [Fact]
    public void Fusao_ComMais20Min_PedeOTipoEADuracaoNoMesmoTreino()
    {
        var jogada = Jogada(fusao: CodigoCarta.Mais20Min, alvo: 3000);

        Assert.Equal(
            SituacaoJogada.Concluida,
            SituacaoJogada.Calcular(jogada, [Atividade("Natacao", duracao: 3000)], Em(24, 13)));
        Assert.Equal(
            SituacaoJogada.Falhou,
            SituacaoJogada.Calcular(jogada, [Atividade("Natacao", duracao: 1800)], Em(24, 13)));
        Assert.Equal(
            SituacaoJogada.Falhou,
            SituacaoJogada.Calcular(jogada, [Atividade("Corrida", duracao: 3600)], Em(24, 13)));
    }

    [Fact]
    public void Fusao_ComAntesDas8_TreinoForaDaJanela_NaoContaNemFalha() =>
        Assert.Equal(
            SituacaoJogada.Aceita,
            SituacaoJogada.Calcular(
                Jogada(fusao: CodigoCarta.AntesDas8), [Atividade("Corrida", hora: 18)], Em(24, 19)));

    [Fact]
    public void Catalogo_VoceVaiDeCustaCinquentaEContrapropostaVinte()
    {
        var provocacao = CatalogoCartas.Find(CodigoCarta.VoceVaiDe)!;
        var resposta = CatalogoCartas.Find(CodigoCarta.Contraproposta)!;

        Assert.Equal((TipoCarta.Provocacao, 50), (provocacao.Tipo, provocacao.Preco));
        Assert.Equal((TipoCarta.Resposta, 20), (resposta.Tipo, resposta.Preco));
        Assert.Empty(CatalogoCartas.GetEquivalentes(CodigoCarta.VoceVaiDe));
    }

    [Theory]
    [InlineData(CodigoCarta.Variedade, false)]
    [InlineData(CodigoCarta.Mais10Min, true)]
    [InlineData(CodigoCarta.Mais20Min, true)]
    [InlineData(CodigoCarta.FimDeSemana, true)]
    [InlineData(CodigoCarta.AntesDas8, true)]
    public void Fusao_SoNaoCombinaComVariedade(string outra, bool pode)
    {
        var voceVaiDe = CatalogoCartas.Find(CodigoCarta.VoceVaiDe)!;
        Assert.Equal(pode, CatalogoCartas.PodeFundir(voceVaiDe, CatalogoCartas.Find(outra)!));
        Assert.Equal(pode, CatalogoCartas.PodeFundir(CatalogoCartas.Find(outra)!, voceVaiDe));
    }

    [Fact]
    public void TiposEscolhiveis_SemOutroNemEsporte()
    {
        Assert.DoesNotContain("Outro", CatalogoCartas.TiposEscolhiveis);
        Assert.DoesNotContain("Esporte", CatalogoCartas.TiposEscolhiveis);
        Assert.Equal(10, CatalogoCartas.TiposEscolhiveis.Count);
    }

    [Theory]
    [InlineData(true, "Natacao", true)]
    [InlineData(true, null, false)]
    [InlineData(true, "Outro", false)]
    [InlineData(false, null, true)]
    [InlineData(false, "Natacao", false)]
    public void TipoValido_SoQuandoAJogadaExige(bool exige, string? tipo, bool valido) =>
        Assert.Equal(valido, JogarCarta.IsTipoValido(exige, tipo));
}
