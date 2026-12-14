using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Wrexercise.Features.Atividades;
using Wrexercise.Features.Atividades.Contracts;
using Wrexercise.Features.Jogo;
using Wrexercise.Infrastructure.Json;

namespace Wrexercise.IntegrationTests.Features.Jogo;

/// <summary>O IMITA EU!: a pose do anfitrião, a foto de quem imita, "A pose vale?" e a melhor pose (decisão 0094).</summary>
public sealed class ImitaEuRoutesTests : IAsyncLifetime
{
    private static readonly byte[] Jpeg =
    [
        0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01,
        0x01, 0x00, 0x00, 0x01, 0x00, 0x01, 0x00, 0x00, 0xFF, 0xD9,
    ];

    /// <summary>Cada foto com bytes diferentes: a mesma foto em dois treinos é recusada (EVIDENCIA_DUPLICADA).</summary>
    private static byte[] JpegUnico() => [.. Jpeg, .. Guid.NewGuid().ToByteArray()];

    private ApiTestHost _host = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _host = await ApiTestHost.CreateAsync();

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task Convocar_CustaCentoEVinteEExigeAFotoDaCamera()
    {
        var (ana, bia, grupoId) = await CriarGrupoAsync();
        var antes = (await JogoTestes.GetLojaAsync(ana)).Saldo;
        var carta = await JogoTestes.ComprarAsync(ana, CodigoCarta.ImitaEu);
        Assert.Equal(antes - 120, (await JogoTestes.GetLojaAsync(ana)).Saldo);

        var previa = (await ana.Client.GetFromJsonAsync(
            $"/api/grupos/{grupoId}/convocacoes/previa?cartaId={carta.Id}",
            AppJsonContext.Default.PreviaConvocacaoResponse,
            Token))!;
        Assert.Empty(previa.Tipos);
        Assert.Equal(120, previa.DevolucaoPorPessoa);

        // A rota do TODO MUNDO não joga o IMITA EU!, e a referência precisa vir da câmera do app.
        await ApiTestHost.AssertProblemAsync(
            await ana.Client.PostAsJsonAsync(
                $"/api/grupos/{grupoId}/convocacoes",
                new ConvocarRequest(carta.Id, TipoAtividade.Corrida),
                AppJsonContext.Default.ConvocarRequest,
                Token),
            HttpStatusCode.BadRequest,
            "CARTA_INVALIDA");
        await ApiTestHost.AssertProblemAsync(
            await PostConvocarAsync(ana, grupoId, carta.Id, origem: "Exif"),
            HttpStatusCode.BadRequest,
            "POSE_SEM_CAMERA");

        var convocacao = await ConvocarAsync(ana, grupoId, carta.Id);

        Assert.Equal(CodigoCarta.ImitaEu, convocacao.Codigo);
        Assert.Null(convocacao.TipoAtividade);
        Assert.Equal($"/api/grupos/{grupoId}/convocacoes/{convocacao.Id}/referencia", convocacao.ReferenciaUrl);
        Assert.Empty(convocacao.Poses!);
        Assert.Empty((await JogoTestes.GetLojaAsync(ana)).Mao);
        Assert.Equal(1, await _host.CountAsync(
            $"SELECT count(*) FROM notificacoes WHERE convocacao_id = '{convocacao.Id}' AND situacao = 'ImitaEu'"));

        // A referência é só do grupo.
        var referencia = await bia.Client.GetAsync(convocacao.ReferenciaUrl, Token);
        Assert.Equal(HttpStatusCode.OK, referencia.StatusCode);
        Assert.Equal("image/jpeg", referencia.Content.Headers.ContentType?.MediaType);
        var estranha = await _host.CreateUsuarioAsync("Estranha");
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await estranha.Client.GetAsync(convocacao.ReferenciaUrl, Token)).StatusCode);
    }

    [Fact]
    public async Task FotoDaPose_ValeSoDaCameraLogoDepoisDoTreino()
    {
        var (ana, bia, grupoId) = await CriarGrupoAsync();
        var convocacao = await ConvocarAsync(ana, grupoId, (await JogoTestes.ComprarAsync(ana, CodigoCarta.ImitaEu)).Id);

        // Foto da galeria não vale.
        var treino = await CriarTreinoAsync(bia, grupoId, DateTimeOffset.UtcNow.AddHours(-1));
        var galeria = await AnexarFotoAsync(bia, treino, camera: false);
        await ApiTestHost.AssertProblemAsync(
            await PostPoseAsync(bia, grupoId, convocacao.Id, galeria),
            HttpStatusCode.BadRequest,
            "POSE_SEM_CAMERA");

        // Treino que acabou há 2 horas e foi registrado há 1 hora: fora dos 30 minutos.
        var antigo = await CriarTreinoAsync(bia, grupoId, DateTimeOffset.UtcNow.AddHours(-3));
        await RegistradoHaAsync(antigo, TimeSpan.FromHours(1));
        await ApiTestHost.AssertProblemAsync(
            await PostPoseAsync(bia, grupoId, convocacao.Id, await AnexarFotoAsync(bia, antigo)),
            HttpStatusCode.Conflict,
            "POSE_FORA_DO_PRAZO");

        // O treino que acabou há 2 horas, mas foi registrado agora ("Já treinei"), ainda aceita a pose.
        var registradoAgora = await CriarTreinoAsync(bia, grupoId, DateTimeOffset.UtcNow.AddHours(-3));

        // A foto de outra pessoa não serve.
        await ApiTestHost.AssertProblemAsync(
            await PostPoseAsync(ana, grupoId, convocacao.Id, galeria),
            HttpStatusCode.NotFound,
            "EVIDENCIA_NAO_ENCONTRADA");

        // Da câmera, logo depois: vale, e quem não tinha respondido entra.
        var foto = await AnexarFotoAsync(bia, treino);
        var resposta = await PostPoseAsync(bia, grupoId, convocacao.Id, foto);
        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        var depois = (await resposta.Content.ReadFromJsonAsync(AppJsonContext.Default.ConvocacaoResponse, Token))!;
        Assert.Equal(SituacaoConvocacao.Participando, depois.MinhaSituacao);
        var pose = Assert.Single(depois.Poses!);
        Assert.Equal(AvaliacaoPose.Pendente, pose.Situacao);
        Assert.Equal(treino, pose.AtividadeId);

        // Uma pose por treino: a segunda só depois de uma recusa.
        await ApiTestHost.AssertProblemAsync(
            await PostPoseAsync(bia, grupoId, convocacao.Id, await AnexarFotoAsync(bia, treino)),
            HttpStatusCode.Conflict,
            "POSE_JA_ENVIADA");

        var tardia = await PostPoseAsync(bia, grupoId, convocacao.Id, await AnexarFotoAsync(bia, registradoAgora));
        Assert.True(tardia.StatusCode == HttpStatusCode.Created, await tardia.Content.ReadAsStringAsync(Token));
    }

    [Fact]
    public async Task DiaSemPose_FazFalharQuandoODiaAcaba()
    {
        var (ana, bia, grupoId) = await CriarGrupoAsync();
        var convocacao = await ConvocarAsync(ana, grupoId, (await JogoTestes.ComprarAsync(ana, CodigoCarta.ImitaEu)).Id);
        await ResponderAsync(bia, grupoId, convocacao.Id, SituacaoConvocacao.DecisaoAceita);
        // O aceite fica antes do registro, que o teste põe no passado: treino de antes do aceite não conta.
        await _host.ExecuteAsync($"""
            UPDATE participantes_convocacao SET decidida_em = now() - interval '2 hours'
            WHERE convocacao_id = '{convocacao.Id}' AND usuario_id = '{bia.Id}'
            """);

        // Bia registra um treino sem a pose: ele espera a pose por 30 minutos.
        var treino = await CriarTreinoAsync(bia, grupoId, DateTimeOffset.UtcNow.AddHours(-3));
        var aberto = await GetConvocacaoAsync(bia, grupoId, convocacao.Id);
        Assert.Equal(SituacaoConvocacao.Participando, aberto.MinhaSituacao);
        var semPose = Assert.Single(aberto.Treinos!, t => t.AtividadeId == treino);
        Assert.Equal(AvaliacaoPose.SemPose, semPose.Situacao);
        Assert.NotNull(semPose.PrazoEm);

        // Passados os 30 minutos (e a folga), a pose desse treino não veio. Enquanto o dia não acaba, outro
        // treino ainda pode trazê-la (o prazo é o fim do dia); o teste pode rodar perto da meia-noite.
        await RegistradoHaAsync(treino, TimeSpan.FromHours(1));
        var faltou = await GetConvocacaoAsync(bia, grupoId, convocacao.Id);
        var semChance = Assert.Single(faltou.Treinos!, t => t.AtividadeId == treino);
        Assert.Equal(AvaliacaoPose.PoseFaltou, semChance.Situacao);
        Assert.Equal(semChance.PrazoEm is null, faltou.MinhaSituacao == SituacaoConvocacao.Falhou);

        // O dia acaba sem pose: o IMITA EU! falha.
        await _host.ExecuteAsync($"""
            UPDATE convocacoes SET created_at = created_at - interval '2 days' WHERE id = '{convocacao.Id}';
            UPDATE participantes_convocacao SET decidida_em = decidida_em - interval '2 days'
                WHERE convocacao_id = '{convocacao.Id}';
            UPDATE atividades SET started_at = started_at - interval '1 day',
                submitted_at = submitted_at - interval '1 day' WHERE id = '{treino}';
            """);
        var falhou = await GetConvocacaoAsync(bia, grupoId, convocacao.Id);
        Assert.Equal(SituacaoConvocacao.Falhou, falhou.MinhaSituacao);
        var perdido = Assert.Single(falhou.Treinos!, t => t.AtividadeId == treino);
        Assert.Equal(AvaliacaoPose.PoseFaltou, perdido.Situacao);
        Assert.Null(perdido.PrazoEm);
        await ApiTestHost.AssertProblemAsync(
            await PostPoseAsync(bia, grupoId, convocacao.Id, await AnexarFotoAsync(bia, treino)),
            HttpStatusCode.Conflict,
            "POSE_FORA_DO_PRAZO");
    }

    [Fact]
    public async Task DoisTreinosNoDia_UmaPoseBasta()
    {
        var (ana, bia, grupoId) = await CriarGrupoAsync();
        var convocacao = await ConvocarAsync(ana, grupoId, (await JogoTestes.ComprarAsync(ana, CodigoCarta.ImitaEu)).Id);
        await ResponderAsync(bia, grupoId, convocacao.Id, SituacaoConvocacao.DecisaoAceita);
        Assert.Empty((await GetConvocacaoAsync(bia, grupoId, convocacao.Id)).DiasComPose!);
        // O aceite fica antes do registro, que o teste põe no passado.
        await _host.ExecuteAsync($"""
            UPDATE participantes_convocacao SET decidida_em = now() - interval '2 hours'
            WHERE convocacao_id = '{convocacao.Id}' AND usuario_id = '{bia.Id}'
            """);

        var comPose = await CriarTreinoAsync(bia, grupoId, DateTimeOffset.UtcNow.AddHours(-1));
        var enviada = await PostPoseAsync(bia, grupoId, convocacao.Id, await AnexarFotoAsync(bia, comPose));
        Assert.True(enviada.StatusCode == HttpStatusCode.Created, await enviada.Content.ReadAsStringAsync(Token));

        // Outro treino no mesmo dia (o mesmo início, para o teste não depender da hora): não precisa de pose.
        var semPose = await CriarTreinoAsync(bia, grupoId, DateTimeOffset.UtcNow.AddHours(-1));
        await _host.ExecuteAsync($"""
            UPDATE atividades SET started_at = (SELECT started_at FROM atividades WHERE id = '{comPose}')
            WHERE id = '{semPose}'
            """);
        await RegistradoHaAsync(semPose, TimeSpan.FromHours(1));

        var depois = await GetConvocacaoAsync(bia, grupoId, convocacao.Id);
        Assert.Equal(SituacaoConvocacao.Participando, depois.MinhaSituacao);
        Assert.Equal(AvaliacaoPose.DiaComPose, Assert.Single(depois.Treinos!, t => t.AtividadeId == semPose).Situacao);
        Assert.Equal(AvaliacaoPose.Pendente, Assert.Single(depois.Treinos!, t => t.AtividadeId == comPose).Situacao);
        Assert.Single(depois.DiasComPose!);
    }

    [Fact]
    public async Task Anfitriao_NoDiaEmQueConvocou_NaoPrecisaDeOutraPose()
    {
        var (ana, bia, grupoId) = await CriarGrupoAsync();
        var convocacao = await ConvocarAsync(ana, grupoId, (await JogoTestes.ComprarAsync(ana, CodigoCarta.ImitaEu)).Id);

        // O dia da criação já aparece com a pose para a anfitriã, antes de qualquer treino; para a Bia, não.
        Assert.Single((await GetConvocacaoAsync(ana, grupoId, convocacao.Id)).DiasComPose!);
        Assert.Empty((await GetConvocacaoAsync(bia, grupoId, convocacao.Id)).DiasComPose!);

        // Ana treina no dia em que convocou (a criação vai para o começo do dia do treino, para o teste não
        // depender da hora) e não manda a pose: a foto de referência vale.
        var treino = await CriarTreinoAsync(ana, grupoId, DateTimeOffset.UtcNow.AddHours(-1));
        await _host.ExecuteAsync($"""
            UPDATE convocacoes c
            SET created_at = date_trunc('day', a.started_at AT TIME ZONE g.fuso_horario) AT TIME ZONE g.fuso_horario
            FROM atividades a JOIN grupos g ON g.id = a.grupo_id
            WHERE c.id = '{convocacao.Id}' AND a.id = '{treino}'
            """);
        await RegistradoHaAsync(treino, TimeSpan.FromHours(1));
        var noDia = await GetConvocacaoAsync(ana, grupoId, convocacao.Id);
        Assert.Equal(SituacaoConvocacao.Participando, noDia.MinhaSituacao);
        Assert.Equal(AvaliacaoPose.DiaComPose, Assert.Single(noDia.Treinos!).Situacao);

        // Verificado o treino, ela cumpre no prazo, sem foto no álbum.
        await ApiTestHost.AvaliarFilaAsync(bia, grupoId);
        await _host.ExecuteAsync($"""
            UPDATE convocacoes SET created_at = created_at - interval '8 days', expira_em = expira_em - interval '8 days'
                WHERE id = '{convocacao.Id}';
            UPDATE participantes_convocacao SET decidida_em = decidida_em - interval '8 days'
                WHERE convocacao_id = '{convocacao.Id}';
            UPDATE atividades SET verified_at = verified_at - interval '8 days',
                submitted_at = submitted_at - interval '8 days', started_at = started_at - interval '8 days'
                WHERE id = '{treino}';
            """);
        var fim = await GetConvocacaoAsync(ana, grupoId, convocacao.Id);
        Assert.Equal("Verificada", await _host.ScalarAsync<string>(
            $"SELECT situacao_verificacao FROM atividades WHERE id = '{treino}'"));
        Assert.Equal(SituacaoConvocacao.Concluida, fim.MinhaSituacao);
        Assert.Empty(fim.Album!);
    }

    [Fact]
    public async Task PoseVale_DepoisDeAvaliarOTreino_ConcluiNoPrazo()
    {
        var (ana, bia, grupoId) = await CriarGrupoAsync();
        var convocacao = await ConvocarAsync(ana, grupoId, (await JogoTestes.ComprarAsync(ana, CodigoCarta.ImitaEu)).Id);
        var treino = await CriarTreinoAsync(bia, grupoId, DateTimeOffset.UtcNow.AddHours(-1));
        var enviada = await PostPoseAsync(bia, grupoId, convocacao.Id, await AnexarFotoAsync(bia, treino));
        Assert.True(enviada.StatusCode == HttpStatusCode.Created, await enviada.Content.ReadAsStringAsync(Token));

        await ApiTestHost.AssertProblemAsync(
            await PutVotoPoseAsync(ana, treino, true),
            HttpStatusCode.Conflict,
            "AVALIE_O_TREINO_PRIMEIRO");

        await ApiTestHost.AvaliarFilaAsync(ana, grupoId);
        var votada = await PutVotoPoseAsync(ana, treino, true);
        Assert.True(votada.IsSuccessStatusCode, await votada.Content.ReadAsStringAsync(Token));
        Assert.True((await GetConvocacaoAsync(ana, grupoId, convocacao.Id)).Poses![0].MeuVoto);
        await ApiTestHost.AssertProblemAsync(
            await PutVotoPoseAsync(ana, treino, false),
            HttpStatusCode.Conflict,
            "POSE_ENCERRADA");

        // Pose aprovada num treino verificado: ainda participa, porque todo dia de treino da semana precisa da pose.
        var bia1 = await GetConvocacaoAsync(bia, grupoId, convocacao.Id);
        Assert.Equal(SituacaoConvocacao.Participando, bia1.MinhaSituacao);
        Assert.Equal(AvaliacaoPose.Aprovada, Assert.Single(bia1.Treinos!).Situacao);

        // No fim do prazo, cumpre.
        await MoverNoTempoAsync(convocacao.Id, dias: 8);
        var bia2 = await GetConvocacaoAsync(bia, grupoId, convocacao.Id);
        Assert.Equal(SituacaoConvocacao.Concluida, bia2.MinhaSituacao);
        Assert.Equal(30, bia2.MinhaRecompensa);
        Assert.Equal(treino, Assert.Single(bia2.Album!).AtividadeId);
    }

    [Fact]
    public async Task PoseNaoVale_RefazUmaVez()
    {
        var (ana, bia, grupoId) = await CriarGrupoAsync();
        var convocacao = await ConvocarAsync(ana, grupoId, (await JogoTestes.ComprarAsync(ana, CodigoCarta.ImitaEu)).Id);
        var treino = await CriarTreinoAsync(bia, grupoId, DateTimeOffset.UtcNow.AddHours(-1));
        await PostPoseAsync(bia, grupoId, convocacao.Id, await AnexarFotoAsync(bia, treino));
        await ApiTestHost.AvaliarFilaAsync(ana, grupoId);

        // Com 1 revisor, 1 "Não vale" recusa: dá para refazer no mesmo treino, em até 24 horas.
        var votada = await PutVotoPoseAsync(ana, treino, false);
        Assert.True(votada.IsSuccessStatusCode, await votada.Content.ReadAsStringAsync(Token));
        var bia1 = await GetConvocacaoAsync(bia, grupoId, convocacao.Id);
        Assert.Equal(SituacaoConvocacao.Participando, bia1.MinhaSituacao);
        Assert.Equal(AvaliacaoPose.Refazer, Assert.Single(bia1.Treinos!).Situacao);
        Assert.Equal(1, await _host.CountAsync(
            $"SELECT count(*) FROM notificacoes WHERE tipo = 'PoseRecusada' AND atividade_id = '{treino}' AND situacao IS NULL"));

        var refeita = await PostPoseAsync(bia, grupoId, convocacao.Id, await AnexarFotoAsync(bia, treino));
        Assert.True(refeita.StatusCode == HttpStatusCode.Created, await refeita.Content.ReadAsStringAsync(Token));
        Assert.Equal(AvaliacaoPose.Pendente, Assert.Single((await GetConvocacaoAsync(bia, grupoId, convocacao.Id)).Treinos!).Situacao);

        // A segunda recusa encerra a pose desse treino, e o IMITA EU! falha quando o dia acaba.
        var segunda = await PutVotoPoseAsync(ana, treino, false);
        Assert.True(segunda.IsSuccessStatusCode, await segunda.Content.ReadAsStringAsync(Token));
        Assert.Equal(
            AvaliacaoPose.Recusada,
            Assert.Single((await GetConvocacaoAsync(bia, grupoId, convocacao.Id)).Treinos!).Situacao);
        await MoverNoTempoAsync(convocacao.Id, dias: 1);
        var bia2 = await GetConvocacaoAsync(bia, grupoId, convocacao.Id);
        Assert.Equal(SituacaoConvocacao.Falhou, bia2.MinhaSituacao);
        Assert.Equal(AvaliacaoPose.Recusada, Assert.Single(bia2.Treinos!).Situacao);
        Assert.Empty(bia2.Album!);
        Assert.Equal(1, await _host.CountAsync(
            $"SELECT count(*) FROM notificacoes WHERE tipo = 'PoseRecusada' AND atividade_id = '{treino}' AND situacao = 'Falhou'"));
        await ApiTestHost.AssertProblemAsync(
            await PostPoseAsync(bia, grupoId, convocacao.Id, await AnexarFotoAsync(bia, treino)),
            HttpStatusCode.Conflict,
            "POSE_JA_ENVIADA");
    }

    [Fact]
    public async Task Album_CadaUmEscolheASuaFoto()
    {
        var (ana, bia, grupoId) = await CriarGrupoAsync();
        var convocacao = await ConvocarAsync(ana, grupoId, (await JogoTestes.ComprarAsync(ana, CodigoCarta.ImitaEu)).Id);
        var primeiro = await CriarTreinoAsync(bia, grupoId, DateTimeOffset.UtcNow.AddHours(-3));
        var fotoPrimeiro = await AnexarFotoAsync(bia, primeiro);
        await PostPoseAsync(bia, grupoId, convocacao.Id, fotoPrimeiro);
        await AvaliarAsync(ana, primeiro);
        var segundo = await CriarTreinoAsync(bia, grupoId, DateTimeOffset.UtcNow.AddHours(-1));
        var fotoSegundo = await AnexarFotoAsync(bia, segundo);
        await PostPoseAsync(bia, grupoId, convocacao.Id, fotoSegundo);

        // A pose ainda em avaliação não vai para o álbum; sem escolha, vai a aprovada mais recente.
        await ApiTestHost.AssertProblemAsync(
            await PutAlbumAsync(bia, grupoId, convocacao.Id, fotoSegundo),
            HttpStatusCode.BadRequest,
            "DADOS_INVALIDOS");
        Assert.Equal(fotoPrimeiro, (await GetConvocacaoAsync(bia, grupoId, convocacao.Id)).MinhaFotoAlbum);
        await AvaliarAsync(ana, segundo);
        Assert.Equal(fotoSegundo, (await GetConvocacaoAsync(bia, grupoId, convocacao.Id)).MinhaFotoAlbum);

        // ⭐ Bia escolhe a primeira; a foto de outra pessoa não serve.
        var escolhida = await PutAlbumAsync(bia, grupoId, convocacao.Id, fotoPrimeiro);
        Assert.True(escolhida.IsSuccessStatusCode, await escolhida.Content.ReadAsStringAsync(Token));
        Assert.Equal(fotoPrimeiro, (await GetConvocacaoAsync(bia, grupoId, convocacao.Id)).MinhaFotoAlbum);
        await ApiTestHost.AssertProblemAsync(
            await PutAlbumAsync(ana, grupoId, convocacao.Id, fotoPrimeiro),
            HttpStatusCode.BadRequest,
            "DADOS_INVALIDOS");

        // Encerrado, o álbum fecha com a escolha.
        await MoverNoTempoAsync(convocacao.Id, dias: 8);
        var encerrada = await GetConvocacaoAsync(bia, grupoId, convocacao.Id);
        Assert.Equal(SituacaoConvocacao.Concluida, encerrada.MinhaSituacao);
        Assert.Equal(fotoPrimeiro, Assert.Single(encerrada.Album!, f => f.UsuarioId == bia.Id).EvidenciaId);
        await ApiTestHost.AssertProblemAsync(
            await PutAlbumAsync(bia, grupoId, convocacao.Id, fotoSegundo),
            HttpStatusCode.Conflict,
            "ALBUM_FECHADO");
    }

    [Fact]
    public async Task MelhorPose_GrupoVotaEOEmpateGanhaDez()
    {
        var (ana, bia, grupoId) = await CriarGrupoAsync();
        var carol = await _host.AddMembroAsync(grupoId, nome: "Carol"); // no modo App: vota, mas não foi convidada
        var convocacao = await ConvocarAsync(ana, grupoId, (await JogoTestes.ComprarAsync(ana, CodigoCarta.ImitaEu)).Id);

        // Ana e Bia imitam e cumprem: uma revisa a outra (antes de registrar o próprio treino), e Carol revisa as duas.
        var treinoBia = await CriarTreinoAsync(bia, grupoId, DateTimeOffset.UtcNow.AddHours(-1));
        var fotoBia = await AnexarFotoAsync(bia, treinoBia);
        await PostPoseAsync(bia, grupoId, convocacao.Id, fotoBia);
        await AvaliarAsync(ana, treinoBia);
        var treinoAna = await CriarTreinoAsync(ana, grupoId, DateTimeOffset.UtcNow.AddHours(-1));
        var fotoAna = await AnexarFotoAsync(ana, treinoAna);
        await PostPoseAsync(ana, grupoId, convocacao.Id, fotoAna);
        await AvaliarAsync(bia, treinoAna);
        await AvaliarAsync(carol, treinoBia);
        await AvaliarAsync(carol, treinoAna);

        await ApiTestHost.AssertProblemAsync(
            await PutMelhorPoseAsync(carol, grupoId, convocacao.Id, fotoBia),
            HttpStatusCode.Conflict,
            "VOTACAO_FECHADA");

        // O prazo passa: a votação abre.
        await MoverNoTempoAsync(convocacao.Id, dias: 8);
        var aberta = await GetConvocacaoAsync(carol, grupoId, convocacao.Id);
        Assert.Equal(SituacaoConvocacao.Encerrada, aberta.Situacao);
        Assert.Equal(2, aberta.Concluidas);
        Assert.True(aberta.Votacao!.Aberta);
        Assert.All(aberta.Album!, f => Assert.Null(f.Votos));

        await ApiTestHost.AssertProblemAsync(
            await PutMelhorPoseAsync(bia, grupoId, convocacao.Id, fotoBia),
            HttpStatusCode.BadRequest,
            "DADOS_INVALIDOS");
        Assert.Equal(HttpStatusCode.OK, (await PutMelhorPoseAsync(carol, grupoId, convocacao.Id, fotoAna)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PutMelhorPoseAsync(carol, grupoId, convocacao.Id, fotoBia)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PutMelhorPoseAsync(bia, grupoId, convocacao.Id, fotoAna)).StatusCode);
        Assert.Equal(fotoBia, (await GetConvocacaoAsync(carol, grupoId, convocacao.Id)).Votacao!.MeuVoto);

        // A votação fecha: 1 a 1, as duas ganham +10 EN.
        await MoverNoTempoAsync(convocacao.Id, dias: 3);
        var fechada = await GetConvocacaoAsync(bia, grupoId, convocacao.Id);
        Assert.False(fechada.Votacao!.Aberta);
        Assert.All(fechada.Album!, f => Assert.True(f.Vencedora));
        Assert.All(fechada.Album!, f => Assert.Equal(1, f.Votos));
        var energiaBia = (await bia.Client.GetFromJsonAsync(
            "/api/jogo/energia", AppJsonContext.Default.EnergiaResponse, Token))!;
        Assert.Equal(30 + MelhorPose.Bonus, energiaBia.Detalhamento.Convocacoes);
    }

    /// <summary>Ana (com Energia para uma carta Global) e Bia, as duas no modo Jogo.</summary>
    private async Task<(TestUsuario Ana, TestUsuario Bia, Guid GrupoId)> CriarGrupoAsync()
    {
        var ana = await _host.CreateUsuarioAsync("Ana");
        var grupoId = await _host.CreateGrupoAsync(ana);
        var bia = await _host.AddMembroAsync(grupoId, nome: "Bia");
        await JogoTestes.AtivarJogoAsync(_host, ana);
        await JogoTestes.AtivarJogoAsync(_host, bia);
        await JogoTestes.DarEnergiaAsync(_host, ana, grupoId, 16);
        return (ana, bia, grupoId);
    }

    /// <summary>Volta tudo da Convocação no tempo, como se os dias tivessem passado.</summary>
    private Task MoverNoTempoAsync(Guid convocacaoId, int dias) =>
        _host.ExecuteAsync($"""
            UPDATE convocacoes SET created_at = created_at - interval '{dias} days',
                expira_em = expira_em - interval '{dias} days' WHERE id = '{convocacaoId}';
            UPDATE participantes_convocacao SET decidida_em = decidida_em - interval '{dias} days'
                WHERE convocacao_id = '{convocacaoId}';
            UPDATE atividades a SET verified_at = verified_at - interval '{dias} days',
                submitted_at = submitted_at - interval '{dias} days', started_at = started_at - interval '{dias} days'
                FROM fotos_pose f WHERE f.atividade_id = a.id AND f.convocacao_id = '{convocacaoId}';
            UPDATE votos_pose v SET created_at = v.created_at - interval '{dias} days'
                FROM fotos_pose f WHERE f.evidencia_id = v.evidencia_id AND f.convocacao_id = '{convocacaoId}';
            UPDATE fotos_pose SET created_at = created_at - interval '{dias} days' WHERE convocacao_id = '{convocacaoId}';
            """);

    /// <summary>
    /// Convoca e põe a criação 4 horas antes: os treinos de teste começam no passado, e só contam os que começam
    /// depois da criação.
    /// </summary>
    private async Task<ConvocacaoResponse> ConvocarAsync(TestUsuario usuario, Guid grupoId, Guid cartaId)
    {
        var response = await PostConvocarAsync(usuario, grupoId, cartaId);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var convocacao = (await response.Content.ReadFromJsonAsync(AppJsonContext.Default.ConvocacaoResponse, Token))!;
        await _host.ExecuteAsync($"""
            UPDATE convocacoes SET created_at = created_at - interval '4 hours' WHERE id = '{convocacao.Id}';
            UPDATE participantes_convocacao SET decidida_em = decidida_em - interval '4 hours'
                WHERE convocacao_id = '{convocacao.Id}';
            """);
        return convocacao with { CriadaEm = convocacao.CriadaEm.AddHours(-4) };
    }

    private static Task<HttpResponseMessage> PostConvocarAsync(
        TestUsuario usuario, Guid grupoId, Guid cartaId, string origem = "Camera")
    {
        var content = new MultipartFormDataContent();
        var bytes = new ByteArrayContent(Jpeg);
        bytes.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        content.Add(bytes, "arquivo", "pose.jpg");
        content.Add(new StringContent(cartaId.ToString()), "cartaId");
        content.Add(new StringContent(origem), "origemDataCaptura");
        content.Add(new StringContent(DateTimeOffset.UtcNow.ToString("O")), "capturadaEm");
        return usuario.Client.PostAsync($"/api/grupos/{grupoId}/convocacoes/imita-eu", content, Token);
    }

    /// <summary>Um treino de 1 hora, registrado com fotos, que começou em <paramref name="inicio"/>.</summary>
    private static async Task<Guid> CriarTreinoAsync(TestUsuario usuario, Guid grupoId, DateTimeOffset inicio)
    {
        var response = await usuario.Client.PostAsJsonAsync(
            $"/api/grupos/{grupoId}/atividades",
            new CriarAtividadeRequest(TipoAtividade.Corrida, 3600, inicio, "Treino", TipoComprovacao.Fotografia),
            AppJsonContext.Default.CriarAtividadeRequest,
            Token);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync(AppJsonContext.Default.AtividadeResponse, Token))!.Id;
    }

    private static async Task<Guid> AnexarFotoAsync(TestUsuario usuario, Guid atividadeId, bool camera = true)
    {
        var content = new MultipartFormDataContent();
        var bytes = new ByteArrayContent(JpegUnico());
        bytes.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        content.Add(bytes, "arquivo", "foto.jpg");
        content.Add(new StringContent(camera ? "Camera" : "Exif"), "origemDataCaptura");
        content.Add(new StringContent(DateTimeOffset.UtcNow.ToString("O")), "capturadaEm");
        var response = await usuario.Client.PostAsync($"/api/atividades/{atividadeId}/evidencias", content, Token);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync(Token));
        return (await response.Content.ReadFromJsonAsync(AppJsonContext.Default.EvidenciaCriadaResponse, Token))!.Id;
    }

    private static Task<HttpResponseMessage> PostPoseAsync(
        TestUsuario usuario, Guid grupoId, Guid convocacaoId, Guid evidenciaId) =>
        usuario.Client.PostAsJsonAsync(
            $"/api/grupos/{grupoId}/convocacoes/{convocacaoId}/pose",
            new RegistrarFotoPoseRequest(evidenciaId),
            AppJsonContext.Default.RegistrarFotoPoseRequest,
            Token);

    private static Task<HttpResponseMessage> PutVotoPoseAsync(TestUsuario usuario, Guid atividadeId, bool vale) =>
        usuario.Client.PutAsJsonAsync(
            $"/api/atividades/{atividadeId}/pose/voto",
            new VotarPoseRequest(vale),
            AppJsonContext.Default.VotarPoseRequest,
            Token);

    private static Task<HttpResponseMessage> PutAlbumAsync(
        TestUsuario usuario, Guid grupoId, Guid convocacaoId, Guid evidenciaId) =>
        usuario.Client.PutAsJsonAsync(
            $"/api/grupos/{grupoId}/convocacoes/{convocacaoId}/album",
            new EscolherFotoAlbumRequest(evidenciaId),
            AppJsonContext.Default.EscolherFotoAlbumRequest,
            Token);

    private static async Task ResponderAsync(TestUsuario usuario, Guid grupoId, Guid convocacaoId, string decisao)
    {
        var response = await usuario.Client.PutAsJsonAsync(
            $"/api/grupos/{grupoId}/convocacoes/{convocacaoId}/participacao",
            new ResponderConvocacaoRequest(decisao),
            AppJsonContext.Default.ResponderConvocacaoRequest,
            Token);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync(Token));
    }

    /// <summary>Põe o registro do treino no passado: o prazo da pose conta do fim ou do registro.</summary>
    private Task RegistradoHaAsync(Guid atividadeId, TimeSpan quanto) =>
        _host.ExecuteAsync($"""
            UPDATE atividades SET submitted_at = now() - interval '{(int)quanto.TotalMinutes} minutes'
            WHERE id = '{atividadeId}'
            """);

    private static Task<HttpResponseMessage> PutMelhorPoseAsync(
        TestUsuario usuario, Guid grupoId, Guid convocacaoId, Guid evidenciaId) =>
        usuario.Client.PutAsJsonAsync(
            $"/api/grupos/{grupoId}/convocacoes/{convocacaoId}/melhor-pose",
            new VotarMelhorPoseRequest(evidenciaId),
            AppJsonContext.Default.VotarMelhorPoseRequest,
            Token);

    /// <summary>💪 no treino e "Vale!" na pose.</summary>
    private static async Task AvaliarAsync(TestUsuario usuario, Guid atividadeId)
    {
        var response = await usuario.Client.PutAsJsonAsync(
            $"/api/atividades/{atividadeId}/reacao",
            new Wrexercise.Features.Reacoes.ReacaoRequest("Kudos"),
            AppJsonContext.Default.ReacaoRequest,
            Token);
        response.EnsureSuccessStatusCode();
        var voto = await PutVotoPoseAsync(usuario, atividadeId, true);
        Assert.True(voto.IsSuccessStatusCode, await voto.Content.ReadAsStringAsync(Token));
    }

    private static async Task<ConvocacaoResponse> GetConvocacaoAsync(TestUsuario usuario, Guid grupoId, Guid id) =>
        (await usuario.Client.GetFromJsonAsync(
            $"/api/grupos/{grupoId}/convocacoes/{id}", AppJsonContext.Default.ConvocacaoResponse, Token))!;
}
