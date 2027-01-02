using System.Net;
using System.Net.Http.Json;
using Wrexercise.Features.Atividades;
using Wrexercise.Features.Atividades.Contracts;
using Wrexercise.Features.Grupos.Contracts;
using Wrexercise.Features.Jogo;
using Wrexercise.Features.Usuarios;
using Wrexercise.Infrastructure.Json;

namespace Wrexercise.IntegrationTests.Features.Usuarios;

public sealed class UsuariosRoutesTests : IAsyncLifetime
{
    private const string HojeNoGrupo = "(now() AT TIME ZONE 'America/Sao_Paulo')::date";
    private const string SegundaDaSemana = $"date_trunc('week', {HojeNoGrupo})::date";

    private ApiTestHost _host = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _host = await ApiTestHost.CreateAsync();

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task PerfilMembro_SoComDadosDoGrupo_SemEmailNemConquistas()
    {
        var ana = await _host.CreateUsuarioAsync("Ana");
        var grupoId = await _host.CreateGrupoAsync(ana);
        var outroGrupoId = await _host.CreateGrupoAsync(ana);
        var bia = await _host.AddMembroAsync(grupoId, PapelMembro.Administrador, "Bia");
        await CriarAtividadeSoloAsync(ana, outroGrupoId);
        await CriarAtividadeAsync(ana, grupoId);
        await _host.ExecuteAsync("UPDATE atividades SET situacao_verificacao = 'Verificada', verified_at = now()");

        var response = await bia.Client.GetAsync($"/api/grupos/{grupoId}/membros/{ana.Id}/perfil", Token);

        response.EnsureSuccessStatusCode();
        var raw = await response.Content.ReadAsStringAsync(Token);
        Assert.DoesNotContain("@", raw, StringComparison.Ordinal);
        Assert.DoesNotContain("conquistas", raw, StringComparison.OrdinalIgnoreCase);
        var perfil = await response.Content.ReadFromJsonAsync(AppJsonContext.Default.PerfilMembroResponse, Token);
        Assert.Equal("Ana", perfil!.NomeExibicao);
        Assert.Equal(PapelMembro.Proprietario, perfil.Papel);
        Assert.Equal(1, perfil.TotalTreinos);
        Assert.Equal(3600, perfil.TotalSegundos);
        Assert.Null(perfil.Desafio);
    }

    [Fact]
    public async Task PerfilMembro_Calendario_SoComTreinosDoGrupo()
    {
        var ana = await _host.CreateUsuarioAsync("Ana");
        var grupoId = await _host.CreateGrupoAsync(ana);
        var outroGrupoId = await _host.CreateGrupoAsync(ana);
        var bia = await _host.AddMembroAsync(grupoId, nome: "Bia");
        await CriarAtividadeSoloAsync(ana, outroGrupoId);
        await CriarAtividadeAsync(ana, grupoId);
        // Ontem, só no outro grupo; hoje, neste grupo, esperando a avaliação.
        await _host.ExecuteAsync($"""
            UPDATE atividades
            SET started_at = (({HojeNoGrupo} - 1) + time '12:00') AT TIME ZONE 'America/Sao_Paulo'
            WHERE grupo_id = '{outroGrupoId}'
            """);
        await _host.ExecuteAsync($"UPDATE atividades SET started_at = now() WHERE grupo_id = '{grupoId}'");

        var calendario = (await GetPerfilAsync(bia, grupoId, ana.Id)).Calendario;

        var hoje = Assert.Single(calendario.Dias);
        Assert.Equal((calendario.Hoje, false), (hoje.Data, hoje.Verificado));
        Assert.Equal(1, calendario.DiasSeguidos);
        Assert.Equal(2, (await GetMeuPerfilAsync(ana)).Calendario.DiasSeguidos);
    }

    [Fact]
    public async Task PerfilMembro_ForaDoGrupo_NaoEncontrado()
    {
        var ana = await _host.CreateUsuarioAsync("Ana");
        var grupoId = await _host.CreateGrupoAsync(ana);
        var estranha = await _host.CreateUsuarioAsync("Estranha");
        var removida = await _host.AddMembroAsync(grupoId, nome: "Removida");
        await ana.Client.DeleteAsync($"/api/grupos/{grupoId}/membros/{removida.Id}", Token);

        await ApiTestHost.AssertProblemAsync(
            await estranha.Client.GetAsync($"/api/grupos/{grupoId}/membros/{ana.Id}/perfil", Token),
            HttpStatusCode.NotFound,
            "GRUPO_NAO_ENCONTRADO");
        await ApiTestHost.AssertProblemAsync(
            await ana.Client.GetAsync($"/api/grupos/{grupoId}/membros/{estranha.Id}/perfil", Token),
            HttpStatusCode.NotFound,
            "MEMBRO_NAO_ENCONTRADO");
        await ApiTestHost.AssertProblemAsync(
            await ana.Client.GetAsync($"/api/grupos/{grupoId}/membros/{removida.Id}/perfil", Token),
            HttpStatusCode.NotFound,
            "MEMBRO_NAO_ENCONTRADO");
    }

    [Fact]
    public async Task PerfilMembro_MostraODesafioAtual_NaoOAgendado_ComSemanasDoMembro()
    {
        var ana = await _host.CreateUsuarioAsync("Ana");
        var grupoId = await _host.CreateGrupoAsync(ana);
        var bia = await _host.AddMembroAsync(grupoId, nome: "Bia");
        await _host.ExecuteAsync($"""
            INSERT INTO desafios (
                grupo_id, criador_id, nome, data_inicio, data_fim, duracao_minima_segundos, sessoes_por_semana)
            VALUES
                ('{grupoId}', '{ana.Id}', 'Atual', {SegundaDaSemana} - 7, {SegundaDaSemana} + 13, 3600, 1),
                ('{grupoId}', '{ana.Id}', 'Próximo', {SegundaDaSemana} + 14, {SegundaDaSemana} + 20, 3600, 1)
            """);
        await _host.ExecuteAsync(
            $"UPDATE membros_grupo SET joined_at = now() - interval '60 days' WHERE usuario_id = '{ana.Id}'");
        await _host.ExecuteAsync($"""
            UPDATE membros_grupo
            SET joined_at = (({SegundaDaSemana} - 6)::timestamp AT TIME ZONE 'America/Sao_Paulo')
            WHERE usuario_id = '{bia.Id}'
            """);
        await CriarAtividadeAsync(ana, grupoId);
        await _host.ExecuteAsync("UPDATE atividades SET situacao_verificacao = 'Verificada', verified_at = now()");

        var doAna = await GetPerfilAsync(bia, grupoId, ana.Id);
        Assert.Equal("Atual", doAna.Desafio!.Nome);
        Assert.True(doAna.Desafio.EmAndamento);
        Assert.Equal(1, doAna.Desafio.SessoesVerificadas);
        Assert.Equal(1, doAna.Desafio.SemanasCumpridas);
        Assert.Equal(2, doAna.Desafio.SemanasDisputadas);
        Assert.Equal(1, doAna.Desafio.SequenciaSemanas);

        // Bia entrou no domingo da semana passada: só a semana atual conta para ela.
        var daBia = await GetPerfilAsync(ana, grupoId, bia.Id);
        Assert.Equal(1, daBia.Desafio!.SemanasDisputadas);
    }

    [Fact]
    public async Task MeuPerfil_SomaOsGrupos_ECalculaConquistas()
    {
        var ana = await _host.CreateUsuarioAsync("Ana");
        var grupoUm = await _host.CreateGrupoAsync(ana);
        var grupoDois = await _host.CreateGrupoAsync(ana);
        for (var i = 0; i < 6; i++)
        {
            await CriarAtividadeSoloAsync(ana, grupoUm);
            await CriarAtividadeSoloAsync(ana, grupoDois);
        }

        var perfil = await ana.Client.GetFromJsonAsync(
            "/api/usuarios/eu/perfil",
            AppJsonContext.Default.MeuPerfilResponse,
            Token);

        Assert.Equal(12, perfil!.TotalTreinos);
        Assert.Equal(12 * 3600, perfil.TotalSegundos);
        // Doze treinos no mesmo dia, em dois grupos: um dia só no calendário.
        var hoje = Assert.Single(perfil.Calendario.Dias);
        Assert.Equal((perfil.Calendario.Hoje, true), (hoje.Data, hoje.Verificado));
        Assert.Equal(1, perfil.Calendario.DiasSeguidos);

        // As medalhas contam dias com treino em cada grupo: hoje, nos dois grupos, são 2. A medalha de bronze
        // aparece bloqueada, com o progresso; a de prata e a de ouro ainda não aparecem.
        var bronze = Assert.Single(perfil.Conquistas, c => c.Codigo == "Treinos10");
        Assert.False(bronze.Liberada);
        Assert.Equal((2, 10), (bronze.Atual, bronze.Alvo));
        Assert.DoesNotContain(perfil.Conquistas, c => c.Codigo is "Treinos50" or "Treinos100");

        // Antes da meta diária, cada atividade contava um.
        await _host.ExecuteAsync($"""
            UPDATE atividades SET started_at = timestamptz '2026-11-02 12:00-03'
            WHERE usuario_id = '{ana.Id}'
            """);
        perfil = await ana.Client.GetFromJsonAsync(
            "/api/usuarios/eu/perfil",
            AppJsonContext.Default.MeuPerfilResponse,
            Token);
        Assert.Contains(perfil!.Conquistas, c => c.Codigo == "Treinos10" && c.Liberada);
        Assert.Contains(perfil.Conquistas, c => c.Codigo == "Treinos50" && !c.Liberada && c.Atual == 12);
    }

    [Fact]
    public async Task MeuPerfil_SemTreinos_MostraAsProximasConquistasBloqueadas()
    {
        var ana = await _host.CreateUsuarioAsync("Ana");

        var perfil = await ana.Client.GetFromJsonAsync(
            "/api/usuarios/eu/perfil",
            AppJsonContext.Default.MeuPerfilResponse,
            Token);

        Assert.NotEmpty(perfil!.Conquistas);
        Assert.All(perfil.Conquistas, c => Assert.False(c.Liberada));
        Assert.All(perfil.Conquistas, c => Assert.Equal(0, c.Atual));
        Assert.Contains(perfil.Conquistas, c => c.Codigo == "Sequencia4");
        Assert.DoesNotContain(perfil.Conquistas, c => c.Codigo is "Sequencia8" or "Sequencia12");
    }

    [Theory]
    [InlineData("Pacific/Kiritimati")] // UTC+14
    [InlineData("Pacific/Pago_Pago")] // UTC−11
    public async Task MeuPerfil_CalendarioComecaNaSegunda_NoFusoDoGrupo(string fusoHorario)
    {
        var ana = await _host.CreateUsuarioAsync("Ana");
        var grupoId = await _host.CreateGrupoAsync(ana);
        await _host.ExecuteAsync($"UPDATE grupos SET fuso_horario = '{fusoHorario}' WHERE id = '{grupoId}'");
        var hojeNoFuso = await _host.ScalarAsync<DateTime>(
            $"SELECT (now() AT TIME ZONE '{fusoHorario}')::date::timestamp");
        var segundaNoFuso = await _host.ScalarAsync<DateTime>(
            $"SELECT date_trunc('week', (now() AT TIME ZONE '{fusoHorario}')::date)::date::timestamp");

        var perfil = await ana.Client.GetFromJsonAsync(
            "/api/usuarios/eu/perfil",
            AppJsonContext.Default.MeuPerfilResponse,
            Token);

        Assert.Equal(DateOnly.FromDateTime(hojeNoFuso), perfil!.Calendario.Hoje);
        Assert.Equal(DayOfWeek.Monday, perfil.Calendario.Inicio.DayOfWeek);
        Assert.Equal(DateOnly.FromDateTime(segundaNoFuso).AddDays(-28), perfil.Calendario.Inicio);
        Assert.Empty(perfil.Calendario.Dias);
        Assert.Equal(0, perfil.Calendario.DiasSeguidos);
    }

    [Fact]
    public async Task MeuPerfil_DiasSeguidos_ContamPendentesEPassamDaGrade()
    {
        var ana = await _host.CreateUsuarioAsync("Ana");
        var grupoId = await _host.CreateGrupoAsync(ana);
        // Hoje sem treino; um treino ao meio-dia em cada um dos 36 dias antes. A grade tem no máximo
        // 35 dias até hoje, então a sequência passa dela.
        const int DiasNaSequencia = 36;
        for (var diasAtras = 1; diasAtras <= DiasNaSequencia; diasAtras++)
        {
            await CriarAtividadeSoloAsync(ana, grupoId);
            await _host.ExecuteAsync($"""
                UPDATE atividades
                SET started_at = (({HojeNoGrupo} - {diasAtras}) + time '12:00') AT TIME ZONE 'America/Sao_Paulo'
                WHERE id = (SELECT id FROM atividades WHERE started_at > now() - interval '1 hour' LIMIT 1)
                """);
        }

        // Ontem só tem treino pendente: conta, mas não vem verificado.
        await _host.ExecuteAsync($"""
            UPDATE atividades SET situacao_verificacao = 'AguardandoFeedback'
            WHERE usuario_id = '{ana.Id}'
                AND (started_at AT TIME ZONE 'America/Sao_Paulo')::date = {HojeNoGrupo} - 1
            """);

        var calendario = (await GetMeuPerfilAsync(ana)).Calendario;

        Assert.Equal(DiasNaSequencia, calendario.DiasSeguidos);
        Assert.Equal(calendario.Hoje.DayNumber - calendario.Inicio.DayNumber, calendario.Dias.Count);
        Assert.Equal(calendario.Inicio, calendario.Dias[0].Data);
        Assert.True(calendario.Dias[0].Verificado);
        Assert.Equal((calendario.Hoje.AddDays(-1), false), (calendario.Dias[^1].Data, calendario.Dias[^1].Verificado));

        // Uma rejeição há 3 dias quebra a sequência: sobram ontem e anteontem.
        await _host.ExecuteAsync($"""
            UPDATE atividades SET situacao_verificacao = 'Rejeitada'
            WHERE usuario_id = '{ana.Id}'
                AND (started_at AT TIME ZONE 'America/Sao_Paulo')::date = {HojeNoGrupo} - 3
            """);

        Assert.Equal(2, (await GetMeuPerfilAsync(ana)).Calendario.DiasSeguidos);
    }

    [Fact]
    public async Task MeuPerfil_Descanso_LigaASequencia_ERendeMarcos()
    {
        var ana = await _host.CreateUsuarioAsync("Ana");
        var grupoId = await _host.CreateGrupoAsync(ana);
        // Treinos verificados de 9 a 1 dia atrás, menos há 5 dias. Hoje sem treino.
        foreach (var diasAtras in new[] { 9, 8, 7, 6, 4, 3, 2, 1 })
        {
            await CriarAtividadeSoloAsync(ana, grupoId);
            await _host.ExecuteAsync($"""
                UPDATE atividades
                SET started_at = (({HojeNoGrupo} - {diasAtras}) + time '12:00') AT TIME ZONE 'America/Sao_Paulo'
                WHERE id = (SELECT id FROM atividades WHERE started_at > now() - interval '1 hour' LIMIT 1)
                """);
        }

        Assert.Equal(4, (await GetMeuPerfilAsync(ana)).Calendario.DiasSeguidos);

        // ADR 0104: um Descanso obtido antes cobre o dia sem treino.
        await _host.ExecuteAsync($"""
            INSERT INTO descansos (usuario_id, origem, preco, created_at)
            VALUES ('{ana.Id}', 'Compra', 60, now() - interval '20 days')
            """);

        var perfil = await GetMeuPerfilAsync(ana);

        Assert.Equal(8, perfil.Calendario.DiasSeguidos);
        Assert.Equal(perfil.Calendario.Hoje.AddDays(-5), Assert.Single(perfil.Calendario.Descansos));
        Assert.Contains(perfil.Conquistas, c => c.Codigo == "DiasSeguidos7" && c.Liberada);

        // A página do membro usa os mesmos Descansos, para qualquer pessoa do grupo.
        var bia = await _host.AddMembroAsync(grupoId, nome: "Bia");
        var doGrupo = (await GetPerfilAsync(bia, grupoId, ana.Id)).Calendario;
        Assert.Equal(8, doGrupo.DiasSeguidos);
        Assert.Equal(perfil.Calendario.Descansos, doGrupo.Descansos);

        var energia = (await ana.Client.GetFromJsonAsync(
            "/api/jogo/energia", AppJsonContext.Default.EnergiaResponse, Token))!;
        Assert.Equal(15, energia.Detalhamento.DiasSeguidos);
    }

    private static async Task<MeuPerfilResponse> GetMeuPerfilAsync(TestUsuario usuario) =>
        (await usuario.Client.GetFromJsonAsync(
            "/api/usuarios/eu/perfil",
            AppJsonContext.Default.MeuPerfilResponse,
            Token))!;

    [Fact]
    public async Task MeuPerfil_SemTreinoHoje_SequenciaQuebradaAnteontem_EZero()
    {
        var ana = await _host.CreateUsuarioAsync("Ana");
        var grupoId = await _host.CreateGrupoAsync(ana);
        await CriarAtividadeSoloAsync(ana, grupoId);
        await _host.ExecuteAsync($"""
            UPDATE atividades
            SET started_at = (({HojeNoGrupo} - 2) + time '12:00') AT TIME ZONE 'America/Sao_Paulo'
            WHERE usuario_id = '{ana.Id}'
            """);

        var calendario = (await GetMeuPerfilAsync(ana)).Calendario;

        Assert.Equal(0, calendario.DiasSeguidos);
        Assert.Equal(calendario.Hoje.AddDays(-2), Assert.Single(calendario.Dias).Data);
    }

    [Fact]
    public async Task MeuPerfil_MelhorSequenciaUsaUmUnicoDesafio()
    {
        var ana = await _host.CreateUsuarioAsync("Ana");
        var grupoId = await _host.CreateGrupoAsync(ana);
        await _host.ExecuteAsync($"""
            INSERT INTO desafios (
                grupo_id, criador_id, nome, data_inicio, data_fim, duracao_minima_segundos, sessoes_por_semana)
            VALUES ('{grupoId}', '{ana.Id}', 'Longo', {SegundaDaSemana} - 28, {SegundaDaSemana} + 6, 3600, 1)
            """);
        await _host.ExecuteAsync(
            $"UPDATE membros_grupo SET joined_at = now() - interval '90 days' WHERE usuario_id = '{ana.Id}'");
        foreach (var semanasAtras in new[] { 4, 3, 1 })
        {
            await CriarAtividadeSoloAsync(ana, grupoId);
            await _host.ExecuteAsync($"""
                UPDATE atividades SET started_at = now() - interval '{semanasAtras} weeks'
                WHERE id = (SELECT id FROM atividades WHERE started_at > now() - interval '1 day' LIMIT 1)
                """);
        }

        var perfil = await ana.Client.GetFromJsonAsync(
            "/api/usuarios/eu/perfil",
            AppJsonContext.Default.MeuPerfilResponse,
            Token);

        Assert.Equal(2, perfil!.MelhorSequencia);
    }

    [Fact]
    public async Task ListarAtividades_FiltraPorAutor()
    {
        var ana = await _host.CreateUsuarioAsync("Ana");
        var grupoId = await _host.CreateGrupoAsync(ana);
        var bia = await _host.AddMembroAsync(grupoId, nome: "Bia");
        await CriarAtividadeAsync(ana, grupoId);
        await CriarAtividadeAsync(bia, grupoId);

        var lista = await ana.Client.GetFromJsonAsync(
            $"/api/grupos/{grupoId}/atividades?autorId={bia.Id}",
            AppJsonContext.Default.AtividadesPaginadasResponse,
            Token);

        Assert.Equal("Bia", Assert.Single(lista!.Atividades).NomeExibicao);
    }

    private static async Task<PerfilMembroResponse> GetPerfilAsync(TestUsuario leitor, Guid grupoId, Guid usuarioId) =>
        (await leitor.Client.GetFromJsonAsync(
            $"/api/grupos/{grupoId}/membros/{usuarioId}/perfil",
            AppJsonContext.Default.PerfilMembroResponse,
            Token))!;

    private static async Task CriarAtividadeAsync(TestUsuario usuario, Guid grupoId)
    {
        await ApiTestHost.AvaliarFilaAsync(usuario, grupoId);
        var response = await usuario.Client.PostAsJsonAsync(
            $"/api/grupos/{grupoId}/atividades",
            new CriarAtividadeRequest(
                TipoAtividade.Corrida,
                3600,
                DateTimeOffset.UtcNow.AddMinutes(-30),
                null,
                TipoComprovacao.RegistroManual),
            AppJsonContext.Default.CriarAtividadeRequest,
            Token);
        response.EnsureSuccessStatusCode();
    }

    // Em um grupo sem outros membros, a atividade manual já nasce verificada.
    private static Task CriarAtividadeSoloAsync(TestUsuario usuario, Guid grupoId) =>
        CriarAtividadeAsync(usuario, grupoId);
}
