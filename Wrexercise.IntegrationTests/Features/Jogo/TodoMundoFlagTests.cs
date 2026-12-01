using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Wrexercise.Features.Jogo;
using Wrexercise.Infrastructure.Json;

namespace Wrexercise.IntegrationTests.Features.Jogo;

/// <summary>
/// Com a flag TodoMundo desligada, como em produção, o TODO MUNDO some (decisão 0092). As Convocações continuam, para
/// o IMITA EU! (decisão 0094).
/// </summary>
public sealed class TodoMundoFlagTests : IAsyncLifetime
{
    private ApiTestHost _host = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() =>
        _host = await ApiTestHost.CreateAsync(builder => builder.UseSetting("FeatureFlags:TodoMundo", "false"));

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task Loja_Desligada_SoEscondeOTodoMundo()
    {
        var ana = await _host.CreateUsuarioAsync();

        var loja = await JogoTestes.GetLojaAsync(ana);

        Assert.Equal(12, loja.Catalogo.Count);
        Assert.DoesNotContain(loja.Catalogo, c => c.Codigo == CodigoCarta.TodoMundo);
        Assert.Contains(loja.Catalogo, c => c.Codigo == CodigoCarta.ImitaEu);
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
    public async Task Convocar_Desligada_RecusaOTodoMundoJaComprado()
    {
        var ana = await _host.CreateUsuarioAsync();
        var grupoId = await _host.CreateGrupoAsync(ana);
        var bia = await _host.AddMembroAsync(grupoId);
        await JogoTestes.AtivarJogoAsync(_host, ana);
        await JogoTestes.AtivarJogoAsync(_host, bia);

        // Uma carta comprada quando a flag estava ligada.
        var cartaId = Guid.NewGuid();
        await _host.ExecuteAsync(
            $"INSERT INTO cartas (id, usuario_id, codigo, preco) VALUES ('{cartaId}', '{ana.Id}', '{CodigoCarta.TodoMundo}', 150)");

        Assert.Equal(
            HttpStatusCode.OK,
            (await ana.Client.GetAsync($"/api/grupos/{grupoId}/convocacoes", Token)).StatusCode);
        await ApiTestHost.AssertProblemAsync(
            await ana.Client.PostAsJsonAsync(
                $"/api/grupos/{grupoId}/convocacoes",
                new ConvocarRequest(cartaId, "Ciclismo"),
                AppJsonContext.Default.ConvocarRequest,
                Token),
            HttpStatusCode.BadRequest,
            "CARTA_INVALIDA");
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
