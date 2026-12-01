using System.Net;
using System.Net.Http.Json;
using Wrexercise.Features.Atividades;
using Wrexercise.Features.Atividades.Contracts;
using Wrexercise.Features.Jogo;
using Wrexercise.Features.Reacoes;
using Wrexercise.Infrastructure.Json;

namespace Wrexercise.IntegrationTests.Features.Jogo;

/// <summary>Decisão 0093: a VOCÊ VAI DE…, a CONTRAPROPOSTA e o DESAFIO DUPLO que escolhe o tipo de volta.</summary>
public sealed class VoceVaiDeRoutesTests : IAsyncLifetime
{
    private ApiTestHost _host = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _host = await ApiTestHost.CreateAsync();

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task Loja_TemAsDuasCartasEOsTiposEscolhiveis()
    {
        var (ana, _, _) = await CriarParAsync();

        var loja = await JogoTestes.GetLojaAsync(ana);

        Assert.Contains(loja.Catalogo, c => c.Codigo == CodigoCarta.VoceVaiDe && c.Preco == 50);
        Assert.Contains(loja.Catalogo, c => c.Codigo == CodigoCarta.Contraproposta && c.Preco == 20);
        Assert.Equal(CatalogoCartas.TiposEscolhiveis, loja.TiposEscolhiveis);
    }

    [Fact]
    public async Task Jogar_SemTipoComTipoInvalidoOuComTipoEmOutraCarta_Recusa()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        var voceVaiDe = await JogoTestes.ComprarAsync(ana, CodigoCarta.VoceVaiDe);
        var variedade = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);

        foreach (var (cartaId, tipo) in new (Guid, string?)[]
                 {
                     (voceVaiDe.Id, null),
                     (voceVaiDe.Id, TipoAtividade.Outro),
                     (voceVaiDe.Id, "Xadrez"),
                     (variedade.Id, TipoAtividade.Natacao),
                 })
        {
            await ApiTestHost.AssertProblemAsync(
                await PostJogadaAsync(ana, grupoId, cartaId, bia.Id, tipo),
                HttpStatusCode.BadRequest,
                "DADOS_INVALIDOS");
        }

        Assert.Equal(2, (await JogoTestes.GetLojaAsync(ana)).Mao.Count);
    }

    [Fact]
    public async Task Jogar_NaoFundeComVariedade()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        var voceVaiDe = await JogoTestes.ComprarAsync(ana, CodigoCarta.VoceVaiDe);
        var variedade = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);

        await ApiTestHost.AssertProblemAsync(
            await PostJogadaAsync(ana, grupoId, voceVaiDe.Id, bia.Id, TipoAtividade.Natacao, variedade.Id),
            HttpStatusCode.BadRequest,
            "FUSAO_INVALIDA");
    }

    [Fact]
    public async Task ProximoTreinoDoTipoEscolhido_Conclui()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        var jogadaId = await JogarVoceVaiDeAsync(ana, bia, grupoId, TipoAtividade.Natacao);
        Assert.Equal(TipoAtividade.Natacao, Assert.Single(await GetJogadasAsync(bia, grupoId)).TipoAtividade);
        Assert.Equal(HttpStatusCode.NoContent, (await PutRespostaAsync(bia, jogadaId, "Aceita")).StatusCode);

        var atividade = await PostAtividadeAsync(bia, grupoId, TipoAtividade.Natacao);
        await DarMoralAsync(ana, atividade.Id);

        Assert.Equal(SituacaoJogada.Concluida, Assert.Single(await GetJogadasAsync(bia, grupoId)).Situacao);
        Assert.Equal(50, (await GetEnergiaAsync(bia)).Detalhamento.Jogadas);
    }

    [Fact]
    public async Task ProximoTreinoDeOutroTipo_Falha()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        var jogadaId = await JogarVoceVaiDeAsync(ana, bia, grupoId, TipoAtividade.Natacao);
        Assert.Equal(HttpStatusCode.NoContent, (await PutRespostaAsync(bia, jogadaId, "Aceita")).StatusCode);

        await PostAtividadeAsync(bia, grupoId, TipoAtividade.Corrida);

        Assert.Equal(SituacaoJogada.Falhou, Assert.Single(await GetJogadasAsync(ana, grupoId)).Situacao);
        Assert.True((await GetEnergiaAsync(bia)).FadigaRestante > 0);
    }

    [Fact]
    public async Task Contraproposta_TrocaOTipo_MasNaoPeloMesmo()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        await JogoTestes.DarEnergiaAsync(_host, bia, grupoId, 4);
        var contra = await JogoTestes.ComprarAsync(bia, CodigoCarta.Contraproposta);
        var jogadaId = await JogarVoceVaiDeAsync(ana, bia, grupoId, TipoAtividade.Natacao);

        await ApiTestHost.AssertProblemAsync(
            await PutRespostaAsync(bia, jogadaId, "Aceita", contra.Id, TipoAtividade.Natacao),
            HttpStatusCode.BadRequest,
            "OBJETIVO_INVALIDO");
        await ApiTestHost.AssertProblemAsync(
            await PutRespostaAsync(bia, jogadaId, "Aceita", contra.Id),
            HttpStatusCode.BadRequest,
            "OBJETIVO_INVALIDO");

        Assert.Equal(
            HttpStatusCode.NoContent,
            (await PutRespostaAsync(bia, jogadaId, "Aceita", contra.Id, TipoAtividade.Yoga)).StatusCode);

        var jogada = Assert.Single(await GetJogadasAsync(ana, grupoId));
        Assert.Equal(TipoAtividade.Yoga, jogada.TipoAtividade);
        Assert.Equal(CodigoCarta.Contraproposta, jogada.CartaResposta?.Codigo);
        Assert.Equal(50, jogada.Recompensa);
        Assert.Empty((await JogoTestes.GetLojaAsync(bia)).Mao);

        var atividade = await PostAtividadeAsync(bia, grupoId, TipoAtividade.Yoga);
        await DarMoralAsync(ana, atividade.Id);
        Assert.Equal(SituacaoJogada.Concluida, Assert.Single(await GetJogadasAsync(bia, grupoId)).Situacao);
    }

    [Fact]
    public async Task Contraproposta_ContraOutraCarta_Recusa()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        await JogoTestes.DarEnergiaAsync(_host, bia, grupoId, 4);
        var contra = await JogoTestes.ComprarAsync(bia, CodigoCarta.Contraproposta);
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var jogadaId = await JogarAsync(ana, grupoId, carta.Id, bia.Id);

        await ApiTestHost.AssertProblemAsync(
            await PutRespostaAsync(bia, jogadaId, "Aceita", contra.Id, TipoAtividade.Yoga),
            HttpStatusCode.BadRequest,
            "CARTA_INVALIDA");
    }

    [Fact]
    public async Task Contraproposta_NaFusao_TrocaSoOTipo()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        await JogoTestes.DarEnergiaAsync(_host, bia, grupoId, 4);
        var contra = await JogoTestes.ComprarAsync(bia, CodigoCarta.Contraproposta);
        var voceVaiDe = await JogoTestes.ComprarAsync(ana, CodigoCarta.VoceVaiDe);
        var fimDeSemana = await JogoTestes.ComprarAsync(ana, CodigoCarta.FimDeSemana);
        var jogadaId = await JogarAsync(ana, grupoId, voceVaiDe.Id, bia.Id, TipoAtividade.Natacao, fimDeSemana.Id);

        Assert.Equal(
            HttpStatusCode.NoContent,
            (await PutRespostaAsync(bia, jogadaId, "Aceita", contra.Id, TipoAtividade.Corrida)).StatusCode);

        var jogada = Assert.Single(await GetJogadasAsync(bia, grupoId));
        Assert.Equal(TipoAtividade.Corrida, jogada.TipoAtividade);
        Assert.Equal(CodigoCarta.FimDeSemana, jogada.CartaFusao?.Codigo);
    }

    [Fact]
    public async Task DesafioDuplo_NaVoceVaiDe_ExigeOTipoDeQuemEnviou()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        await JogoTestes.DarEnergiaAsync(_host, bia, grupoId, 5);
        var duplo = await JogoTestes.ComprarAsync(bia, CodigoCarta.DesafioDuplo);
        var jogadaId = await JogarVoceVaiDeAsync(ana, bia, grupoId, TipoAtividade.Natacao);

        await ApiTestHost.AssertProblemAsync(
            await PutRespostaAsync(bia, jogadaId, "Aceita", duplo.Id),
            HttpStatusCode.BadRequest,
            "DADOS_INVALIDOS");

        Assert.Equal(
            HttpStatusCode.NoContent,
            (await PutRespostaAsync(bia, jogadaId, "Aceita", duplo.Id, TipoAtividade.Ciclismo)).StatusCode);

        var jogadas = await GetJogadasAsync(ana, grupoId);
        var devolvida = Assert.Single(jogadas, j => j.Recebida);
        Assert.True(devolvida.DesafioDuplo);
        Assert.Equal(TipoAtividade.Ciclismo, devolvida.TipoAtividade);
        Assert.Equal(TipoAtividade.Natacao, Assert.Single(jogadas, j => !j.Recebida).TipoAtividade);
    }

    [Fact]
    public async Task DesafioDuplo_EmOutraCarta_RecusaOTipo()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        await JogoTestes.DarEnergiaAsync(_host, bia, grupoId, 5);
        var duplo = await JogoTestes.ComprarAsync(bia, CodigoCarta.DesafioDuplo);
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.Variedade);
        var jogadaId = await JogarAsync(ana, grupoId, carta.Id, bia.Id);

        await ApiTestHost.AssertProblemAsync(
            await PutRespostaAsync(bia, jogadaId, "Aceita", duplo.Id, TipoAtividade.Ciclismo),
            HttpStatusCode.BadRequest,
            "DADOS_INVALIDOS");
    }

    [Fact]
    public async Task Respostas_SemCartaNaoLevamTipo()
    {
        var (ana, bia, grupoId) = await CriarParAsync();
        var jogadaId = await JogarVoceVaiDeAsync(ana, bia, grupoId, TipoAtividade.Natacao);

        foreach (var resposta in new[] { "Aceita", "Recusada" })
        {
            await ApiTestHost.AssertProblemAsync(
                await PutRespostaAsync(bia, jogadaId, resposta, tipoAtividade: TipoAtividade.Yoga),
                HttpStatusCode.BadRequest,
                "DADOS_INVALIDOS");
        }
    }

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

    private static async Task<Guid> JogarVoceVaiDeAsync(TestUsuario ana, TestUsuario bia, Guid grupoId, string tipo)
    {
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.VoceVaiDe);
        return await JogarAsync(ana, grupoId, carta.Id, bia.Id, tipo);
    }

    private static Task<HttpResponseMessage> PostJogadaAsync(
        TestUsuario remetente,
        Guid grupoId,
        Guid cartaId,
        Guid destinatarioId,
        string? tipoAtividade,
        Guid? cartaFusaoId = null) =>
        remetente.Client.PostAsJsonAsync(
            $"/api/grupos/{grupoId}/jogadas",
            new JogarCartaRequest(cartaId, destinatarioId, cartaFusaoId, tipoAtividade),
            AppJsonContext.Default.JogarCartaRequest,
            Token);

    private static async Task<Guid> JogarAsync(
        TestUsuario remetente,
        Guid grupoId,
        Guid cartaId,
        Guid destinatarioId,
        string? tipoAtividade = null,
        Guid? cartaFusaoId = null)
    {
        var response = await PostJogadaAsync(remetente, grupoId, cartaId, destinatarioId, tipoAtividade, cartaFusaoId);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync(AppJsonContext.Default.JogadaCriadaResponse, Token))!.Id;
    }

    private static Task<HttpResponseMessage> PutRespostaAsync(
        TestUsuario usuario,
        Guid jogadaId,
        string resposta,
        Guid? cartaRespostaId = null,
        string? tipoAtividade = null) =>
        usuario.Client.PutAsJsonAsync(
            $"/api/jogadas/{jogadaId}/resposta",
            new ResponderJogadaRequest(resposta, cartaRespostaId, null, tipoAtividade),
            AppJsonContext.Default.ResponderJogadaRequest,
            Token);

    private static async Task<IReadOnlyList<JogadaResponse>> GetJogadasAsync(TestUsuario usuario, Guid grupoId) =>
        (await usuario.Client.GetFromJsonAsync($"/api/grupos/{grupoId}/jogadas", AppJsonContext.Default.JogadasResponse, Token))!
            .Jogadas;

    private static async Task<EnergiaResponse> GetEnergiaAsync(TestUsuario usuario) =>
        (await usuario.Client.GetFromJsonAsync("/api/jogo/energia", AppJsonContext.Default.EnergiaResponse, Token))!;

    private static async Task DarMoralAsync(TestUsuario revisor, Guid atividadeId) =>
        (await revisor.Client.PutAsJsonAsync(
            $"/api/atividades/{atividadeId}/reacao",
            new ReacaoRequest(TipoReacao.Kudos),
            AppJsonContext.Default.ReacaoRequest,
            Token)).EnsureSuccessStatusCode();

    private static async Task<AtividadeResponse> PostAtividadeAsync(TestUsuario usuario, Guid grupoId, string tipo)
    {
        var response = await usuario.Client.PostAsJsonAsync(
            $"/api/grupos/{grupoId}/atividades",
            new CriarAtividadeRequest(tipo, 3600, DateTimeOffset.UtcNow, "Treino", TipoComprovacao.RegistroManual),
            AppJsonContext.Default.CriarAtividadeRequest,
            Token);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync(AppJsonContext.Default.AtividadeResponse, Token))!;
    }
}
