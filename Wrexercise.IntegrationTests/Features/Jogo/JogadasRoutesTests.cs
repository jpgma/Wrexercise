using System.Net;
using System.Net.Http.Json;
using Wrexercise.Features.Atividades;
using Wrexercise.Features.Atividades.Contracts;
using Wrexercise.Features.Jogo;
using Wrexercise.Features.Reacoes;
using Wrexercise.Infrastructure.Json;

namespace Wrexercise.IntegrationTests.Features.Jogo;

public sealed class JogadasRoutesTests : IAsyncLifetime
{
    private ApiTestHost _host = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _host = await ApiTestHost.CreateAsync();

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task Jogadas_Retorna404ParaQuemNaoEMembro()
    {
        var (_, _, grupoId) = await CriarParAsync();
        var cara = await _host.CreateUsuarioAsync();

        await ApiTestHost.AssertProblemAsync(
            await cara.Client.GetAsync($"/api/grupos/{grupoId}/jogadas", Token),
            HttpStatusCode.NotFound,
            "GRUPO_NAO_ENCONTRADO");
    }

    [Fact]
    public async Task Cena_MostraQuemRecebeCartas()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        await _host.ExecuteAsync($"UPDATE usuarios SET modo_inicio = 'App' WHERE id = '{bia.Id}'");

        var cena = await ana.Client.GetFromJsonAsync($"/api/grupos/{grupoId}/cena", AppJsonContext.Default.CenaResponse, Token);

        Assert.True(cena!.Membros.Single(m => m.UsuarioId == ana.Id).RecebeCartas);
        Assert.False(cena.Membros.Single(m => m.UsuarioId == bia.Id).RecebeCartas);
    }

    [Fact]
    public async Task Jogar_ParaQuemEstaNoModoApp_Recusa()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        await _host.ExecuteAsync($"UPDATE usuarios SET modo_inicio = 'App' WHERE id = '{bia.Id}'");
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);

        await ApiTestHost.AssertProblemAsync(
            await PostJogadaAsync(ana, grupoId, carta.Id, bia.Id),
            HttpStatusCode.Conflict,
            "DESTINATARIO_FORA_DO_JOGO");
    }

    [Fact]
    public async Task Jogar_ParaQuemNaoEMembro_Recusa()
    {
        var (ana, _, grupoId) = await CriarParAsync();
        var cara = await _host.CreateUsuarioAsync();
        await JogoTestes.AtivarJogoAsync(_host, cara);
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);

        await ApiTestHost.AssertProblemAsync(
            await PostJogadaAsync(ana, grupoId, carta.Id, cara.Id),
            HttpStatusCode.BadRequest,
            "DESTINATARIO_INVALIDO");
    }

    [Fact]
    public async Task Jogar_CartaDeDuracaoSemDesafio_Recusa()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Mais10Min);

        await ApiTestHost.AssertProblemAsync(
            await PostJogadaAsync(ana, grupoId, carta.Id, bia.Id),
            HttpStatusCode.Conflict,
            "SEM_DESAFIO_ATIVO");
    }

    [Fact]
    public async Task Jogar_DuasVezesParaAMesmaPessoa_RespeitaOsLimites()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        var primeira = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var segunda = await JogoTestes.ComprarAsync(ana, CodigoCarta.FimDeSemana);
        await JogarAsync(ana, grupoId, primeira.Id, bia.Id);

        await ApiTestHost.AssertProblemAsync(
            await PostJogadaAsync(ana, grupoId, primeira.Id, bia.Id),
            HttpStatusCode.NotFound,
            "CARTA_NAO_ENCONTRADA");
        await ApiTestHost.AssertProblemAsync(
            await PostJogadaAsync(ana, grupoId, segunda.Id, bia.Id),
            HttpStatusCode.Conflict,
            LimitesJogada.ErroPar);
    }

    [Fact]
    public async Task Jogar_EmQuemJaJogouEmVoce_Revida()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        await JogoTestes.DarEnergiaAsync(_host, bia, grupoId, 12);
        var revide = await JogoTestes.ComprarAsync(bia, CodigoCarta.FimDeSemana);
        await JogarAsync(ana, grupoId, carta.Id, bia.Id);

        await JogarAsync(bia, grupoId, revide.Id, ana.Id);

        var jogadas = await GetJogadasAsync(bia, grupoId);
        Assert.Equal(2, jogadas.Count);
        Assert.Single(jogadas, j => j.Recebida);
        Assert.Single(jogadas, j => !j.Recebida);
    }

    [Fact]
    public async Task Jogar_UmaCartaEmCadaColega_SemTetoDeEnviadasNemDeRecebidas()
    {
        // Decisão 0100: num grupo de 4, cada pessoa tem até 3 enviadas e 3 recebidas em aberto.
        var (ana, bia, grupoId) = await CriarParAsync();
        var caio = await _host.AddMembroAsync(grupoId, nome: "Caio");
        var duda = await _host.AddMembroAsync(grupoId, nome: "Duda");
        TestUsuario[] colegas = [bia, caio, duda];
        await JogoTestes.AtivarJogoAsync(_host, caio);
        await JogoTestes.AtivarJogoAsync(_host, duda);

        foreach (var colega in colegas)
        {
            var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
            await JogarAsync(ana, grupoId, carta.Id, colega.Id);
        }

        foreach (var colega in colegas)
        {
            await JogoTestes.DarEnergiaAsync(_host, colega, grupoId, 12);
            var carta = await JogoTestes.ComprarAsync(colega, CodigoCarta.FimDeSemana);
            await JogarAsync(colega, grupoId, carta.Id, ana.Id);
        }

        var jogadas = await GetJogadasAsync(ana, grupoId);
        Assert.Equal(3, jogadas.Count(j => !j.Recebida));
        Assert.Equal(3, jogadas.Count(j => j.Recebida));

        // A vaga por sentido continua: a segunda carta para a mesma pessoa não passa.
        var outra = await JogoTestes.ComprarAsync(bia, CodigoCarta.Variedade);
        await ApiTestHost.AssertProblemAsync(
            await PostJogadaAsync(bia, grupoId, outra.Id, ana.Id),
            HttpStatusCode.Conflict,
            LimitesJogada.ErroPar);
    }

    [Fact]
    public async Task Recusar_NaoDevolveACartaEAvisaQuemEnviou()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var jogadaId = await JogarAsync(ana, grupoId, carta.Id, bia.Id);

        var recebida = Assert.Single(await GetJogadasAsync(bia, grupoId));
        Assert.True(recebida.Recebida);
        Assert.True(recebida.Nova);
        Assert.Equal(SituacaoJogada.Enviada, recebida.Situacao);
        // A carta sai da Mão no arremesso e não volta (decisão 0074).
        Assert.Empty((await JogoTestes.GetLojaAsync(ana)).Mao);
        Assert.Equal(1, await ContarNotificacoesAsync(bia, "CartaRecebida"));

        Assert.Equal(HttpStatusCode.NoContent, (await PutRespostaAsync(bia, jogadaId, "Recusada")).StatusCode);

        Assert.Empty((await JogoTestes.GetLojaAsync(ana)).Mao);
        Assert.Equal(1, await ContarNotificacoesAsync(ana, "CartaRecusada"));
        var vista = Assert.Single(await GetJogadasAsync(ana, grupoId));
        Assert.Equal(SituacaoJogada.Recusada, vista.Situacao);
        Assert.True(vista.Nova);
        await ApiTestHost.AssertProblemAsync(
            await PutRespostaAsync(bia, jogadaId, "Aceita"),
            HttpStatusCode.Conflict,
            "JOGADA_ENCERRADA");
        await ApiTestHost.AssertProblemAsync(
            await PostJogadaAsync(ana, grupoId, carta.Id, bia.Id),
            HttpStatusCode.NotFound,
            "CARTA_NAO_ENCONTRADA");
    }

    [Fact]
    public async Task Responder_SoODestinatario()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var jogadaId = await JogarAsync(ana, grupoId, carta.Id, bia.Id);

        await ApiTestHost.AssertProblemAsync(
            await PutRespostaAsync(ana, jogadaId, "Aceita"),
            HttpStatusCode.NotFound,
            "JOGADA_NAO_ENCONTRADA");
    }

    [Fact]
    public async Task MarcarVistas_TiraANovidade()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var jogadaId = await JogarAsync(ana, grupoId, carta.Id, bia.Id);

        var response = await bia.Client.PostAsJsonAsync(
            $"/api/grupos/{grupoId}/jogadas/vistas",
            new MarcarJogadasVistasRequest([jogadaId]),
            AppJsonContext.Default.MarcarJogadasVistasRequest,
            Token);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.False(Assert.Single(await GetJogadasAsync(bia, grupoId)).Nova);
    }

    [Fact]
    public async Task Aceitar_ECumprir_RecompensaOsDoisEGastaACarta()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var jogadaId = await JogarAsync(ana, grupoId, carta.Id, bia.Id);
        Assert.Equal(HttpStatusCode.NoContent, (await PutRespostaAsync(bia, jogadaId, "Aceita")).StatusCode);
        Assert.Equal(1, await ContarNotificacoesAsync(ana, "CartaAceita"));

        // Ana é a única revisora: a atividade da Bia aguarda verificação até a reação dela.
        var atividade = await PostAtividadeAsync(bia, grupoId);
        Assert.Equal(SituacaoJogada.AguardandoVerificacao, Assert.Single(await GetJogadasAsync(bia, grupoId)).Situacao);

        var reacao = await ana.Client.PutAsJsonAsync(
            $"/api/atividades/{atividade.Id}/reacao",
            new ReacaoRequest(TipoReacao.Kudos),
            AppJsonContext.Default.ReacaoRequest,
            Token);
        reacao.EnsureSuccessStatusCode();

        Assert.Equal(SituacaoJogada.Concluida, Assert.Single(await GetJogadasAsync(bia, grupoId)).Situacao);
        Assert.Equal(35, (await GetEnergiaAsync(bia)).Detalhamento.Jogadas);
        Assert.Equal(35, (await GetEnergiaAsync(ana)).Detalhamento.Jogadas);
        // Cumprir não dá FADIGA a ninguém.
        Assert.Equal(0, (await GetEnergiaAsync(bia)).FadigaRestante);
        Assert.Equal(0, (await GetEnergiaAsync(ana)).FadigaRestante);
        Assert.Empty((await JogoTestes.GetLojaAsync(ana)).Mao);
        Assert.Equal(1, await ContarNotificacoesAsync(ana, "JogadaConcluida"));
        Assert.Equal(0, await ContarNotificacoesAsync(bia, "JogadaConcluida"));
    }

    [Fact]
    public async Task ProximoTreinoQueNaoCumpre_FalhaNaHora_ComFadigaEMesmoComOutroTreinoDepois()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        // O último treino da Bia é corrida: a VARIEDADE pede outro tipo.
        await InserirTreinoAsync(bia, grupoId, TipoAtividade.Corrida, "Verificada", 5);
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var jogadaId = await JogarAsync(ana, grupoId, carta.Id, bia.Id);
        Assert.Equal(HttpStatusCode.NoContent, (await PutRespostaAsync(bia, jogadaId, "Aceita")).StatusCode);

        // Decisão 0075: só o próximo treino vale. Corrida de novo falha, mesmo antes da verificação.
        await PostAtividadeAsync(bia, grupoId, TipoAtividade.Corrida);
        Assert.Equal(SituacaoJogada.Falhou, Assert.Single(await GetJogadasAsync(bia, grupoId)).Situacao);

        var outro = await PostAtividadeAsync(bia, grupoId, TipoAtividade.Musculacao);
        (await ana.Client.PutAsJsonAsync(
            $"/api/atividades/{outro.Id}/reacao",
            new ReacaoRequest(TipoReacao.Kudos),
            AppJsonContext.Default.ReacaoRequest,
            Token)).EnsureSuccessStatusCode();

        Assert.Equal(SituacaoJogada.Falhou, Assert.Single(await GetJogadasAsync(ana, grupoId)).Situacao);
        Assert.Equal(0, (await GetEnergiaAsync(bia)).Detalhamento.Jogadas);
        Assert.True((await GetEnergiaAsync(bia)).FadigaRestante > 0);
        Assert.Equal(0, await ContarNotificacoesAsync(ana, "JogadaConcluida"));
        Assert.Empty((await JogoTestes.GetLojaAsync(ana)).Mao);
    }

    [Fact]
    public async Task Recusada_DevolveOPrecoInteiroAQuemEnviou_EAvisaQuanto()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var jogadaId = await JogarAsync(ana, grupoId, carta.Id, bia.Id);

        Assert.Equal(HttpStatusCode.NoContent, (await PutRespostaAsync(bia, jogadaId, "Recusada")).StatusCode);

        // Decisão 0089: a recusa devolve os 35 inteiros a quem enviou; quem recusou não recebe nada.
        Assert.Equal(35, (await GetEnergiaAsync(ana)).Detalhamento.Devolucoes);
        Assert.Equal(0, (await GetEnergiaAsync(bia)).Detalhamento.Devolucoes);
        Assert.Equal(35, Assert.Single(await GetJogadasAsync(ana, grupoId)).Devolucao);
        Assert.Equal(0, Assert.Single(await GetJogadasAsync(bia, grupoId)).Devolucao);
        Assert.Equal(1L, await _host.CountAsync(
            $"SELECT count(*) FROM notificacoes WHERE jogada_id = '{jogadaId}' AND tipo = 'CartaRecusada' AND energia = 35"));
    }

    [Fact]
    public async Task NaoCumprida_DevolveMetade_EOServicoAvisaUmaVez()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        await InserirTreinoAsync(bia, grupoId, TipoAtividade.Corrida, "Verificada", 5);
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var jogadaId = await JogarAsync(ana, grupoId, carta.Id, bia.Id);
        Assert.Equal(HttpStatusCode.NoContent, (await PutRespostaAsync(bia, jogadaId, "Aceita")).StatusCode);
        await PostAtividadeAsync(bia, grupoId, TipoAtividade.Corrida);
        // O envio e o aceite usam o relógio do banco, e o treino, o do teste: recuá-los deixa a ordem certa.
        await _host.ExecuteAsync($"""
            UPDATE jogadas SET enviada_em = enviada_em - interval '1 hour', respondida_em = respondida_em - interval '1 hour'
            WHERE id = '{jogadaId}'
            """);

        Assert.Equal(SituacaoJogada.Falhou, Assert.Single(await GetJogadasAsync(ana, grupoId)).Situacao);
        Assert.Equal(17, (await GetEnergiaAsync(ana)).Detalhamento.Devolucoes);

        Assert.Equal(1, await CartasNaoCumpridas.ProcessarAsync(_host.DataSource, Token));
        Assert.Equal(0, await CartasNaoCumpridas.ProcessarAsync(_host.DataSource, Token));
        Assert.Equal(1L, await _host.CountAsync(
            $"SELECT count(*) FROM notificacoes WHERE jogada_id = '{jogadaId}' AND tipo = 'CartaNaoCumprida' AND situacao = 'Falhou' AND energia = 17 AND usuario_id = '{ana.Id}'"));
    }

    [Fact]
    public async Task Expirada_OServicoAvisaQuemEnviou_SoDepoisDoInicio()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        var vencida = await JogarAsync(ana, grupoId, (await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade)).Id, bia.Id);
        await _host.ExecuteAsync(
            $"UPDATE jogadas SET enviada_em = now() - interval '50 hours', expira_em = now() - interval '2 hours' WHERE id = '{vencida}'");

        Assert.Equal(1, await CartasNaoCumpridas.ProcessarAsync(_host.DataSource, Token));
        Assert.Equal(1L, await _host.CountAsync(
            $"SELECT count(*) FROM notificacoes WHERE jogada_id = '{vencida}' AND tipo = 'CartaNaoCumprida' AND situacao = 'Expirada'"));

        // Uma carta que venceu antes do início dos avisos não vira aviso, mas a Energia volta do mesmo jeito.
        await _host.ExecuteAsync($"DELETE FROM notificacoes WHERE jogada_id = '{vencida}'");
        await _host.ExecuteAsync(
            $"UPDATE jogadas SET enviada_em = '2026-11-19T12:00:00-03', expira_em = '2026-11-21T12:00:00-03' WHERE id = '{vencida}'");
        Assert.Equal(0, await CartasNaoCumpridas.ProcessarAsync(_host.DataSource, Token));
        Assert.Equal(17, (await GetEnergiaAsync(ana)).Detalhamento.Devolucoes);
    }

    [Fact]
    public async Task AntesDas8_TreinoDaNoite_ForaDaJanela_NaoFalha()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.AntesDas8);
        var jogadaId = await JogarAsync(ana, grupoId, carta.Id, bia.Id);
        Assert.Equal(HttpStatusCode.NoContent, (await PutRespostaAsync(bia, jogadaId, "Aceita")).StatusCode);
        var atividade = await PostAtividadeAsync(bia, grupoId);

        // O prazo é 08:00 de dois dias depois: enviada e aceita às 17:00 do dia do envio, treino às 19:00.
        await _host.ExecuteAsync(
            $"UPDATE jogadas SET enviada_em = expira_em - interval '39 hours', respondida_em = expira_em - interval '38 hours 50 minutes' WHERE id = '{jogadaId}'");
        await _host.ExecuteAsync(
            $"UPDATE atividades SET started_at = (SELECT expira_em - interval '37 hours' FROM jogadas WHERE id = '{jogadaId}') WHERE id = '{atividade.Id}'");

        // Decisão 0086: o treino da noite está fora da janela da ANTES DAS 8. Não conta nem faz falhar.
        Assert.Equal(SituacaoJogada.Aceita, Assert.Single(await GetJogadasAsync(bia, grupoId)).Situacao);
        Assert.Equal(0, (await GetEnergiaAsync(bia)).FadigaRestante);
    }

    [Fact]
    public async Task DepoisDas18_TreinoDaTarde_ForaDaJanela_NaoFalha()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.DepoisDas18);
        var jogadaId = await JogarAsync(ana, grupoId, carta.Id, bia.Id);
        Assert.Equal(HttpStatusCode.NoContent, (await PutRespostaAsync(bia, jogadaId, "Aceita")).StatusCode);
        var atividade = await PostAtividadeAsync(bia, grupoId);

        // O prazo é 24:00 do segundo dia depois do envio: enviada e aceita às 10:00 do dia do envio, treino às 15:00.
        await _host.ExecuteAsync(
            $"UPDATE jogadas SET enviada_em = expira_em - interval '62 hours', respondida_em = expira_em - interval '61 hours 50 minutes' WHERE id = '{jogadaId}'");
        await _host.ExecuteAsync(
            $"UPDATE atividades SET started_at = (SELECT expira_em - interval '57 hours' FROM jogadas WHERE id = '{jogadaId}') WHERE id = '{atividade.Id}'");

        // Decisão 0102: o treino da tarde está fora da janela da DEPOIS DAS 18. Não conta nem faz falhar.
        Assert.Equal(SituacaoJogada.Aceita, Assert.Single(await GetJogadasAsync(bia, grupoId)).Situacao);
        Assert.Equal(0, (await GetEnergiaAsync(bia)).FadigaRestante);
    }

    [Fact]
    public async Task DepoisDas18_NaoSeFundeComAntesDas8()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        var noite = await JogoTestes.ComprarAsync(ana, CodigoCarta.DepoisDas18);
        var manha = await JogoTestes.ComprarAsync(ana, CodigoCarta.AntesDas8);

        await ApiTestHost.AssertProblemAsync(
            await PostJogadaAsync(ana, grupoId, noite.Id, bia.Id, manha.Id),
            HttpStatusCode.BadRequest,
            "FUSAO_INVALIDA");
    }

    [Fact]
    public async Task CartaSemResposta_BloqueiaTreinoNovoEmQualquerGrupo()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        var outroGrupoId = await _host.CreateGrupoAsync(bia, "Outro");
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var jogadaId = await JogarAsync(ana, grupoId, carta.Id, bia.Id);

        foreach (var grupo in new[] { grupoId, outroGrupoId })
        {
            await ApiTestHost.AssertProblemAsync(
                await PostAtividadeResponseAsync(bia, grupo),
                HttpStatusCode.Conflict,
                "CARTA_SEM_RESPOSTA");
        }

        // Quem enviou não fica bloqueado.
        await PostAtividadeAsync(ana, grupoId);

        Assert.Equal(HttpStatusCode.NoContent, (await PutRespostaAsync(bia, jogadaId, "Recusada")).StatusCode);
        await PostAtividadeAsync(bia, outroGrupoId);
    }

    [Fact]
    public async Task CartaSemResposta_PermiteTreinoAoVivo_QueNuncaFazFalhar()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        // O último treino da Bia é corrida: a VARIEDADE pede outro tipo.
        await InserirTreinoAsync(bia, grupoId, TipoAtividade.Corrida, "Verificada", 5);
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var jogadaId = await JogarAsync(ana, grupoId, carta.Id, bia.Id);

        // Decisão 0086: "Responder depois do treino". O treino ao vivo começa com a carta sem resposta.
        var comecado = await bia.Client.PostAsJsonAsync(
            $"/api/grupos/{grupoId}/atividades/em-andamento",
            new ComecarTreinoRequest(TipoAtividade.Corrida),
            AppJsonContext.Default.ComecarTreinoRequest,
            Token);
        Assert.True(comecado.IsSuccessStatusCode);
        var treino = await comecado.Content.ReadFromJsonAsync(AppJsonContext.Default.AtividadeResponse, Token);
        await _host.ExecuteAsync(
            $"UPDATE atividades SET started_at = now() - interval '40 minutes' WHERE id = '{treino!.Id}'");
        var terminado = await bia.Client.PostAsJsonAsync(
            $"/api/atividades/{treino.Id}/terminar",
            new TerminarTreinoRequest(1800, null, TipoComprovacao.RegistroManual),
            AppJsonContext.Default.TerminarTreinoRequest,
            Token);
        Assert.Equal(HttpStatusCode.OK, terminado.StatusCode);
        // A carta chegou antes do treino: ele fica entre o envio e o aceite.
        await _host.ExecuteAsync($"UPDATE jogadas SET enviada_em = now() - interval '2 hours' WHERE id = '{jogadaId}'");

        // O treino começou antes do aceite: não cumpre (é corrida), mas também não faz falhar.
        Assert.Equal(HttpStatusCode.NoContent, (await PutRespostaAsync(bia, jogadaId, "Aceita")).StatusCode);
        Assert.Equal(SituacaoJogada.Aceita, Assert.Single(await GetJogadasAsync(bia, grupoId)).Situacao);
        Assert.Equal(0, (await GetEnergiaAsync(bia)).FadigaRestante);
    }

    [Fact]
    public async Task TreinoAoVivoEmAndamentoQuandoACartaChega_Cumpre_EOProximoTreinoNaoFazFalhar()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        // O último treino da Bia é corrida: a VARIEDADE pede outro tipo.
        await InserirTreinoAsync(bia, grupoId, TipoAtividade.Corrida, "Verificada", 5);

        // A Bia já treina ao vivo quando a carta chega (decisão 0096).
        var comecado = await bia.Client.PostAsJsonAsync(
            $"/api/grupos/{grupoId}/atividades/em-andamento",
            new ComecarTreinoRequest(TipoAtividade.Musculacao),
            AppJsonContext.Default.ComecarTreinoRequest,
            Token);
        Assert.True(comecado.IsSuccessStatusCode);
        var treino = await comecado.Content.ReadFromJsonAsync(AppJsonContext.Default.AtividadeResponse, Token);
        await _host.ExecuteAsync(
            $"UPDATE atividades SET started_at = now() - interval '40 minutes' WHERE id = '{treino!.Id}'");

        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var jogadaId = await JogarAsync(ana, grupoId, carta.Id, bia.Id);
        Assert.Equal(HttpStatusCode.NoContent, (await PutRespostaAsync(bia, jogadaId, "Aceita")).StatusCode);
        var terminado = await bia.Client.PostAsJsonAsync(
            $"/api/atividades/{treino.Id}/terminar",
            new TerminarTreinoRequest(1800, null, TipoComprovacao.RegistroManual),
            AppJsonContext.Default.TerminarTreinoRequest,
            Token);
        Assert.Equal(HttpStatusCode.OK, terminado.StatusCode);

        // O treino seguinte é corrida de novo: sozinho, faria a carta falhar.
        await PostAtividadeAsync(bia, grupoId, TipoAtividade.Corrida);
        Assert.Equal(
            SituacaoJogada.AguardandoVerificacao,
            Assert.Single(await GetJogadasAsync(bia, grupoId)).Situacao);
        Assert.Equal(0, (await GetEnergiaAsync(bia)).FadigaRestante);

        (await ana.Client.PutAsJsonAsync(
            $"/api/atividades/{treino.Id}/reacao",
            new ReacaoRequest(TipoReacao.Kudos),
            AppJsonContext.Default.ReacaoRequest,
            Token)).EnsureSuccessStatusCode();

        Assert.Equal(SituacaoJogada.Concluida, Assert.Single(await GetJogadasAsync(ana, grupoId)).Situacao);
        Assert.Equal(35, (await GetEnergiaAsync(bia)).Detalhamento.Jogadas);
        Assert.Equal(0, (await GetEnergiaAsync(ana)).Detalhamento.Devolucoes);
        Assert.Equal(1, await ContarNotificacoesAsync(ana, "JogadaConcluida"));
    }

    [Fact]
    public async Task TreinoAoVivoTerminadoAntesDaCarta_NaoConta()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        var comecado = await bia.Client.PostAsJsonAsync(
            $"/api/grupos/{grupoId}/atividades/em-andamento",
            new ComecarTreinoRequest(TipoAtividade.Musculacao),
            AppJsonContext.Default.ComecarTreinoRequest,
            Token);
        Assert.True(comecado.IsSuccessStatusCode);
        var treino = await comecado.Content.ReadFromJsonAsync(AppJsonContext.Default.AtividadeResponse, Token);
        await _host.ExecuteAsync(
            $"UPDATE atividades SET started_at = now() - interval '40 minutes' WHERE id = '{treino!.Id}'");
        (await bia.Client.PostAsJsonAsync(
            $"/api/atividades/{treino.Id}/terminar",
            new TerminarTreinoRequest(1800, null, TipoComprovacao.RegistroManual),
            AppJsonContext.Default.TerminarTreinoRequest,
            Token)).EnsureSuccessStatusCode();

        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var jogadaId = await JogarAsync(ana, grupoId, carta.Id, bia.Id);
        Assert.Equal(HttpStatusCode.NoContent, (await PutRespostaAsync(bia, jogadaId, "Aceita")).StatusCode);

        // O treino já tinha acabado quando a carta chegou: ela continua esperando o próximo treino.
        Assert.Equal(SituacaoJogada.Aceita, Assert.Single(await GetJogadasAsync(bia, grupoId)).Situacao);
    }

    [Fact]
    public async Task CartaExpirada_NaoBloqueia()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var jogadaId = await JogarAsync(ana, grupoId, carta.Id, bia.Id);
        await ExpirarAsync(jogadaId);

        await PostAtividadeAsync(bia, grupoId);
    }

    [Fact]
    public async Task Pendentes_ListaSoAsRecebidasSemResposta_DaMaisAntiga()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        var cara = await _host.AddMembroAsync(grupoId, nome: "Cara");
        await JogoTestes.AtivarJogoAsync(_host, cara);
        await JogoTestes.DarEnergiaAsync(_host, cara, grupoId, 12);
        var daAna = await JogarAsync(ana, grupoId, (await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade)).Id, bia.Id);
        var doCara = await JogarAsync(cara, grupoId, (await JogoTestes.ComprarAsync(cara, CodigoCarta.FimDeSemana)).Id, bia.Id);
        var paraAna = await JogarAsync(cara, grupoId, (await JogoTestes.ComprarAsync(cara, CodigoCarta.Variedade)).Id, ana.Id);
        await _host.ExecuteAsync($"UPDATE jogadas SET enviada_em = enviada_em - interval '1 hour' WHERE id = '{daAna}'");

        var pendentes = await GetPendentesAsync(bia);
        Assert.Equal([daAna, doCara], pendentes.Select(p => p.Id));
        Assert.All(pendentes, p => Assert.Equal(grupoId, p.GrupoId));
        Assert.Equal([paraAna], (await GetPendentesAsync(ana)).Select(p => p.Id));

        Assert.Equal(HttpStatusCode.NoContent, (await PutRespostaAsync(bia, daAna, "Aceita")).StatusCode);
        await ExpirarAsync(doCara);
        Assert.Empty(await GetPendentesAsync(bia));
        Assert.Empty(await GetPendentesAsync(cara));
    }

    [Fact]
    public async Task Pendentes_IgnoraGrupoQueAPessoaDeixou()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        await JogarAsync(ana, grupoId, (await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade)).Id, bia.Id);
        await _host.ExecuteAsync(
            $"UPDATE membros_grupo SET removed_at = now() WHERE grupo_id = '{grupoId}' AND usuario_id = '{bia.Id}'");

        Assert.Empty(await GetPendentesAsync(bia));
    }

    [Fact]
    public async Task Pendentes_SemSessao_Recusa()
    {
        using var client = _host.CreateAnonimo();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/jogadas/pendentes", Token)).StatusCode);
    }

    [Fact]
    public async Task Responder_MarcaComoVistaELeOAvisoDaCarta()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var jogadaId = await JogarAsync(ana, grupoId, carta.Id, bia.Id);

        Assert.Equal(HttpStatusCode.NoContent, (await PutRespostaAsync(bia, jogadaId, "Aceita")).StatusCode);

        Assert.False(Assert.Single(await GetJogadasAsync(bia, grupoId)).Nova);
        Assert.Equal(0, await _host.CountAsync($"""
            SELECT count(*) FROM notificacoes
            WHERE usuario_id = '{bia.Id}' AND tipo = 'CartaRecebida' AND read_at IS NULL
            """));
    }

    [Fact]
    public async Task TreinoAntesDoAceiteQueCumpre_Conta()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var jogadaId = await JogarAsync(ana, grupoId, carta.Id, bia.Id);

        // Decisão 0076: o treino que começou entre a chegada da carta e o aceite, registrado depois do aceite.
        Assert.Equal(HttpStatusCode.NoContent, (await PutRespostaAsync(bia, jogadaId, "Aceita")).StatusCode);
        var atividade = await PostAtividadeAsync(bia, grupoId);
        await MoverParaAntesDoAceiteAsync(atividade.Id, jogadaId);
        Assert.Equal(SituacaoJogada.AguardandoVerificacao, Assert.Single(await GetJogadasAsync(bia, grupoId)).Situacao);

        (await ana.Client.PutAsJsonAsync(
            $"/api/atividades/{atividade.Id}/reacao",
            new ReacaoRequest(TipoReacao.Kudos),
            AppJsonContext.Default.ReacaoRequest,
            Token)).EnsureSuccessStatusCode();

        Assert.Equal(SituacaoJogada.Concluida, Assert.Single(await GetJogadasAsync(bia, grupoId)).Situacao);
        Assert.Equal(1, await ContarNotificacoesAsync(ana, "JogadaConcluida"));
    }

    [Fact]
    public async Task TreinoAntesDoAceiteQueNaoCumpre_NaoFalhaNemDaFadiga()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        // O último treino da Bia é corrida: a VARIEDADE pede outro tipo.
        await InserirTreinoAsync(bia, grupoId, TipoAtividade.Corrida, "Verificada", 5);
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var jogadaId = await JogarAsync(ana, grupoId, carta.Id, bia.Id);
        Assert.Equal(HttpStatusCode.NoContent, (await PutRespostaAsync(bia, jogadaId, "Aceita")).StatusCode);

        var atividade = await PostAtividadeAsync(bia, grupoId, TipoAtividade.Corrida);
        await MoverParaAntesDoAceiteAsync(atividade.Id, jogadaId);

        Assert.Equal(SituacaoJogada.Aceita, Assert.Single(await GetJogadasAsync(bia, grupoId)).Situacao);
        Assert.Equal(0, (await GetEnergiaAsync(bia)).FadigaRestante);
    }

    [Fact]
    public async Task AceitarComTreinoJaVerificado_ConcluiNaHoraEAvisa()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var jogadaId = await JogarAsync(ana, grupoId, carta.Id, bia.Id);
        // Um treino já verificado que começou depois que a carta chegou.
        await InserirTreinoAsync(bia, grupoId, TipoAtividade.Musculacao, "Verificada", 0);

        Assert.True(Assert.Single(await GetJogadasAsync(bia, grupoId)).JaCumpre);
        Assert.False(Assert.Single(await GetJogadasAsync(ana, grupoId)).JaCumpre);

        Assert.Equal(HttpStatusCode.NoContent, (await PutRespostaAsync(bia, jogadaId, "Aceita")).StatusCode);

        var jogada = Assert.Single(await GetJogadasAsync(bia, grupoId));
        Assert.Equal(SituacaoJogada.Concluida, jogada.Situacao);
        Assert.False(jogada.JaCumpre);
        Assert.Equal(1, await ContarNotificacoesAsync(ana, "JogadaConcluida"));
    }

    [Fact]
    public async Task JaCumpre_FalsoQuandoOTreinoNaoCumpre()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        await InserirTreinoAsync(bia, grupoId, TipoAtividade.Corrida, "Verificada", 5);
        await JogarVariedadeAsync(ana, bia, grupoId);
        await InserirTreinoAsync(bia, grupoId, TipoAtividade.Corrida, "Verificada", 0);

        Assert.False(Assert.Single(await GetJogadasAsync(bia, grupoId)).JaCumpre);
    }

    [Fact]
    public async Task Aposta_ConcluidaPagaODobroEGastaAResposta()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        await JogoTestes.DarEnergiaAsync(_host, bia, grupoId, 3);
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var aposta = await JogoTestes.ComprarAsync(bia, CodigoCarta.Aposta);
        var jogadaId = await JogarAsync(ana, grupoId, carta.Id, bia.Id);

        Assert.Equal(HttpStatusCode.NoContent, (await PutRespostaAsync(bia, jogadaId, "Aceita", aposta.Id)).StatusCode);
        Assert.Empty((await JogoTestes.GetLojaAsync(bia)).Mao);
        Assert.Equal(CodigoCarta.Aposta, Assert.Single(await GetJogadasAsync(bia, grupoId)).CartaResposta?.Codigo);

        var atividade = await PostAtividadeAsync(bia, grupoId);
        (await ana.Client.PutAsJsonAsync(
            $"/api/atividades/{atividade.Id}/reacao",
            new ReacaoRequest(TipoReacao.Kudos),
            AppJsonContext.Default.ReacaoRequest,
            Token)).EnsureSuccessStatusCode();

        Assert.Equal(70, (await GetEnergiaAsync(bia)).Detalhamento.Jogadas);
        Assert.Equal(35, (await GetEnergiaAsync(ana)).Detalhamento.Jogadas);
    }

    [Fact]
    public async Task PrazoExtra_SomaVinteEQuatroHoras()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        await JogoTestes.DarEnergiaAsync(_host, bia, grupoId, 2);
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var prazoExtra = await JogoTestes.ComprarAsync(bia, CodigoCarta.PrazoExtra);
        var jogadaId = await JogarAsync(ana, grupoId, carta.Id, bia.Id);
        var antes = Assert.Single(await GetJogadasAsync(bia, grupoId)).ExpiraEm;

        Assert.Equal(HttpStatusCode.NoContent, (await PutRespostaAsync(bia, jogadaId, "Aceita", prazoExtra.Id)).StatusCode);

        var depois = Assert.Single(await GetJogadasAsync(bia, grupoId));
        Assert.Equal(antes.AddHours(24), depois.ExpiraEm);
        Assert.Equal(SituacaoJogada.Aceita, depois.Situacao);
    }

    [Fact]
    public async Task MudancaDePlanos_TrocaPorUmEquivalente()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        await JogoTestes.DarEnergiaAsync(_host, bia, grupoId, 3);
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var mudanca = await JogoTestes.ComprarAsync(bia, CodigoCarta.MudancaDePlanos);
        var jogadaId = await JogarAsync(ana, grupoId, carta.Id, bia.Id);
        var recebida = Assert.Single(await GetJogadasAsync(bia, grupoId));

        // Sem desafio ativo, a troca para +10 MIN não aparece e é recusada.
        Assert.Equal([CodigoCarta.FimDeSemana], recebida.ObjetivosEquivalentes);
        Assert.Empty(Assert.Single(await GetJogadasAsync(ana, grupoId)).ObjetivosEquivalentes);
        await ApiTestHost.AssertProblemAsync(
            await PutRespostaAsync(bia, jogadaId, "Aceita", mudanca.Id, CodigoCarta.Mais10Min),
            HttpStatusCode.Conflict,
            "SEM_DESAFIO_ATIVO");
        await ApiTestHost.AssertProblemAsync(
            await PutRespostaAsync(bia, jogadaId, "Aceita", mudanca.Id, CodigoCarta.AntesDas8),
            HttpStatusCode.BadRequest,
            "OBJETIVO_INVALIDO");

        Assert.Equal(
            HttpStatusCode.NoContent,
            (await PutRespostaAsync(bia, jogadaId, "Aceita", mudanca.Id, CodigoCarta.FimDeSemana)).StatusCode);

        var trocada = Assert.Single(await GetJogadasAsync(bia, grupoId));
        Assert.Equal(CodigoCarta.FimDeSemana, trocada.Objetivo);
        Assert.Equal(CodigoCarta.Variedade, trocada.Carta.Codigo);
        Assert.Null(trocada.TipoEvitar);
        Assert.True(trocada.ExpiraEm >= recebida.ExpiraEm);
        Assert.Empty((await JogoTestes.GetLojaAsync(bia)).Mao);
    }

    [Fact]
    public async Task DesafioDuplo_DevolveOObjetivoSemConferirOsLimites()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        await JogoTestes.DarEnergiaAsync(_host, bia, grupoId, 4);
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var duploDaAna = await JogoTestes.ComprarAsync(ana, CodigoCarta.DesafioDuplo);
        var duplo = await JogoTestes.ComprarAsync(bia, CodigoCarta.DesafioDuplo);
        var jogadaId = await JogarAsync(ana, grupoId, carta.Id, bia.Id);

        Assert.Equal(HttpStatusCode.NoContent, (await PutRespostaAsync(bia, jogadaId, "Aceita", duplo.Id)).StatusCode);

        var devolvida = Assert.Single(await GetJogadasAsync(ana, grupoId), j => j.Recebida);
        Assert.True(devolvida.DesafioDuplo);
        Assert.Equal(bia.Id, devolvida.RemetenteId);
        Assert.Equal(CodigoCarta.Variedade, devolvida.Carta.Codigo);
        Assert.Equal(SituacaoJogada.Enviada, devolvida.Situacao);
        Assert.Equal(1, await ContarNotificacoesAsync(ana, "CartaRecebida"));
        Assert.Equal(1, await ContarNotificacoesAsync(ana, "CartaAceita"));
        Assert.Empty((await JogoTestes.GetLojaAsync(bia)).Mao);
        // A Provocação saiu da Mão da Ana no arremesso: a Jogada devolvida não a traz de volta.
        Assert.DoesNotContain((await JogoTestes.GetLojaAsync(ana)).Mao, c => c.Id == carta.Id);

        await ApiTestHost.AssertProblemAsync(
            await PutRespostaAsync(ana, devolvida.Id, "Aceita", duploDaAna.Id),
            HttpStatusCode.Conflict,
            "DESAFIO_DUPLO_INVALIDO");
    }

    [Fact]
    public async Task DesafioDuplo_ParaQuemEstaNoModoApp_RecusaSemGastarACarta()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        await JogoTestes.DarEnergiaAsync(_host, bia, grupoId, 4);
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var duplo = await JogoTestes.ComprarAsync(bia, CodigoCarta.DesafioDuplo);
        var jogadaId = await JogarAsync(ana, grupoId, carta.Id, bia.Id);
        await _host.ExecuteAsync($"UPDATE usuarios SET modo_inicio = 'App' WHERE id = '{ana.Id}'");

        await ApiTestHost.AssertProblemAsync(
            await PutRespostaAsync(bia, jogadaId, "Aceita", duplo.Id),
            HttpStatusCode.Conflict,
            "DESTINATARIO_FORA_DO_JOGO");
        Assert.Single((await JogoTestes.GetLojaAsync(bia)).Mao);
        Assert.Equal(SituacaoJogada.Enviada, Assert.Single(await GetJogadasAsync(bia, grupoId)).Situacao);
    }

    [Fact]
    public async Task Responder_ComCartaInvalida_Recusa()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        await JogoTestes.DarEnergiaAsync(_host, bia, grupoId, 6);
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var outraDaAna = await JogoTestes.ComprarAsync(ana, CodigoCarta.Aposta);
        var provocacaoDaBia = await JogoTestes.ComprarAsync(bia, CodigoCarta.FimDeSemana);
        var aposta = await JogoTestes.ComprarAsync(bia, CodigoCarta.Aposta);
        var jogadaId = await JogarAsync(ana, grupoId, carta.Id, bia.Id);

        await ApiTestHost.AssertProblemAsync(
            await PutRespostaAsync(bia, jogadaId, "Recusada", aposta.Id),
            HttpStatusCode.BadRequest,
            "DADOS_INVALIDOS");
        await ApiTestHost.AssertProblemAsync(
            await PutRespostaAsync(bia, jogadaId, "Aceita", outraDaAna.Id),
            HttpStatusCode.NotFound,
            "CARTA_NAO_ENCONTRADA");
        await ApiTestHost.AssertProblemAsync(
            await PutRespostaAsync(bia, jogadaId, "Aceita", provocacaoDaBia.Id),
            HttpStatusCode.BadRequest,
            "CARTA_INVALIDA");
        await ApiTestHost.AssertProblemAsync(
            await PutRespostaAsync(bia, jogadaId, "Aceita", aposta.Id, CodigoCarta.FimDeSemana),
            HttpStatusCode.BadRequest,
            "CARTA_INVALIDA");
    }

    [Fact]
    public async Task Fusao_CumpridaNoMesmoTreino_PagaASomaComBonusEGastaAsDuasCartas()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        var variedade = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var fimDeSemana = await JogoTestes.ComprarAsync(ana, CodigoCarta.FimDeSemana);

        var jogadaId = await JogarAsync(ana, grupoId, variedade.Id, bia.Id, fimDeSemana.Id);

        Assert.Empty((await JogoTestes.GetLojaAsync(ana)).Mao);
        var recebida = Assert.Single(await GetJogadasAsync(bia, grupoId));
        Assert.Equal(CodigoCarta.Variedade, recebida.Carta.Codigo);
        Assert.Equal(CodigoCarta.FimDeSemana, recebida.CartaFusao?.Codigo);
        // 35 + 35 = 70, mais 20%.
        Assert.Equal(84, recebida.Recompensa);
        Assert.Empty(recebida.ObjetivosEquivalentes);
        Assert.Equal(1, await ContarNotificacoesAsync(bia, "CartaRecebida"));

        Assert.Equal(HttpStatusCode.NoContent, (await PutRespostaAsync(bia, jogadaId, "Aceita")).StatusCode);

        // O treino vai para o meio do domingo em que a Jogada acaba: dentro do prazo e no fim de semana.
        var atividade = await PostAtividadeAsync(bia, grupoId);
        await _host.ExecuteAsync(
            $"UPDATE atividades SET started_at = (SELECT expira_em - interval '12 hours' FROM jogadas WHERE id = '{jogadaId}') WHERE id = '{atividade.Id}'");
        (await ana.Client.PutAsJsonAsync(
            $"/api/atividades/{atividade.Id}/reacao",
            new ReacaoRequest(TipoReacao.Kudos),
            AppJsonContext.Default.ReacaoRequest,
            Token)).EnsureSuccessStatusCode();

        Assert.Equal(SituacaoJogada.Concluida, Assert.Single(await GetJogadasAsync(bia, grupoId)).Situacao);
        Assert.Equal(84, (await GetEnergiaAsync(bia)).Detalhamento.Jogadas);
        // Quem enviou recebe a soma de volta, sem o bônus.
        Assert.Equal(70, (await GetEnergiaAsync(ana)).Detalhamento.Jogadas);
        Assert.Empty((await JogoTestes.GetLojaAsync(ana)).Mao);
        Assert.Equal(1, await ContarNotificacoesAsync(ana, "JogadaConcluida"));
    }

    [Fact]
    public async Task Fusao_SoUmObjetivoCumprido_NaoConclui()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        var variedade = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var fimDeSemana = await JogoTestes.ComprarAsync(ana, CodigoCarta.FimDeSemana);
        var jogadaId = await JogarAsync(ana, grupoId, variedade.Id, bia.Id, fimDeSemana.Id);
        Assert.Equal(HttpStatusCode.NoContent, (await PutRespostaAsync(bia, jogadaId, "Aceita")).StatusCode);

        // Um treino na segunda-feira antes do domingo do prazo: cumpre a VARIEDADE, mas não o FIM DE SEMANA.
        var atividade = await PostAtividadeAsync(bia, grupoId);
        await _host.ExecuteAsync(
            $"UPDATE jogadas SET enviada_em = expira_em - interval '8 days', respondida_em = expira_em - interval '7 days' WHERE id = '{jogadaId}'");
        await _host.ExecuteAsync(
            $"UPDATE atividades SET started_at = (SELECT expira_em - interval '6 days 12 hours' FROM jogadas WHERE id = '{jogadaId}') WHERE id = '{atividade.Id}'");
        (await ana.Client.PutAsJsonAsync(
            $"/api/atividades/{atividade.Id}/reacao",
            new ReacaoRequest(TipoReacao.Kudos),
            AppJsonContext.Default.ReacaoRequest,
            Token)).EnsureSuccessStatusCode();

        // O envio recuado pode cair antes de ObjetivoCarta.InicioProximoTreino (regra antiga) ou depois. Nos dois
        // casos a carta segue valendo: na regra do próximo treino, a segunda-feira está fora da janela da FIM DE
        // SEMANA e não faz falhar (decisão 0086). Nada é pago.
        Assert.Equal(SituacaoJogada.Aceita, Assert.Single(await GetJogadasAsync(bia, grupoId)).Situacao);
        Assert.Equal(0, (await GetEnergiaAsync(bia)).Detalhamento.Jogadas);
        Assert.Equal(0, await ContarNotificacoesAsync(ana, "JogadaConcluida"));
    }

    [Fact]
    public async Task Fusao_Invalida_Recusa()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        var variedade = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var outraVariedade = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var aposta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Aposta);

        await ApiTestHost.AssertProblemAsync(
            await PostJogadaAsync(ana, grupoId, variedade.Id, bia.Id, outraVariedade.Id),
            HttpStatusCode.BadRequest,
            "FUSAO_INVALIDA");
        await ApiTestHost.AssertProblemAsync(
            await PostJogadaAsync(ana, grupoId, variedade.Id, bia.Id, variedade.Id),
            HttpStatusCode.BadRequest,
            "FUSAO_INVALIDA");
        await ApiTestHost.AssertProblemAsync(
            await PostJogadaAsync(ana, grupoId, variedade.Id, bia.Id, aposta.Id),
            HttpStatusCode.BadRequest,
            "FUSAO_INVALIDA");
        await ApiTestHost.AssertProblemAsync(
            await PostJogadaAsync(ana, grupoId, variedade.Id, bia.Id, Guid.NewGuid()),
            HttpStatusCode.NotFound,
            "CARTA_NAO_ENCONTRADA");
        Assert.Empty(await GetJogadasAsync(bia, grupoId));
    }

    [Fact]
    public async Task Fusao_Recusada_PerdeAsDuasCartas()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        var variedade = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var antesDas8 = await JogoTestes.ComprarAsync(ana, CodigoCarta.AntesDas8);
        var jogadaId = await JogarAsync(ana, grupoId, variedade.Id, bia.Id, antesDas8.Id);

        Assert.Equal(HttpStatusCode.NoContent, (await PutRespostaAsync(bia, jogadaId, "Recusada")).StatusCode);

        Assert.Empty((await JogoTestes.GetLojaAsync(ana)).Mao);
        Assert.Equal(Fadiga.Cargas, (await GetEnergiaAsync(bia)).FadigaRestante);
    }

    [Fact]
    public async Task Fusao_NaoAceitaMudancaDePlanos_MasODesafioDuploDevolveAsDuas()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        await JogoTestes.DarEnergiaAsync(_host, bia, grupoId, 7);
        var variedade = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var antesDas8 = await JogoTestes.ComprarAsync(ana, CodigoCarta.AntesDas8);
        var mudanca = await JogoTestes.ComprarAsync(bia, CodigoCarta.MudancaDePlanos);
        var duplo = await JogoTestes.ComprarAsync(bia, CodigoCarta.DesafioDuplo);
        var jogadaId = await JogarAsync(ana, grupoId, variedade.Id, bia.Id, antesDas8.Id);

        await ApiTestHost.AssertProblemAsync(
            await PutRespostaAsync(bia, jogadaId, "Aceita", mudanca.Id, CodigoCarta.FimDeSemana),
            HttpStatusCode.BadRequest,
            "CARTA_INVALIDA");

        Assert.Equal(HttpStatusCode.NoContent, (await PutRespostaAsync(bia, jogadaId, "Aceita", duplo.Id)).StatusCode);

        var devolvida = Assert.Single(await GetJogadasAsync(ana, grupoId), j => j.Recebida);
        Assert.True(devolvida.DesafioDuplo);
        Assert.Equal(CodigoCarta.Variedade, devolvida.Carta.Codigo);
        Assert.Equal(CodigoCarta.AntesDas8, devolvida.CartaFusao?.Codigo);
        // 35 + 40 = 75, mais 20%.
        Assert.Equal(90, devolvida.Recompensa);
        // As duas Provocações saíram da Mão da Ana no arremesso.
        Assert.DoesNotContain((await JogoTestes.GetLojaAsync(ana)).Mao, c => c.Tipo == TipoCarta.Provocacao);
    }

    [Fact]
    public async Task Variedade_EvitaOTipoDaUltimaVerificada_SemContarPendenteSemMoral()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        await InserirTreinoAsync(bia, grupoId, TipoAtividade.Corrida, "Verificada", horasAtras: 5);
        await InserirTreinoAsync(bia, grupoId, TipoAtividade.Ciclismo, "AguardandoFeedback", horasAtras: 1);

        Assert.Equal(TipoAtividade.Corrida, await JogarVariedadeAsync(ana, bia, grupoId));
    }

    [Theory]
    [InlineData("AguardandoFeedback")]
    [InlineData("EmRevisao")]
    [InlineData("Contestada")]
    public async Task Variedade_ContaOTreinoPendenteEmQueQuemJogaDeuMoral(string situacao)
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        await InserirTreinoAsync(bia, grupoId, TipoAtividade.Corrida, "Verificada", horasAtras: 5);
        await InserirTreinoAsync(bia, grupoId, TipoAtividade.Ciclismo, situacao, horasAtras: 1, moralDe: ana);

        Assert.Equal(TipoAtividade.Ciclismo, await JogarVariedadeAsync(ana, bia, grupoId));
    }

    [Theory]
    [InlineData("Rejeitada")]
    [InlineData("Anulada")]
    public async Task Variedade_IgnoraTreinoRejeitadoOuAnuladoMesmoComMoral(string situacao)
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        await InserirTreinoAsync(bia, grupoId, TipoAtividade.Corrida, "Verificada", horasAtras: 5);
        await InserirTreinoAsync(bia, grupoId, TipoAtividade.Ciclismo, situacao, horasAtras: 1, moralDe: ana);

        Assert.Equal(TipoAtividade.Corrida, await JogarVariedadeAsync(ana, bia, grupoId));
    }

    [Fact]
    public async Task Variedade_EntreVerificadaEComMoral_ValeAQueComecouPorUltimo()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        await InserirTreinoAsync(bia, grupoId, TipoAtividade.Ciclismo, "AguardandoFeedback", horasAtras: 5, moralDe: ana);
        await InserirTreinoAsync(bia, grupoId, TipoAtividade.Corrida, "Verificada", horasAtras: 1);

        Assert.Equal(TipoAtividade.Corrida, await JogarVariedadeAsync(ana, bia, grupoId));
    }

    [Fact]
    public async Task Variedade_SemTreinoDeReferencia_NaoEvitaNenhumTipo()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        await InserirTreinoAsync(bia, grupoId, TipoAtividade.Ciclismo, "AguardandoFeedback", horasAtras: 1);

        Assert.Null(await JogarVariedadeAsync(ana, bia, grupoId));
    }

    [Fact]
    public async Task DesafioDuplo_Variedade_UsaOTreinoQueQuemDevolveAprovou()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        await JogoTestes.DarEnergiaAsync(_host, bia, grupoId, 4);
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var duplo = await JogoTestes.ComprarAsync(bia, CodigoCarta.DesafioDuplo);
        var jogadaId = await JogarAsync(ana, grupoId, carta.Id, bia.Id);
        // A Ana só tem treinos verificados do tipo Outro; a Bia deu moral numa Natação ainda pendente.
        await InserirTreinoAsync(ana, grupoId, TipoAtividade.Natacao, "AguardandoFeedback", horasAtras: 1, moralDe: bia);

        Assert.Equal(HttpStatusCode.NoContent, (await PutRespostaAsync(bia, jogadaId, "Aceita", duplo.Id)).StatusCode);

        var devolvida = Assert.Single(await GetJogadasAsync(ana, grupoId), j => j.Recebida);
        Assert.Equal(TipoAtividade.Natacao, devolvida.TipoEvitar);
    }

    [Fact]
    public async Task MudancaDePlanos_ParaVariedade_UsaOUltimoTreinoDeQuemResponde()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        await JogoTestes.DarEnergiaAsync(_host, bia, grupoId, 3);
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.FimDeSemana);
        var mudanca = await JogoTestes.ComprarAsync(bia, CodigoCarta.MudancaDePlanos);
        var jogadaId = await JogarAsync(ana, grupoId, carta.Id, bia.Id);
        // Pendente e sem moral de ninguém: a Bia conhece os próprios treinos, então ele já conta.
        await InserirTreinoAsync(bia, grupoId, TipoAtividade.Yoga, "AguardandoFeedback", horasAtras: 1);

        Assert.Equal(
            HttpStatusCode.NoContent,
            (await PutRespostaAsync(bia, jogadaId, "Aceita", mudanca.Id, CodigoCarta.Variedade)).StatusCode);

        var trocada = Assert.Single(await GetJogadasAsync(bia, grupoId));
        Assert.Equal(CodigoCarta.Variedade, trocada.Objetivo);
        Assert.Equal(TipoAtividade.Yoga, trocada.TipoEvitar);
    }

    [Fact]
    public async Task Previa_DevolveOQueOArremessoFixa()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        await InserirTreinoAsync(bia, grupoId, TipoAtividade.Corrida, "Verificada", horasAtras: 5);
        await InserirTreinoAsync(bia, grupoId, TipoAtividade.Ciclismo, "AguardandoFeedback", horasAtras: 1, moralDe: ana);
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);

        var previa = await GetPreviaAsync(ana, grupoId, bia.Id, carta.Id);

        Assert.Equal(TipoAtividade.Ciclismo, previa.TipoEvitar);
        Assert.Null(previa.DuracaoAlvoSegundos);
        Assert.Equal(35, previa.RecompensaDestinatario);
        Assert.Equal(35, previa.RecompensaRemetente);
        // A prévia não grava nada.
        Assert.Empty(await GetJogadasAsync(bia, grupoId));

        await JogarAsync(ana, grupoId, carta.Id, bia.Id);
        var jogada = Assert.Single(await GetJogadasAsync(bia, grupoId));
        Assert.Equal(previa.TipoEvitar, jogada.TipoEvitar);
        Assert.Equal(previa.RecompensaDestinatario, jogada.Recompensa);
        Assert.InRange((jogada.ExpiraEm - previa.ExpiraEm).Duration(), TimeSpan.Zero, TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Previa_DeFusao_SomaOsPrecosEOBonus()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        var variedade = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var antesDas8 = await JogoTestes.ComprarAsync(ana, CodigoCarta.AntesDas8);

        var previa = await GetPreviaAsync(ana, grupoId, bia.Id, variedade.Id, antesDas8.Id);

        // 35 + 40 = 75, mais 20% para quem cumpre; metade da soma para quem joga.
        Assert.Equal(90, previa.RecompensaDestinatario);
        Assert.Equal(75, previa.RecompensaRemetente);
        Assert.Null(previa.TipoEvitar);
    }

    [Fact]
    public async Task Previa_ConfereOGrupoEAsCartasComoOArremesso()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        var cara = await _host.CreateUsuarioAsync();
        var duracao = await JogoTestes.ComprarAsync(ana, CodigoCarta.Mais10Min);
        var resposta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Aposta);

        await ApiTestHost.AssertProblemAsync(
            await cara.Client.GetAsync(PreviaUrl(grupoId, bia.Id, duracao.Id), Token),
            HttpStatusCode.NotFound,
            "GRUPO_NAO_ENCONTRADO");
        await ApiTestHost.AssertProblemAsync(
            await ana.Client.GetAsync(PreviaUrl(grupoId, cara.Id, duracao.Id), Token),
            HttpStatusCode.BadRequest,
            "DESTINATARIO_INVALIDO");
        await ApiTestHost.AssertProblemAsync(
            await ana.Client.GetAsync(PreviaUrl(grupoId, bia.Id, Guid.NewGuid()), Token),
            HttpStatusCode.NotFound,
            "CARTA_NAO_ENCONTRADA");
        await ApiTestHost.AssertProblemAsync(
            await ana.Client.GetAsync(PreviaUrl(grupoId, bia.Id, resposta.Id), Token),
            HttpStatusCode.BadRequest,
            "CARTA_INVALIDA");
        await ApiTestHost.AssertProblemAsync(
            await ana.Client.GetAsync(PreviaUrl(grupoId, bia.Id, duracao.Id), Token),
            HttpStatusCode.Conflict,
            "SEM_DESAFIO_ATIVO");
    }

    [Fact]
    public async Task Mais20Min_ComMinimoPorTipo_PedeOAlvoDoTipoDoTreino()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        await IniciarDesafioComYogaAsync(ana, grupoId);
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Mais20Min);

        // Decisão 0097: 1h + 20 min no geral, e 30 min + 20 min na Yoga.
        var previa = await GetPreviaAsync(ana, grupoId, bia.Id, carta.Id);
        Assert.Equal(4800, previa.DuracaoAlvoSegundos);
        var alvoDaPrevia = Assert.Single(previa.AlvosPorTipo);
        Assert.Equal([TipoAtividade.Yoga], alvoDaPrevia.Tipos);
        Assert.Equal(3000, alvoDaPrevia.DuracaoAlvoSegundos);

        var jogadaId = await JogarAsync(ana, grupoId, carta.Id, bia.Id);
        Assert.Equal(3000, Assert.Single(Assert.Single(await GetJogadasAsync(bia, grupoId)).AlvosPorTipo!).DuracaoAlvoSegundos);
        Assert.Equal(HttpStatusCode.NoContent, (await PutRespostaAsync(bia, jogadaId, "Aceita")).StatusCode);

        // 1h de Yoga passa dos 50 min da Yoga, sem chegar a 1h20 do alvo geral.
        var atividade = await PostAtividadeAsync(bia, grupoId, TipoAtividade.Yoga);
        Assert.Equal(SituacaoJogada.AguardandoVerificacao, Assert.Single(await GetJogadasAsync(bia, grupoId)).Situacao);

        (await ana.Client.PutAsJsonAsync(
            $"/api/atividades/{atividade.Id}/reacao",
            new ReacaoRequest(TipoReacao.Kudos),
            AppJsonContext.Default.ReacaoRequest,
            Token)).EnsureSuccessStatusCode();

        Assert.Equal(SituacaoJogada.Concluida, Assert.Single(await GetJogadasAsync(bia, grupoId)).Situacao);
        Assert.Equal(1, await ContarNotificacoesAsync(ana, "JogadaConcluida"));
    }

    [Fact]
    public async Task Mais20Min_ComMinimoPorTipo_TipoSemMinimoSegueOAlvoGeral()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        await IniciarDesafioComYogaAsync(ana, grupoId);
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Mais20Min);
        var jogadaId = await JogarAsync(ana, grupoId, carta.Id, bia.Id);
        Assert.Equal(HttpStatusCode.NoContent, (await PutRespostaAsync(bia, jogadaId, "Aceita")).StatusCode);

        // 1h de Corrida não chega a 1h20: o dia ainda pode somar, e a carta continua valendo.
        await PostAtividadeAsync(bia, grupoId, TipoAtividade.Corrida);

        Assert.Equal(SituacaoJogada.Aceita, Assert.Single(await GetJogadasAsync(bia, grupoId)).Situacao);
    }

    [Fact]
    public async Task Mais20Min_SemDesafioGravado_SegueOAlvoUnico()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        await IniciarDesafioComYogaAsync(ana, grupoId);
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Mais20Min);
        var jogadaId = await JogarAsync(ana, grupoId, carta.Id, bia.Id);
        // Uma Jogada de antes da decisão 0097.
        await _host.ExecuteAsync($"UPDATE jogadas SET desafio_id = NULL WHERE id = '{jogadaId}'");
        Assert.Equal(HttpStatusCode.NoContent, (await PutRespostaAsync(bia, jogadaId, "Aceita")).StatusCode);

        await PostAtividadeAsync(bia, grupoId, TipoAtividade.Yoga);

        var jogada = Assert.Single(await GetJogadasAsync(bia, grupoId));
        Assert.Empty(jogada.AlvosPorTipo!);
        Assert.Equal(SituacaoJogada.Aceita, jogada.Situacao);
    }

    [Fact]
    public async Task DesafioDuplo_CartaDeDuracao_DevolveOsAlvosPorTipo()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        await IniciarDesafioComYogaAsync(ana, grupoId);
        await JogoTestes.DarEnergiaAsync(_host, bia, grupoId, 4);
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Mais10Min);
        var duplo = await JogoTestes.ComprarAsync(bia, CodigoCarta.DesafioDuplo);
        var jogadaId = await JogarAsync(ana, grupoId, carta.Id, bia.Id);

        Assert.Equal(HttpStatusCode.NoContent, (await PutRespostaAsync(bia, jogadaId, "Aceita", duplo.Id)).StatusCode);

        var devolvida = Assert.Single(await GetJogadasAsync(ana, grupoId), j => j.Recebida);
        Assert.Equal(4200, devolvida.DuracaoAlvoSegundos);
        Assert.Equal(2400, Assert.Single(devolvida.AlvosPorTipo!).DuracaoAlvoSegundos);
    }

    [Fact]
    public async Task MudancaDePlanos_ParaCartaDeDuracao_FixaOsAlvosPorTipo()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        await IniciarDesafioComYogaAsync(ana, grupoId);
        await JogoTestes.DarEnergiaAsync(_host, bia, grupoId, 3);
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var mudanca = await JogoTestes.ComprarAsync(bia, CodigoCarta.MudancaDePlanos);
        var jogadaId = await JogarAsync(ana, grupoId, carta.Id, bia.Id);
        Assert.Empty(Assert.Single(await GetJogadasAsync(bia, grupoId)).AlvosPorTipo!);

        Assert.Equal(
            HttpStatusCode.NoContent,
            (await PutRespostaAsync(bia, jogadaId, "Aceita", mudanca.Id, CodigoCarta.Mais10Min)).StatusCode);

        var trocada = Assert.Single(await GetJogadasAsync(bia, grupoId));
        Assert.Equal(4200, trocada.DuracaoAlvoSegundos);
        Assert.Equal(2400, Assert.Single(trocada.AlvosPorTipo!).DuracaoAlvoSegundos);
    }

    /// <summary>Um desafio ativo de 1h por dia, com mínimo de 30 min para a Yoga (decisão 0045).</summary>
    private async Task IniciarDesafioComYogaAsync(TestUsuario criador, Guid grupoId)
    {
        var desafioId = Guid.NewGuid();
        await _host.ExecuteAsync($"""
            INSERT INTO desafios (
                id, grupo_id, criador_id, nome, data_inicio, data_fim, duracao_minima_segundos, sessoes_por_semana)
            SELECT '{desafioId}', g.id, '{criador.Id}', 'Competição',
                date_trunc('week', now() AT TIME ZONE g.fuso_horario)::date - 7,
                date_trunc('week', now() AT TIME ZONE g.fuso_horario)::date + 20,
                3600, 3
            FROM grupos g
            WHERE g.id = '{grupoId}'
            """);
        await _host.ExecuteAsync($"""
            INSERT INTO metas_tipo_desafio (desafio_id, ordem, tipos, duracao_minima_segundos)
            VALUES ('{desafioId}', 0, ARRAY['{TipoAtividade.Yoga}'], 1800)
            """);
    }

    /// <summary>Ana e Bia no modo Jogo, num grupo só delas; Ana com Energia para algumas cartas.</summary>
    private async Task<(TestUsuario Ana, TestUsuario Bia, Guid GrupoId)> CriarParAsync()
    {
        var ana = await _host.CreateUsuarioAsync("Ana");
        var grupoId = await _host.CreateGrupoAsync(ana);
        var bia = await _host.AddMembroAsync(grupoId, nome: "Bia");
        await JogoTestes.AtivarJogoAsync(_host, ana);
        await JogoTestes.AtivarJogoAsync(_host, bia);
        await JogoTestes.DarEnergiaAsync(_host, ana, grupoId, 12);
        return (ana, bia, grupoId);
    }

    /// <summary>A Ana joga uma VARIEDADE na Bia e devolve o tipo a evitar que ficou na Jogada.</summary>
    private static async Task<string?> JogarVariedadeAsync(TestUsuario ana, TestUsuario bia, Guid grupoId)
    {
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        await JogarAsync(ana, grupoId, carta.Id, bia.Id);
        return Assert.Single(await GetJogadasAsync(bia, grupoId)).TipoEvitar;
    }

    /// <summary>
    /// Um treino gravado direto no banco, já na situação pedida. <paramref name="moralDe"/> deixa um
    /// <c>Kudos</c> sem passar pela regra que verificaria a atividade.
    /// </summary>
    private async Task InserirTreinoAsync(
        TestUsuario autor,
        Guid grupoId,
        string tipo,
        string situacao,
        int horasAtras,
        TestUsuario? moralDe = null)
    {
        var id = Guid.NewGuid();
        await _host.ExecuteAsync($"""
            INSERT INTO atividades (
                id, grupo_id, usuario_id, tipo, duracao_segundos, started_at, tipo_comprovacao,
                situacao_verificacao, verified_at)
            VALUES (
                '{id}', '{grupoId}', '{autor.Id}', '{tipo}', 1800, now() - interval '{horasAtras} hours',
                'RegistroManual', '{situacao}', CASE WHEN '{situacao}' = 'Verificada' THEN now() END)
            """);
        if (moralDe is not null)
        {
            await _host.ExecuteAsync(
                $"INSERT INTO reacoes_atividade (atividade_id, usuario_id, tipo) VALUES ('{id}', '{moralDe.Id}', 'Kudos')");
        }
    }

    private static string PreviaUrl(Guid grupoId, Guid destinatarioId, Guid cartaId, Guid? cartaFusaoId = null) =>
        $"/api/grupos/{grupoId}/jogadas/previa?destinatarioId={destinatarioId}&cartaId={cartaId}"
        + (cartaFusaoId is null ? "" : $"&cartaFusaoId={cartaFusaoId}");

    private static async Task<PreviaJogadaResponse> GetPreviaAsync(
        TestUsuario remetente,
        Guid grupoId,
        Guid destinatarioId,
        Guid cartaId,
        Guid? cartaFusaoId = null) =>
        (await remetente.Client.GetFromJsonAsync(
            PreviaUrl(grupoId, destinatarioId, cartaId, cartaFusaoId),
            AppJsonContext.Default.PreviaJogadaResponse,
            Token))!;

    private static Task<HttpResponseMessage> PostJogadaAsync(
        TestUsuario remetente,
        Guid grupoId,
        Guid cartaId,
        Guid destinatarioId,
        Guid? cartaFusaoId = null) =>
        remetente.Client.PostAsJsonAsync(
            $"/api/grupos/{grupoId}/jogadas",
            new JogarCartaRequest(cartaId, destinatarioId, cartaFusaoId),
            AppJsonContext.Default.JogarCartaRequest,
            Token);

    private static async Task<Guid> JogarAsync(
        TestUsuario remetente,
        Guid grupoId,
        Guid cartaId,
        Guid destinatarioId,
        Guid? cartaFusaoId = null)
    {
        var response = await PostJogadaAsync(remetente, grupoId, cartaId, destinatarioId, cartaFusaoId);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync(AppJsonContext.Default.JogadaCriadaResponse, Token))!.Id;
    }

    private static Task<HttpResponseMessage> PutRespostaAsync(
        TestUsuario usuario,
        Guid jogadaId,
        string resposta,
        Guid? cartaRespostaId = null,
        string? objetivo = null) =>
        usuario.Client.PutAsJsonAsync(
            $"/api/jogadas/{jogadaId}/resposta",
            new ResponderJogadaRequest(resposta, cartaRespostaId, objetivo),
            AppJsonContext.Default.ResponderJogadaRequest,
            Token);

    private static async Task<IReadOnlyList<JogadaResponse>> GetJogadasAsync(TestUsuario usuario, Guid grupoId) =>
        (await usuario.Client.GetFromJsonAsync($"/api/grupos/{grupoId}/jogadas", AppJsonContext.Default.JogadasResponse, Token))!
            .Jogadas;

    private static async Task<EnergiaResponse> GetEnergiaAsync(TestUsuario usuario) =>
        (await usuario.Client.GetFromJsonAsync("/api/jogo/energia", AppJsonContext.Default.EnergiaResponse, Token))!;

    private Task<long> ContarNotificacoesAsync(TestUsuario usuario, string tipo) =>
        _host.CountAsync($"SELECT count(*) FROM notificacoes WHERE usuario_id = '{usuario.Id}' AND tipo = '{tipo}'");

    private static async Task<AtividadeResponse> PostAtividadeAsync(
        TestUsuario usuario,
        Guid grupoId,
        string tipo = TipoAtividade.Corrida)
    {
        var response = await PostAtividadeResponseAsync(usuario, grupoId, tipo);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync(AppJsonContext.Default.AtividadeResponse, Token))!;
    }

    private static Task<HttpResponseMessage> PostAtividadeResponseAsync(
        TestUsuario usuario,
        Guid grupoId,
        string tipo = TipoAtividade.Corrida) =>
        usuario.Client.PostAsJsonAsync(
            $"/api/grupos/{grupoId}/atividades",
            new CriarAtividadeRequest(
                tipo,
                3600,
                DateTimeOffset.UtcNow,
                "Treino",
                TipoComprovacao.RegistroManual),
            AppJsonContext.Default.CriarAtividadeRequest,
            Token);

    private static async Task<IReadOnlyList<JogadaPendenteResponse>> GetPendentesAsync(TestUsuario usuario) =>
        (await usuario.Client.GetFromJsonAsync(
            "/api/jogadas/pendentes", AppJsonContext.Default.JogadasPendentesResponse, Token))!.Jogadas;

    private Task ExpirarAsync(Guid jogadaId) =>
        _host.ExecuteAsync($"""
            UPDATE jogadas SET enviada_em = now() - interval '2 hours', expira_em = now() - interval '1 minute'
            WHERE id = '{jogadaId}'
            """);

    /// <summary>Faz o treino começar no meio do caminho entre o envio e o aceite da Jogada.</summary>
    private Task MoverParaAntesDoAceiteAsync(Guid atividadeId, Guid jogadaId) =>
        _host.ExecuteAsync($"""
            UPDATE atividades
            SET started_at = (SELECT enviada_em + (respondida_em - enviada_em) / 2 FROM jogadas WHERE id = '{jogadaId}')
            WHERE id = '{atividadeId}'
            """);
}
