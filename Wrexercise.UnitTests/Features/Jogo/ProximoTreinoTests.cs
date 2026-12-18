using Wrexercise.Features.Jogo;
using Wrexercise.Features.Jogo.Contracts;

namespace Wrexercise.UnitTests.Features.Jogo;

/// <summary>Decisão 0075: só o próximo treino depois do aceite vale, e a ANTES DAS 8 olha o fim do treino.</summary>
public class ProximoTreinoTests
{
    private static readonly TimeSpan Fuso = TimeSpan.FromHours(-3);

    // Segunda, 23/11/2026, 15:00 no fuso do grupo: depois de ObjetivoCarta.InicioProximoTreino.
    private static readonly DateTimeOffset Envio = new(2026, 11, 23, 15, 0, 0, Fuso);
    private static readonly DateTimeOffset Aceite = Envio.AddHours(1);
    private static readonly DateTimeOffset Prazo = Envio.AddHours(48);

    private static JogadaEstado Jogada(
        string codigo = CodigoCarta.Variedade,
        int? alvo = null,
        string? fusao = null,
        DateTimeOffset? envio = null,
        DateTimeOffset? prazo = null) =>
        new(codigo, envio ?? Envio, prazo ?? Prazo, "Aceita", (envio ?? Envio).AddHours(1), alvo, "Corrida", fusao);

    /// <param name="registro">Horas depois do aceite em que o treino foi registrado: define a ordem.</param>
    /// <param name="antes">Começou antes do aceite (decisão 0076).</param>
    private static AtividadeJogada Atividade(
        string tipo = "Musculacao",
        int dia = 24,
        int hora = 12,
        int minuto = 0,
        int duracao = 3600,
        bool verificada = true,
        int registro = 1,
        bool antes = false) =>
        new(new DateTime(2026, 11, dia, hora, minuto, 0), tipo, duracao, verificada, Aceite.AddHours(registro), antes);

    /// <summary>Um treino que começou entre a chegada da carta (segunda, 15:00) e o aceite (16:00).</summary>
    private static AtividadeJogada AntesDoAceite(
        string tipo = "Musculacao",
        int duracao = 3600,
        bool verificada = true,
        int registro = 1) =>
        Atividade(tipo, dia: 23, hora: 15, minuto: 10, duracao: duracao, verificada: verificada, registro: registro, antes: true);

    private static DateTimeOffset Em(int dia, int hora) => new(2026, 11, dia, hora, 0, 0, Fuso);

    // Decisão 0097: desafio de 1h, Yoga com mínimo de 30 min e Ciclismo com 1h30.
    private const int MinimoGeral = 3600;
    private const int MinimoYoga = 1800;
    private const int MinimoCiclismo = 5400;

    private static AtividadeJogada Yoga(int minutos, int registro = 1) =>
        Atividade("Yoga", duracao: minutos * 60, registro: registro) with { MinimoTipoSegundos = MinimoYoga };

    private static AtividadeJogada Musculacao(int minutos, int registro = 1) =>
        Atividade(duracao: minutos * 60, registro: registro) with { MinimoTipoSegundos = MinimoGeral };

    private static AtividadeJogada Ciclismo(int minutos, int registro = 1) =>
        Atividade("Ciclismo", duracao: minutos * 60, registro: registro) with { MinimoTipoSegundos = MinimoCiclismo };

    [Theory]
    [InlineData(50, SituacaoJogada.Concluida)]
    [InlineData(49, SituacaoJogada.Aceita)]
    public void Mais20Min_TipoComMinimoMenor_PedeOMinimoDoTipoMais20(int minutos, string esperada) =>
        Assert.Equal(
            esperada,
            SituacaoJogada.Calcular(Jogada(CodigoCarta.Mais20Min, alvo: 4800), [Yoga(minutos)], Em(24, 13)));

    [Theory]
    [InlineData(100, SituacaoJogada.Concluida)]
    [InlineData(80, SituacaoJogada.Aceita)]
    public void Mais10Min_TipoComMinimoMaior_PedeOMinimoDoTipoMais10(int minutos, string esperada) =>
        Assert.Equal(
            esperada,
            SituacaoJogada.Calcular(Jogada(CodigoCarta.Mais10Min, alvo: 4200), [Ciclismo(minutos)], Em(24, 13)));

    [Fact]
    public void Mais20Min_DiaMisto_SomaAsPartesDeCadaTipo()
    {
        var jogada = Jogada(CodigoCarta.Mais20Min, alvo: 4800);

        // 25 de 50 min de Yoga (50%) + 40 de 80 min de musculação (50%).
        Assert.Equal(
            SituacaoJogada.Concluida,
            SituacaoJogada.Calcular(jogada, [Yoga(25), Musculacao(40, registro: 2)], Em(24, 13)));
        Assert.Equal(
            SituacaoJogada.Aceita,
            SituacaoJogada.Calcular(jogada, [Yoga(25), Musculacao(39, registro: 2)], Em(24, 13)));
    }

    [Fact]
    public void Mais20Min_PartesQueNaoFechamNaDivisao_ContamComoODiaDoDesafio()
    {
        // Três treinos de um terço do alvo: o resíduo da divisão não perde o dia.
        var terco = Atividade(duracao: 1000) with { MinimoTipoSegundos = 1800 };

        Assert.Equal(
            SituacaoJogada.Concluida,
            SituacaoJogada.Calcular(
                Jogada(CodigoCarta.Mais20Min, alvo: 4800),
                [terco, terco with { RegistradaEm = Aceite.AddHours(2) }, terco with { RegistradaEm = Aceite.AddHours(3) }],
                Em(24, 13)));
    }

    [Fact]
    public void Mais20Min_ComMinimoPorTipo_FalhaNoFimDoDiaSemASoma()
    {
        var (situacao, falhouEm) = SituacaoJogada.Avaliar(
            Jogada(CodigoCarta.Mais20Min, alvo: 4800),
            [Yoga(49)],
            Em(25, 1),
            new DateTime(2026, 11, 25, 1, 0, 0));

        Assert.Equal(SituacaoJogada.Falhou, situacao);
        Assert.Equal(Em(25, 0), falhouEm);
    }

    [Fact]
    public void Fusao_CartasDeDuracao_PedemOMinimoDoTipoMaisOsMinutosDasDuas()
    {
        var jogada = Jogada(CodigoCarta.Mais10Min, alvo: 5400, fusao: CodigoCarta.Mais20Min);

        // Yoga: 30 + 30 min. Na Fusão vale um treino só, sem somar o dia.
        Assert.Equal(SituacaoJogada.Concluida, SituacaoJogada.Calcular(jogada, [Yoga(60)], Em(24, 13)));
        Assert.Equal(SituacaoJogada.Falhou, SituacaoJogada.Calcular(jogada, [Yoga(59)], Em(24, 13)));
        Assert.Equal(SituacaoJogada.Falhou, SituacaoJogada.Calcular(jogada, [Musculacao(89)], Em(24, 13)));
    }

    [Fact]
    public void Mais20Min_SemMinimoDoTipo_SegueOAlvoUnico()
    {
        var jogada = Jogada(CodigoCarta.Mais20Min, alvo: 4800);

        Assert.Equal(
            SituacaoJogada.Aceita,
            SituacaoJogada.Calcular(jogada, [Atividade("Yoga", duracao: 3000)], Em(24, 13)));
        Assert.Equal(
            SituacaoJogada.Concluida,
            SituacaoJogada.Calcular(jogada, [Atividade("Yoga", duracao: 4800)], Em(24, 13)));
    }

    [Fact]
    public void ProximoTreinoCumpre_Concluida() =>
        Assert.Equal(
            SituacaoJogada.Concluida,
            SituacaoJogada.Calcular(Jogada(), [Atividade()], Em(24, 13)));

    [Fact]
    public void ProximoTreinoNaoCumpre_FalhaNoRegistro_MesmoComOutroQueCumpre()
    {
        var (situacao, falhouEm) = SituacaoJogada.Avaliar(
            Jogada(),
            [Atividade(tipo: "Corrida", registro: 1), Atividade(tipo: "Musculacao", registro: 2)],
            Em(24, 13));

        Assert.Equal(SituacaoJogada.Falhou, situacao);
        Assert.Equal(Aceite.AddHours(1), falhouEm);
    }

    [Fact]
    public void ProximoTreinoPendenteQueNaoCumpre_JaFalha() =>
        Assert.Equal(
            SituacaoJogada.Falhou,
            SituacaoJogada.Calcular(Jogada(), [Atividade(tipo: "Corrida", verificada: false)], Em(24, 13)));

    [Fact]
    public void ProximoTreino_EOPrimeiroRegistrado_NaoOPrimeiroAComecar() =>
        // O de terça foi registrado depois do de quarta: a vez é a do primeiro registro.
        Assert.Equal(
            SituacaoJogada.Concluida,
            SituacaoJogada.Calcular(
                Jogada(),
                [Atividade(dia: 25, registro: 1), Atividade(tipo: "Corrida", dia: 24, registro: 2)],
                Em(25, 13)));

    [Fact]
    public void SemTreino_AindaValendo_EExpiraNoPrazo()
    {
        Assert.Equal(SituacaoJogada.Aceita, SituacaoJogada.Calcular(Jogada(), [], Em(24, 13)));
        Assert.Equal(SituacaoJogada.Expirada, SituacaoJogada.Calcular(Jogada(), [], Prazo.AddMinutes(1)));
    }

    [Theory]
    [InlineData(7, 0, 3600, true)] // termina às 8:00 em ponto
    [InlineData(6, 30, 1800, true)]
    [InlineData(7, 30, 3600, false)] // começa antes, mas termina 8:30
    [InlineData(23, 30, 3600, false)] // vira a meia-noite: não é treino da manhã
    public void AntesDas8_OlhaOFimDoTreino(int hora, int minuto, int duracao, bool cumpre) =>
        Assert.Equal(
            cumpre,
            ObjetivoCarta.Cumpre(
                Jogada(CodigoCarta.AntesDas8),
                Atividade(hora: hora, minuto: minuto, duracao: duracao)));

    [Fact]
    public void AntesDas8_JogadaAntiga_OlhaOInicio()
    {
        var antiga = Jogada(CodigoCarta.AntesDas8, envio: Em(19, 15), prazo: Em(21, 8));

        Assert.True(ObjetivoCarta.Cumpre(antiga, Atividade(dia: 20, hora: 7, minuto: 30, duracao: 3600)));
    }

    [Fact]
    public void JogadaAntiga_QualquerTreinoNoPrazoConta() =>
        Assert.Equal(
            SituacaoJogada.Concluida,
            SituacaoJogada.Calcular(
                Jogada(envio: Em(19, 15), prazo: Em(21, 15)),
                [Atividade(tipo: "Corrida", dia: 20, registro: 1), Atividade(dia: 20, registro: 2)],
                Em(20, 18)));

    [Fact]
    public void Duracao_SomaODiaDoProximoTreino() =>
        Assert.Equal(
            SituacaoJogada.Concluida,
            SituacaoJogada.Calcular(
                Jogada(CodigoCarta.Mais10Min, alvo: 4200),
                [Atividade(hora: 8, duracao: 2100, registro: 1), Atividade(hora: 18, duracao: 2100, registro: 2)],
                Em(24, 20)));

    [Fact]
    public void Duracao_DiaEmAndamento_AindaValendo() =>
        Assert.Equal(
            SituacaoJogada.Aceita,
            SituacaoJogada.Calcular(
                Jogada(CodigoCarta.Mais10Min, alvo: 4200),
                [Atividade(hora: 8, duracao: 2100)],
                Em(24, 20)));

    [Fact]
    public void Duracao_DiaAcabaSemASoma_FalhaNaMeiaNoite()
    {
        // O treino de quarta não salva: só o dia do próximo treino conta.
        var (situacao, falhouEm) = SituacaoJogada.Avaliar(
            Jogada(CodigoCarta.Mais10Min, alvo: 4200),
            [Atividade(dia: 24, duracao: 2100, registro: 21), Atividade(dia: 25, hora: 7, duracao: 4200, registro: 40)],
            Em(25, 9));

        Assert.Equal(SituacaoJogada.Falhou, situacao);
        Assert.Equal(Em(25, 0), falhouEm);
    }

    [Fact]
    public void Duracao_DiaAcabaDepoisDoPrazo_Expirada() =>
        Assert.Equal(
            SituacaoJogada.Expirada,
            SituacaoJogada.Calcular(
                Jogada(CodigoCarta.Mais10Min, alvo: 4200),
                [Atividade(dia: 25, hora: 10, duracao: 2100)],
                Em(26, 0)));

    [Fact]
    public void Fusao_ProximoTreinoPrecisaCumprirOsDois() =>
        Assert.Equal(
            SituacaoJogada.Falhou,
            SituacaoJogada.Calcular(
                Jogada(CodigoCarta.AntesDas8, fusao: CodigoCarta.Variedade),
                [Atividade(tipo: "Corrida", hora: 6, registro: 1), Atividade(tipo: "Musculacao", hora: 6, dia: 25, registro: 2)],
                Em(25, 9)));

    [Fact]
    public void ConcluiAgora_SoOProximoTreino()
    {
        var primeiro = Guid.NewGuid();
        var segundo = Guid.NewGuid();
        List<(Guid, AtividadeJogada)> candidatas =
        [
            (primeiro, Atividade(tipo: "Corrida", verificada: false, registro: 1)),
            (segundo, Atividade(registro: 2)),
        ];

        Assert.False(JogadasConcluidas.ConcluiAgora(Jogada(), segundo, candidatas));
    }

    [Fact]
    public void ConcluiAgora_ProximoTreinoVerificado()
    {
        var id = Guid.NewGuid();

        Assert.True(JogadasConcluidas.ConcluiAgora(Jogada(), id, [(id, Atividade())]));
    }

    // Decisão 0076: o treino de antes do aceite conta se cumpre e nunca faz a Jogada falhar.

    [Fact]
    public void TreinoAntesDoAceiteQueCumpre_Concluida() =>
        Assert.Equal(
            SituacaoJogada.Concluida,
            SituacaoJogada.Calcular(Jogada(), [AntesDoAceite()], Em(23, 17)));

    [Fact]
    public void TreinoAntesDoAceiteQueCumprePendente_AguardaVerificacao() =>
        Assert.Equal(
            SituacaoJogada.AguardandoVerificacao,
            SituacaoJogada.Calcular(Jogada(), [AntesDoAceite(verificada: false)], Em(23, 17)));

    [Fact]
    public void TreinoAntesDoAceiteQueNaoCumpre_NaoFalha()
    {
        var (situacao, falhouEm) = SituacaoJogada.Avaliar(Jogada(), [AntesDoAceite(tipo: "Corrida")], Em(23, 17));

        Assert.Equal(SituacaoJogada.Aceita, situacao);
        Assert.Null(falhouEm);
        Assert.Equal(
            SituacaoJogada.Expirada,
            SituacaoJogada.Calcular(Jogada(), [AntesDoAceite(tipo: "Corrida")], Prazo.AddMinutes(1)));
    }

    [Fact]
    public void TreinoAntesDoAceite_NaoEAVez_OProximoTreinoDecide()
    {
        // O de antes do aceite foi registrado primeiro e não cumpre; o próximo treino, depois do aceite, cumpre.
        Assert.Equal(
            SituacaoJogada.Concluida,
            SituacaoJogada.Calcular(
                Jogada(),
                [AntesDoAceite(tipo: "Corrida", registro: 1), Atividade(registro: 2)],
                Em(24, 13)));

        // E se o próximo treino não cumpre, a Jogada falha no registro dele, não no do treino de antes.
        var (situacao, falhouEm) = SituacaoJogada.Avaliar(
            Jogada(),
            [AntesDoAceite(tipo: "Corrida", registro: 1), Atividade(tipo: "Corrida", registro: 2)],
            Em(24, 13));
        Assert.Equal(SituacaoJogada.Falhou, situacao);
        Assert.Equal(Aceite.AddHours(2), falhouEm);
    }

    [Fact]
    public void ProximoTreinoFalhou_TreinoAntesDoAceiteQueCumpre_Salva() =>
        Assert.Equal(
            SituacaoJogada.Concluida,
            SituacaoJogada.Calcular(
                Jogada(),
                [Atividade(tipo: "Corrida", registro: 1), AntesDoAceite(registro: 2)],
                Em(24, 13)));

    [Fact]
    public void Duracao_TreinoAntesDoAceiteSomaComODiaDaVez()
    {
        // A carta chega 6:00, o treino das 6:30 é registrado depois do aceite das 7:00, e o da tarde completa a soma.
        var envio = Em(24, 6);
        var jogada = Jogada(CodigoCarta.Mais10Min, alvo: 4200, envio: envio, prazo: envio.AddHours(48));

        Assert.Equal(
            SituacaoJogada.Concluida,
            SituacaoJogada.Calcular(
                jogada,
                [Atividade(hora: 6, minuto: 30, duracao: 2100, registro: 1, antes: true),
                    Atividade(hora: 18, duracao: 2100, registro: 2)],
                Em(24, 20)));
    }

    [Fact]
    public void Duracao_TreinoAntesDoAceiteEmOutroDia_NaoSalvaODiaDaVez()
    {
        var (situacao, falhouEm) = SituacaoJogada.Avaliar(
            Jogada(CodigoCarta.Mais10Min, alvo: 4200),
            [AntesDoAceite(duracao: 2100, registro: 1), Atividade(dia: 24, duracao: 2100, registro: 2)],
            Em(25, 9));

        Assert.Equal(SituacaoJogada.Falhou, situacao);
        Assert.Equal(Em(25, 0), falhouEm);
    }

    [Fact]
    public void Duracao_DiaAntesDoAceiteSozinhoCumpre() =>
        Assert.Equal(
            SituacaoJogada.Concluida,
            SituacaoJogada.Calcular(
                Jogada(CodigoCarta.Mais10Min, alvo: 4200),
                [AntesDoAceite(duracao: 4200)],
                Em(23, 17)));

    [Fact]
    public void Fusao_TreinoAntesDoAceitePrecisaCumprirOsDois()
    {
        var fusao = Jogada(CodigoCarta.AntesDas8, fusao: CodigoCarta.Variedade);
        var cedo = Atividade(tipo: "Musculacao", dia: 23, hora: 6, antes: true);
        var cedoCorrida = Atividade(tipo: "Corrida", dia: 23, hora: 6, antes: true);

        Assert.Equal(SituacaoJogada.Concluida, SituacaoJogada.Calcular(fusao, [cedo], Em(23, 17)));
        Assert.Equal(SituacaoJogada.Aceita, SituacaoJogada.Calcular(fusao, [cedoCorrida], Em(23, 17)));
    }

    [Fact]
    public void AntesDas8_TreinoAntesDoAceite_OlhaOFim() =>
        Assert.Equal(
            SituacaoJogada.Aceita,
            SituacaoJogada.Calcular(
                Jogada(CodigoCarta.AntesDas8),
                [Atividade(dia: 23, hora: 7, minuto: 30, duracao: 3600, antes: true)],
                Em(23, 17)));

    [Fact]
    public void ConcluiAgora_TreinoAntesDoAceiteVerificado()
    {
        var id = Guid.NewGuid();

        Assert.True(JogadasConcluidas.ConcluiAgora(Jogada(), id, [(id, AntesDoAceite())]));
    }

    [Fact]
    public void ConcluiAgora_TreinoAntesDoAceiteQueNaoCumpre_NaoConclui()
    {
        var id = Guid.NewGuid();

        Assert.False(JogadasConcluidas.ConcluiAgora(Jogada(), id, [(id, AntesDoAceite(tipo: "Corrida"))]));
    }

    // Decisão 0086: só o treino na janela da carta é o próximo treino; fora dela, não conta nem faz falhar.

    private static readonly DateTimeOffset FimDoDomingo = Em(30, 0);

    [Fact]
    public void AntesDas8_TreinoDaNoite_NaoContaNemFalha()
    {
        var (situacao, falhouEm) = SituacaoJogada.Avaliar(
            Jogada(CodigoCarta.AntesDas8), [Atividade(dia: 23, hora: 19)], Em(23, 21));

        Assert.Equal(SituacaoJogada.Aceita, situacao);
        Assert.Null(falhouEm);
    }

    [Fact]
    public void AntesDas8_NoiteEDepoisManhaCedo_Concluida() =>
        Assert.Equal(
            SituacaoJogada.Concluida,
            SituacaoJogada.Calcular(
                Jogada(CodigoCarta.AntesDas8),
                [Atividade(dia: 23, hora: 19, registro: 4), Atividade(dia: 24, hora: 6, registro: 16)],
                Em(24, 9)));

    [Fact]
    public void AntesDas8_ManhaQueTerminaDepoisDas8_Falha() =>
        Assert.Equal(
            SituacaoJogada.Falhou,
            SituacaoJogada.Calcular(
                Jogada(CodigoCarta.AntesDas8),
                [Atividade(dia: 23, hora: 19, registro: 4), Atividade(dia: 24, hora: 7, minuto: 30, registro: 17)],
                Em(24, 9)));

    [Fact]
    public void AntesDas8_SoTreinosForaDaJanela_ExpiraNoPrazo() =>
        Assert.Equal(
            SituacaoJogada.Expirada,
            SituacaoJogada.Calcular(
                Jogada(CodigoCarta.AntesDas8),
                [Atividade(dia: 23, hora: 19, registro: 4), Atividade(dia: 24, hora: 18, registro: 27)],
                Prazo.AddMinutes(1)));

    // Decisão 0102: a DEPOIS DAS 18 olha treinos que começam a partir das 18h e pede o fim até a meia-noite.

    [Fact]
    public void DepoisDas18_TreinoDaTarde_NaoContaNemFalha()
    {
        var (situacao, falhouEm) = SituacaoJogada.Avaliar(
            Jogada(CodigoCarta.DepoisDas18), [Atividade(dia: 24, hora: 15)], Em(24, 17));

        Assert.Equal(SituacaoJogada.Aceita, situacao);
        Assert.Null(falhouEm);
    }

    [Theory]
    [InlineData(18, 0, 3600, SituacaoJogada.Concluida)]
    [InlineData(22, 30, 5400, SituacaoJogada.Concluida)] // termina às 00:00 em ponto
    [InlineData(23, 30, 3600, SituacaoJogada.Falhou)] // atravessa a meia-noite
    public void DepoisDas18_FimAteAMeiaNoite(int hora, int minuto, int duracao, string esperada) =>
        Assert.Equal(
            esperada,
            SituacaoJogada.Calcular(
                Jogada(CodigoCarta.DepoisDas18),
                [Atividade(dia: 24, hora: hora, minuto: minuto, duracao: duracao)],
                Em(25, 12)));

    [Fact]
    public void DepoisDas18_TardeEDepoisNoite_Concluida() =>
        Assert.Equal(
            SituacaoJogada.Concluida,
            SituacaoJogada.Calcular(
                Jogada(CodigoCarta.DepoisDas18),
                [Atividade(dia: 24, hora: 10, registro: 20), Atividade(dia: 24, hora: 19, registro: 28)],
                Em(24, 21)));

    [Fact]
    public void DepoisDas18_SoTreinosForaDaJanela_ExpiraNoPrazo() =>
        Assert.Equal(
            SituacaoJogada.Expirada,
            SituacaoJogada.Calcular(
                Jogada(CodigoCarta.DepoisDas18, prazo: Em(26, 0)),
                [Atividade(dia: 24, hora: 8, registro: 20), Atividade(dia: 25, hora: 12, registro: 44)],
                Em(26, 0).AddMinutes(1)));

    [Fact]
    public void Fusao_DepoisDas18EFimDeSemana_SoSabadoOuDomingoAPartirDas18()
    {
        var jogada = Jogada(CodigoCarta.FimDeSemana, fusao: CodigoCarta.DepoisDas18, prazo: FimDoDomingo);
        List<AtividadeJogada> fora =
        [
            Atividade(dia: 24, hora: 19, registro: 20), // quarta à noite: fora do fim de semana
            Atividade(dia: 28, hora: 10, registro: 120), // sábado de manhã: fora da DEPOIS DAS 18
        ];

        Assert.Equal(SituacaoJogada.Aceita, SituacaoJogada.Calcular(jogada, fora, Em(28, 12)));
        Assert.Equal(
            SituacaoJogada.Concluida,
            SituacaoJogada.Calcular(jogada, [.. fora, Atividade(dia: 29, hora: 19, registro: 150)], Em(29, 21)));
    }

    [Fact]
    public void FimDeSemana_TreinosNaSemana_NaoFalham_EOSabadoDecide()
    {
        var jogada = Jogada(CodigoCarta.FimDeSemana, prazo: FimDoDomingo);
        List<AtividadeJogada> semana = [Atividade(dia: 24, registro: 20), Atividade(dia: 26, registro: 68)];

        Assert.Equal(SituacaoJogada.Aceita, SituacaoJogada.Calcular(jogada, semana, Em(27, 12)));
        Assert.Equal(
            SituacaoJogada.Concluida,
            SituacaoJogada.Calcular(jogada, [.. semana, Atividade(dia: 28, registro: 116)], Em(28, 13)));
        Assert.Equal(SituacaoJogada.Expirada, SituacaoJogada.Calcular(jogada, semana, FimDoDomingo.AddMinutes(1)));
    }

    [Fact]
    public void Fusao_FimDeSemanaEAntesDas8_SoSabadoOuDomingoAntesDas8()
    {
        var jogada = Jogada(CodigoCarta.FimDeSemana, fusao: CodigoCarta.AntesDas8, prazo: FimDoDomingo);
        List<AtividadeJogada> fora =
        [
            Atividade(dia: 24, hora: 6, registro: 14), // terça cedo: fora da FIM DE SEMANA
            Atividade(dia: 28, hora: 10, registro: 120), // sábado às 10h: fora da ANTES DAS 8
        ];

        Assert.Equal(SituacaoJogada.Aceita, SituacaoJogada.Calcular(jogada, fora, Em(28, 12)));
        Assert.Equal(
            SituacaoJogada.Concluida,
            SituacaoJogada.Calcular(
                jogada, [.. fora, Atividade(dia: 29, hora: 6, minuto: 30, duracao: 1800, registro: 140)], Em(29, 9)));
    }

    [Fact]
    public void Fusao_Mais10MinEFimDeSemana_SabadoCurtoFalha()
    {
        var jogada = Jogada(CodigoCarta.Mais10Min, alvo: 4200, fusao: CodigoCarta.FimDeSemana, prazo: FimDoDomingo);

        Assert.Equal(
            SituacaoJogada.Falhou,
            SituacaoJogada.Calcular(
                jogada,
                [Atividade(dia: 24, duracao: 1800, registro: 20), Atividade(dia: 28, duracao: 1800, registro: 116)],
                Em(28, 13)));
    }

    [Fact]
    public void Variedade_ContinuaFalhandoEmQualquerHorario() =>
        Assert.Equal(
            SituacaoJogada.Falhou,
            SituacaoJogada.Calcular(Jogada(), [Atividade(tipo: "Corrida", dia: 23, hora: 19)], Em(23, 21)));

    [Fact]
    public void AntesDas8_JogadaAntiga_TreinoDaNoiteAindaNaoFalha_RegraAntiga()
    {
        // Na regra antiga não há próximo treino: nada faz falhar, só o prazo.
        var antiga = Jogada(CodigoCarta.AntesDas8, envio: Em(19, 15), prazo: Em(21, 8));

        Assert.Equal(
            SituacaoJogada.Aceita,
            SituacaoJogada.Calcular(antiga, [Atividade(dia: 19, hora: 19)], Em(19, 21)));
    }

    [Fact]
    public void ConcluiAgora_TreinoForaDaJanelaAntes_NaoAtrapalha()
    {
        var noite = Guid.NewGuid();
        var manha = Guid.NewGuid();
        List<(Guid, AtividadeJogada)> candidatas =
        [
            (noite, Atividade(dia: 23, hora: 19, registro: 4)),
            (manha, Atividade(dia: 24, hora: 6, registro: 16)),
        ];

        Assert.True(JogadasConcluidas.ConcluiAgora(Jogada(CodigoCarta.AntesDas8), manha, candidatas));
    }

    [Fact]
    public void JaCumpre_CartaSemResposta()
    {
        var semResposta = Jogada() with { Resposta = null, RespondidaEm = null };

        Assert.True(ObjetivoCarta.JaCumpre(semResposta, [Atividade(dia: 23, hora: 15, minuto: 30)]));
        Assert.False(ObjetivoCarta.JaCumpre(semResposta, [Atividade(tipo: "Corrida", dia: 23, hora: 15, minuto: 30)]));
        Assert.False(ObjetivoCarta.JaCumpre(semResposta, []));
    }
}
