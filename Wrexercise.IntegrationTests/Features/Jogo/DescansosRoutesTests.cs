using System.Net;
using System.Net.Http.Json;
using Wrexercise.Features.Jogo;
using Wrexercise.Infrastructure.Json;

namespace Wrexercise.IntegrationTests.Features.Jogo;

/// <summary>O Descanso da Loja e dos marcos de dias seguidos (ADR 0104).</summary>
public sealed class DescansosRoutesTests : IAsyncLifetime
{
    private const string HojeNoGrupo = "(now() AT TIME ZONE 'America/Sao_Paulo')::date";

    private ApiTestHost _host = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _host = await ApiTestHost.CreateAsync();

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task Comprar_ForaDoModoJogo_Recusa()
    {
        var ana = await _host.CreateUsuarioAsync();
        var grupoId = await _host.CreateGrupoAsync(ana);
        await JogoTestes.DarEnergiaAsync(_host, ana, grupoId, 10);

        await ApiTestHost.AssertProblemAsync(await PostCompraAsync(ana), HttpStatusCode.Conflict, "MODO_JOGO_NECESSARIO");
        Assert.False((await JogoTestes.GetLojaAsync(ana)).Descanso.ModoJogo);
    }

    [Fact]
    public async Task Comprar_SemSaldo_Recusa()
    {
        var ana = await _host.CreateUsuarioAsync();
        await JogoTestes.AtivarJogoAsync(_host, ana);

        await ApiTestHost.AssertProblemAsync(await PostCompraAsync(ana), HttpStatusCode.Conflict, "SALDO_INSUFICIENTE");
    }

    [Fact]
    public async Task Comprar_DesceOSaldo_EGuardaSoUm()
    {
        var ana = await _host.CreateUsuarioAsync();
        var grupoId = await _host.CreateGrupoAsync(ana);
        await JogoTestes.AtivarJogoAsync(_host, ana);
        await JogoTestes.DarEnergiaAsync(_host, ana, grupoId, 15);
        var antes = (await JogoTestes.GetLojaAsync(ana)).Saldo;

        var response = await PostCompraAsync(ana);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var descanso = (await response.Content.ReadFromJsonAsync(AppJsonContext.Default.DescansoResponse, Token))!;
        Assert.Equal((1, 60), (descanso.Guardados, descanso.Preco));
        var loja = await JogoTestes.GetLojaAsync(ana);
        Assert.Equal(antes - 60, loja.Saldo);
        Assert.Empty(loja.Mao);
        Assert.Equal(1, loja.Descanso.Guardados);

        await ApiTestHost.AssertProblemAsync(await PostCompraAsync(ana), HttpStatusCode.Conflict, "DESCANSO_JA_GUARDADO");
    }

    [Fact]
    public async Task MarcoDeSeteDias_DaUmDescansoGratis_SoNoModoJogo_EUmaVez()
    {
        var ana = await _host.CreateUsuarioAsync();
        var grupoId = await _host.CreateGrupoAsync(ana);
        await CriarDiasVerificadosAsync(ana, grupoId, Enumerable.Range(1, 7));

        // No modo App, o marco não dá Descanso.
        Assert.Equal(0, (await JogoTestes.GetLojaAsync(ana)).Descanso.Guardados);

        await JogoTestes.AtivarJogoAsync(_host, ana);
        Assert.Equal(1, (await JogoTestes.GetLojaAsync(ana)).Descanso.Guardados);
        Assert.Equal(1, (await JogoTestes.GetLojaAsync(ana)).Descanso.Guardados);
        Assert.Equal(1L, await _host.ScalarAsync<long>(
            $"SELECT count(*) FROM descansos WHERE usuario_id = '{ana.Id}' AND origem = 'Marco7' AND preco = 0"));
    }

    [Fact]
    public async Task Descanso_NaoCobreOSegundoDiaDaMesmaSemana()
    {
        var ana = await _host.CreateUsuarioAsync();
        var grupoId = await _host.CreateGrupoAsync(ana);
        // Duas semanas atrás inteiras, de segunda a domingo, sem a terça e sem a sexta.
        await _host.ExecuteAsync($"""
            INSERT INTO descansos (usuario_id, origem, preco, created_at)
            VALUES ('{ana.Id}', 'Compra', 60, now() - interval '60 days'),
                ('{ana.Id}', 'Compra', 60, now() - interval '60 days')
            """);
        await _host.ExecuteAsync($"""
            INSERT INTO atividades (
                grupo_id, usuario_id, tipo, duracao_segundos, started_at, tipo_comprovacao,
                situacao_verificacao, verified_at)
            SELECT '{grupoId}', '{ana.Id}', 'Outro', 1800,
                (dia + time '12:00') AT TIME ZONE 'America/Sao_Paulo', 'RegistroManual', 'Verificada', now()
            FROM generate_series(
                date_trunc('week', {HojeNoGrupo})::date - 21,
                date_trunc('week', {HojeNoGrupo})::date - 8,
                interval '1 day') AS dia
            WHERE extract(isodow FROM dia) NOT IN (2, 5)
                OR dia < date_trunc('week', {HojeNoGrupo})::date - 14
            """);

        var calendario = (await ana.Client.GetFromJsonAsync(
            "/api/usuarios/eu/perfil", AppJsonContext.Default.MeuPerfilResponse, Token))!.Calendario;

        var descanso = Assert.Single(calendario.Descansos);
        Assert.Equal(DayOfWeek.Tuesday, descanso.DayOfWeek);
    }

    private static Task<HttpResponseMessage> PostCompraAsync(TestUsuario usuario) =>
        usuario.Client.PostAsync("/api/jogo/descansos", null, Token);

    /// <summary>Um treino verificado ao meio-dia em cada um dos dias, contados para trás a partir de hoje.</summary>
    private Task CriarDiasVerificadosAsync(TestUsuario usuario, Guid grupoId, IEnumerable<int> diasAtras) =>
        _host.ExecuteAsync($"""
            INSERT INTO atividades (
                grupo_id, usuario_id, tipo, duracao_segundos, started_at, tipo_comprovacao,
                situacao_verificacao, verified_at)
            SELECT '{grupoId}', '{usuario.Id}', 'Outro', 1800,
                (({HojeNoGrupo} - d) + time '12:00') AT TIME ZONE 'America/Sao_Paulo', 'RegistroManual',
                'Verificada', now()
            FROM unnest(ARRAY[{string.Join(", ", diasAtras)}]) AS d
            """);
}
