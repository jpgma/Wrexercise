using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Wrexercise.Features.Jogo;
using Wrexercise.Infrastructure.Json;

namespace Wrexercise.IntegrationTests.Features.Jogo;

/// <summary>Com a flag TodoMundo desligada, como em produção, a carta Global e a Convocação somem (decisão 0092).</summary>
public sealed class TodoMundoFlagTests : IAsyncLifetime
{
    private ApiTestHost _host = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() =>
        _host = await ApiTestHost.CreateAsync(builder => builder.UseSetting("FeatureFlags:TodoMundo", "false"));

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task Loja_Desligada_NaoMostraCartasGlobais()
    {
        var ana = await _host.CreateUsuarioAsync();

        var loja = await JogoTestes.GetLojaAsync(ana);

        Assert.Equal(11, loja.Catalogo.Count);
        Assert.DoesNotContain(loja.Catalogo, c => c.Tipo == TipoCarta.Global);
    }

    [Fact]
    public async Task Comprar_Desligada_RecusaTodoMundo()
    {
        var ana = await _host.CreateUsuarioAsync();

        await ApiTestHost.AssertProblemAsync(
            await JogoTestes.PostCompraAsync(ana, CodigoCarta.TodoMundo),
            HttpStatusCode.BadRequest,
            "CARTA_INVALIDA");
    }

    [Fact]
    public async Task Convocacoes_Desligada_Retorna404()
    {
        var ana = await _host.CreateUsuarioAsync();
        var grupoId = await _host.CreateGrupoAsync(ana);

        var response = await ana.Client.GetAsync($"/api/grupos/{grupoId}/convocacoes", Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Sessao_Desligada_NaoListaAFlag()
    {
        var ana = await _host.CreateUsuarioAsync();

        var sessao = await ana.Client.GetFromJsonAsync(
            "/api/autenticacao/sessao",
            AppJsonContext.Default.SessaoResponse,
            Token);

        Assert.Empty(sessao!.FeatureFlags);
    }

    [Fact]
    public async Task Sessao_Ligada_ListaTodoMundo()
    {
        await using var host = await ApiTestHost.CreateAsync();
        var ana = await host.CreateUsuarioAsync();

        var sessao = await ana.Client.GetFromJsonAsync(
            "/api/autenticacao/sessao",
            AppJsonContext.Default.SessaoResponse,
            Token);

        Assert.Equal(["TodoMundo"], sessao!.FeatureFlags);
    }
}
