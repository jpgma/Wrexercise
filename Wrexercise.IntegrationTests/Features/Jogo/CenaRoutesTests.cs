using System.Net;
using System.Net.Http.Json;
using Wrexercise.Features.Atividades;
using Wrexercise.Features.Atividades.Contracts;
using Wrexercise.Features.Jogo;
using Wrexercise.Infrastructure.Json;

namespace Wrexercise.IntegrationTests.Features.Jogo;

public sealed class CenaRoutesTests : IAsyncLifetime
{
    private const string HojeNoGrupo = "(now() AT TIME ZONE 'America/Sao_Paulo')::date";
    private const string SegundaDaSemana = $"date_trunc('week', {HojeNoGrupo})::date";

    private ApiTestHost _host = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _host = await ApiTestHost.CreateAsync();

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task Cena_Retorna404ParaQuemNaoEMembro()
    {
        var ana = await _host.CreateUsuarioAsync();
        var cara = await _host.CreateUsuarioAsync();
        var grupoId = await _host.CreateGrupoAsync(ana);

        await ApiTestHost.AssertProblemAsync(
            await cara.Client.GetAsync($"/api/grupos/{grupoId}/cena", Token),
            HttpStatusCode.NotFound,
            "GRUPO_NAO_ENCONTRADO");
    }

    [Fact]
    public async Task Cena_Retorna401ParaAnonimo()
    {
        var ana = await _host.CreateUsuarioAsync();
        var grupoId = await _host.CreateGrupoAsync(ana);

        var response = await _host.CreateAnonimo().GetAsync($"/api/grupos/{grupoId}/cena", Token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task SemDesafio_TodosFicamParados()
    {
        var ana = await _host.CreateUsuarioAsync("Ana");
        var grupoId = await _host.CreateGrupoAsync(ana);
        await _host.AddMembroAsync(grupoId, nome: "Bia");

        var cena = await GetCenaAsync(ana, grupoId);

        Assert.Equal(2, cena.Membros.Count);
        Assert.All(cena.Membros, m => Assert.Equal(PoseAvatar.Parado, m.Pose));
    }

    [Fact]
    public async Task Cena_TrazOsDiasSeguidosDeCadaMembro()
    {
        var ana = await _host.CreateUsuarioAsync("Ana");
        var grupoId = await _host.CreateGrupoAsync(ana);
        var bia = await _host.AddMembroAsync(grupoId, nome: "Bia");
        // ADR 0104: só o número, de todos os grupos; aqui, 4 dias da Bia até ontem.
        await _host.ExecuteAsync($"""
            INSERT INTO atividades (
                grupo_id, usuario_id, tipo, duracao_segundos, started_at, tipo_comprovacao,
                situacao_verificacao, verified_at)
            SELECT '{grupoId}', '{bia.Id}', 'Outro', 1800,
                (({HojeNoGrupo} - d) + time '12:00') AT TIME ZONE 'America/Sao_Paulo', 'RegistroManual',
                'Verificada', now()
            FROM generate_series(1, 4) AS d
            """);

        var cena = await GetCenaAsync(ana, grupoId);

        Assert.Equal(4, cena.Membros.Single(m => m.NomeExibicao == "Bia").DiasSeguidos);
        Assert.Equal(0, cena.Membros.Single(m => m.NomeExibicao == "Ana").DiasSeguidos);
    }

    [Fact]
    public async Task AtividadeAguardandoFeedback_DeixaOMembroTreinando()
    {
        var ana = await _host.CreateUsuarioAsync("Ana");
        var grupoId = await _host.CreateGrupoAsync(ana);
        await _host.AddMembroAsync(grupoId, nome: "Bia");
        await PostAtividadeAsync(ana, grupoId);
        await DefinirSituacaoAsync(ana, "AguardandoFeedback");

        var cena = await GetCenaAsync(ana, grupoId);

        Assert.Equal(PoseAvatar.Treinando, PoseDe(cena, "Ana"));
        Assert.Equal(PoseAvatar.Parado, PoseDe(cena, "Bia"));
    }

    [Fact]
    public async Task MetaCumprida_DeixaOMembroComemorando()
    {
        var ana = await _host.CreateUsuarioAsync("Ana");
        var grupoId = await _host.CreateGrupoAsync(ana);
        await IniciarDesafioAsync(ana, grupoId, sessoesPorSemana: 1);
        await PostAtividadeAsync(ana, grupoId);
        await DefinirSituacaoAsync(ana, "Verificada");

        var cena = await GetCenaAsync(ana, grupoId);

        Assert.Equal(PoseAvatar.Comemorando, PoseDe(cena, "Ana"));
    }

    [Fact]
    public async Task AtividadePendenteComMetaCumprida_DeixaOMembroTreinando()
    {
        var ana = await _host.CreateUsuarioAsync("Ana");
        var grupoId = await _host.CreateGrupoAsync(ana);
        await IniciarDesafioAsync(ana, grupoId, sessoesPorSemana: 1);
        await PostAtividadeAsync(ana, grupoId);
        await PostAtividadeAsync(ana, grupoId);
        // Uma atividade verificada cumpre a meta; a outra segue em revisão.
        await _host.ExecuteAsync($"""
            UPDATE atividades SET situacao_verificacao = 'Verificada', verified_at = now()
            WHERE usuario_id = '{ana.Id}'
            """);
        await _host.ExecuteAsync($"""
            UPDATE atividades SET situacao_verificacao = 'EmRevisao'
            WHERE id = (SELECT id FROM atividades WHERE usuario_id = '{ana.Id}' ORDER BY id DESC LIMIT 1)
            """);

        var cena = await GetCenaAsync(ana, grupoId);

        Assert.Equal(PoseAvatar.Treinando, PoseDe(cena, "Ana"));
    }

    [Fact]
    public async Task MembroRemovido_NaoApareceNaCena()
    {
        var ana = await _host.CreateUsuarioAsync("Ana");
        var grupoId = await _host.CreateGrupoAsync(ana);
        var bia = await _host.AddMembroAsync(grupoId, nome: "Bia");
        await _host.ExecuteAsync($"""
            UPDATE membros_grupo SET removed_at = now()
            WHERE grupo_id = '{grupoId}' AND usuario_id = '{bia.Id}'
            """);

        var cena = await GetCenaAsync(ana, grupoId);

        Assert.Equal(["Ana"], cena.Membros.Select(m => m.NomeExibicao));
    }

    [Fact]
    public async Task AtividadePendenteEmOutroGrupo_NaoConta()
    {
        var ana = await _host.CreateUsuarioAsync("Ana");
        var grupoA = await _host.CreateGrupoAsync(ana);
        var grupoB = await _host.CreateGrupoAsync(ana);
        await PostAtividadeAsync(ana, grupoB);
        await DefinirSituacaoAsync(ana, "AguardandoFeedback");

        var cena = await GetCenaAsync(ana, grupoA);

        Assert.Equal(PoseAvatar.Parado, PoseDe(cena, "Ana"));
    }

    [Fact]
    public async Task SemAtividadeHa48Horas_OMembroDormeDesdeQueEntrou()
    {
        var ana = await _host.CreateUsuarioAsync("Ana");
        var grupoId = await _host.CreateGrupoAsync(ana);
        var bia = await _host.AddMembroAsync(grupoId, nome: "Bia");
        await _host.ExecuteAsync($"""
            UPDATE membros_grupo SET joined_at = now() - interval '3 days'
            WHERE grupo_id = '{grupoId}' AND usuario_id = '{bia.Id}'
            """);

        var cena = await GetCenaAsync(ana, grupoId);

        // Ana acabou de entrar: ainda não dorme.
        var membroAna = Assert.Single(cena.Membros, m => m.NomeExibicao == "Ana");
        Assert.Equal(PoseAvatar.Parado, membroAna.Pose);
        Assert.Null(membroAna.DormindoDesde);
        var membroBia = Assert.Single(cena.Membros, m => m.NomeExibicao == "Bia");
        Assert.Equal(PoseAvatar.Dormindo, membroBia.Pose);
        Assert.InRange(
            membroBia.DormindoDesde!.Value,
            DateTimeOffset.UtcNow.AddDays(-3).AddMinutes(-5),
            DateTimeOffset.UtcNow.AddDays(-3).AddMinutes(5));
    }

    [Fact]
    public async Task AtividadeRecente_MantemOMembroAcordado()
    {
        var ana = await _host.CreateUsuarioAsync("Ana");
        var grupoId = await _host.CreateGrupoAsync(ana);
        await _host.AddMembroAsync(grupoId, nome: "Bia");
        await EntrarHa3DiasAsync(grupoId);
        await PostAtividadeAsync(ana, grupoId);
        await DefinirSituacaoAsync(ana, "Verificada");

        var cena = await GetCenaAsync(ana, grupoId);

        Assert.Equal(PoseAvatar.Parado, PoseDe(cena, "Ana"));
        Assert.Equal(PoseAvatar.Dormindo, PoseDe(cena, "Bia"));
    }

    [Fact]
    public async Task AtividadeHa50Horas_ODormirComecaNela()
    {
        var ana = await _host.CreateUsuarioAsync("Ana");
        var grupoId = await _host.CreateGrupoAsync(ana);
        await EntrarHa3DiasAsync(grupoId);
        await PostAtividadeAsync(ana, grupoId);
        await DefinirSituacaoAsync(ana, "Verificada");
        await _host.ExecuteAsync($"""
            UPDATE atividades SET started_at = now() - interval '50 hours' WHERE usuario_id = '{ana.Id}'
            """);

        var cena = await GetCenaAsync(ana, grupoId);

        var membro = Assert.Single(cena.Membros);
        Assert.Equal(PoseAvatar.Dormindo, membro.Pose);
        Assert.InRange(
            membro.DormindoDesde!.Value,
            DateTimeOffset.UtcNow.AddHours(-50).AddMinutes(-5),
            DateTimeOffset.UtcNow.AddHours(-50).AddMinutes(5));
    }

    [Theory]
    [InlineData("Rejeitada")]
    [InlineData("Anulada")]
    public async Task AtividadeRejeitadaOuAnulada_NaoAcorda(string situacao)
    {
        var ana = await _host.CreateUsuarioAsync("Ana");
        var grupoId = await _host.CreateGrupoAsync(ana);
        await EntrarHa3DiasAsync(grupoId);
        await PostAtividadeAsync(ana, grupoId);
        await DefinirSituacaoAsync(ana, situacao);

        var cena = await GetCenaAsync(ana, grupoId);

        Assert.Equal(PoseAvatar.Dormindo, PoseDe(cena, "Ana"));
    }

    [Fact]
    public async Task AtividadeEmOutroGrupo_NaoAcorda()
    {
        var ana = await _host.CreateUsuarioAsync("Ana");
        var grupoA = await _host.CreateGrupoAsync(ana);
        var grupoB = await _host.CreateGrupoAsync(ana);
        await EntrarHa3DiasAsync(grupoA);
        await PostAtividadeAsync(ana, grupoB);
        await DefinirSituacaoAsync(ana, "Verificada");

        var cena = await GetCenaAsync(ana, grupoA);

        Assert.Equal(PoseAvatar.Dormindo, PoseDe(cena, "Ana"));
    }

    private async Task EntrarHa3DiasAsync(Guid grupoId) =>
        await _host.ExecuteAsync($"""
            UPDATE membros_grupo SET joined_at = now() - interval '3 days' WHERE grupo_id = '{grupoId}'
            """);

    private static string PoseDe(CenaResponse cena, string nome) =>
        Assert.Single(cena.Membros, m => m.NomeExibicao == nome).Pose;

    private async Task DefinirSituacaoAsync(TestUsuario usuario, string situacao) =>
        await _host.ExecuteAsync($"""
            UPDATE atividades SET situacao_verificacao = '{situacao}', verified_at = now()
            WHERE usuario_id = '{usuario.Id}'
            """);

    private async Task IniciarDesafioAsync(TestUsuario ator, Guid grupoId, int sessoesPorSemana)
    {
        var inicio = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(2);
        while (inicio.DayOfWeek != DayOfWeek.Monday)
        {
            inicio = inicio.AddDays(1);
        }

        var response = await ator.Client.PostAsJsonAsync(
            $"/api/grupos/{grupoId}/desafios",
            new Wrexercise.Features.Desafios.CriarDesafioRequest(
                "Competição",
                null,
                inicio,
                inicio.AddDays(27),
                3600,
                sessoesPorSemana),
            AppJsonContext.Default.CriarDesafioRequest,
            Token);
        response.EnsureSuccessStatusCode();
        var desafio = await response.Content.ReadFromJsonAsync(
            AppJsonContext.Default.DesafioResponse,
            Token);

        await _host.ExecuteAsync($"""
            UPDATE desafios
            SET data_inicio = {SegundaDaSemana}, data_fim = {SegundaDaSemana} + 27
            WHERE id = '{desafio!.Id}'
            """);
        await _host.ExecuteAsync($"""
            UPDATE membros_grupo SET joined_at = now() - interval '60 days'
            WHERE grupo_id = '{grupoId}'
            """);
    }

    private async Task PostAtividadeAsync(TestUsuario usuario, Guid grupoId)
    {
        var response = await usuario.Client.PostAsJsonAsync(
            $"/api/grupos/{grupoId}/atividades",
            new CriarAtividadeRequest(
                TipoAtividade.Corrida,
                3600,
                DateTimeOffset.UtcNow.AddMinutes(-30),
                "Treino",
                TipoComprovacao.RegistroManual),
            AppJsonContext.Default.CriarAtividadeRequest,
            Token);
        response.EnsureSuccessStatusCode();
    }

    private static async Task<CenaResponse> GetCenaAsync(TestUsuario leitor, Guid grupoId) =>
        (await leitor.Client.GetFromJsonAsync(
            $"/api/grupos/{grupoId}/cena",
            AppJsonContext.Default.CenaResponse,
            Token))!;
}
