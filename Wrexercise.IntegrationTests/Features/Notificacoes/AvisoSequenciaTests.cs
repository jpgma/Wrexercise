using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Wrexercise.Features.Notificacoes;
using Wrexercise.Infrastructure.Json;

namespace Wrexercise.IntegrationTests.Features.Notificacoes;

/// <summary>O aviso das 20h dos dias seguidos (ADR 0104).</summary>
public sealed class AvisoSequenciaTests : IAsyncLifetime
{
    private const string HojeNoGrupo = "(now() AT TIME ZONE 'America/Sao_Paulo')::date";

    private ApiTestHost _host = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _host = await ApiTestHost.CreateAsync();

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task Avisa_UmaVez_SoQuemTem3DiasESemTreinoHoje()
    {
        var ana = await _host.CreateUsuarioAsync("Ana");
        var grupoId = await _host.CreateGrupoAsync(ana);
        var bia = await _host.AddMembroAsync(grupoId, nome: "Bia");
        var caio = await _host.AddMembroAsync(grupoId, nome: "Caio");
        await TreinosAsync(grupoId, ana.Id, diasAtras: [1, 2, 3, 4]);
        await TreinosAsync(grupoId, bia.Id, diasAtras: [1, 2]);
        // Caio já treinou hoje (o pendente vale).
        await TreinosAsync(grupoId, caio.Id, diasAtras: [1, 2, 3]);
        await TreinosAsync(grupoId, caio.Id, diasAtras: [0], situacao: "AguardandoFeedback");

        Assert.Equal(1, await ProcessarAsync(TimeOnly.MinValue));
        Assert.Equal(0, await ProcessarAsync(TimeOnly.MinValue));

        var aviso = Assert.Single(await ListarAsync(ana), n => n.Tipo == AvisoSequencia.Tipo);
        Assert.Equal(4, aviso.Total);
        Assert.Null(aviso.Situacao);
        Assert.Equal(grupoId, aviso.GrupoId);
        Assert.DoesNotContain(await ListarAsync(bia), n => n.Tipo == AvisoSequencia.Tipo);
        Assert.DoesNotContain(await ListarAsync(caio), n => n.Tipo == AvisoSequencia.Tipo);
    }

    [Fact]
    public async Task AntesDaHora_NaoAvisa()
    {
        var ana = await _host.CreateUsuarioAsync("Ana");
        var grupoId = await _host.CreateGrupoAsync(ana);
        await TreinosAsync(grupoId, ana.Id, diasAtras: [1, 2, 3]);

        Assert.Equal(0, await ProcessarAsync(TimeOnly.MaxValue));
    }

    [Fact]
    public async Task ComDescansoGuardado_DizQueEleSegura()
    {
        var ana = await _host.CreateUsuarioAsync("Ana");
        var grupoId = await _host.CreateGrupoAsync(ana);
        await TreinosAsync(grupoId, ana.Id, diasAtras: [1, 2, 3]);
        await _host.ExecuteAsync($"""
            INSERT INTO descansos (usuario_id, origem, preco) VALUES ('{ana.Id}', 'Compra', 60)
            """);

        Assert.Equal(1, await ProcessarAsync(TimeOnly.MinValue));

        var aviso = Assert.Single(await ListarAsync(ana), n => n.Tipo == AvisoSequencia.Tipo);
        Assert.Equal("Descanso", aviso.Situacao);
        Assert.Equal(3, aviso.Total);
    }

    private Task<int> ProcessarAsync(TimeOnly aPartirDe) => AvisoSequencia.ProcessarAsync(
        _host.Services.GetRequiredService<NpgsqlDataSource>(), aPartirDe, Token);

    private Task TreinosAsync(Guid grupoId, Guid usuarioId, int[] diasAtras, string situacao = "Verificada") =>
        _host.ExecuteAsync($"""
            INSERT INTO atividades (
                grupo_id, usuario_id, tipo, duracao_segundos, started_at, tipo_comprovacao,
                situacao_verificacao, verified_at)
            SELECT '{grupoId}', '{usuarioId}', 'Outro', 1800,
                (({HojeNoGrupo} - d) + time '00:05') AT TIME ZONE 'America/Sao_Paulo', 'RegistroManual',
                '{situacao}', CASE WHEN '{situacao}' = 'Verificada' THEN now() END
            FROM unnest(ARRAY[{string.Join(", ", diasAtras)}]) AS d
            """);

    private static async Task<IReadOnlyList<NotificacaoResponse>> ListarAsync(TestUsuario usuario) =>
        (await usuario.Client.GetFromJsonAsync(
            "/api/notificacoes",
            AppJsonContext.Default.NotificacoesResponse,
            Token))!.Notificacoes;
}
