using Npgsql;
using NpgsqlTypes;
using Wrexercise.Features.Desafios.Contracts;
using Wrexercise.Features.Progresso.Contracts;
using Wrexercise.Infrastructure.Database;
using Wrexercise.Infrastructure.Errors;

namespace Wrexercise.Features.Jogo;

/// <summary>Uma Jogada lida do banco, com a situação já calculada.</summary>
/// <param name="CodigoCarta">A Provocação jogada. O objetivo em vigor fica em <c>Estado.Codigo</c>.</param>
/// <param name="CodigoResposta">A Resposta usada no aceite, se houver.</param>
/// <param name="OrigemId">A Jogada original, quando esta foi criada por um DESAFIO DUPLO.</param>
internal sealed record JogadaCarregada(
    Guid Id,
    Guid GrupoId,
    Guid RemetenteId,
    Guid DestinatarioId,
    Guid CartaId,
    string CodigoCarta,
    int Preco,
    Guid? CartaRespostaId,
    string? CodigoResposta,
    Guid? OrigemId,
    JogadaEstado Estado,
    DateTimeOffset? VistaEm,
    DateTimeOffset? ResultadoVistoEm,
    string Situacao,
    Guid? CartaFusaoId = null,
    int PrecoFusao = 0,
    DateTimeOffset? FalhouEm = null,
    bool JaCumpre = false,
    DateTimeOffset? ConcluidaEm = null,
    Guid? DesafioId = null)
{
    public JogadaLimite ToLimite() =>
        new(RemetenteId, DestinatarioId, Estado.EnviadaEm, Situacao, Estado.RespondidaEm);

    /// <summary>Se a carta é uma das Provocações desta Jogada: a jogada ou a segunda de uma Fusão.</summary>
    public bool UsaCarta(Guid cartaId) => CartaId == cartaId || CartaFusaoId == cartaId;

    /// <summary>A recompensa desta Jogada, se concluída, para quem cumpre ou para quem enviou.</summary>
    public RecompensaJogada ToRecompensa(bool comoDestinatario) => new(
        Preco + PrecoFusao,
        comoDestinatario,
        CodigoResposta == Jogo.CodigoCarta.Aposta,
        CartaFusaoId is not null);

    /// <summary>
    /// Se a Provocação desta Jogada é de quem enviou. Na Jogada do DESAFIO DUPLO, a carta é a da Jogada original
    /// e continua sendo de quem a comprou.
    /// </summary>
    public bool IsCartaDoRemetente => OrigemId is null;

    /// <summary>
    /// Antes de <see cref="EstadoJogo.InicioCartaPermanente"/> (decisão 0074), a Provocação recusada ou expirada
    /// voltava para a Mão de quem enviou.
    /// </summary>
    public bool VoltouPelaRegraAntiga => Situacao switch
    {
        SituacaoJogada.Recusada => Estado.RespondidaEm < EstadoJogo.InicioCartaPermanente,
        SituacaoJogada.Expirada => Estado.ExpiraEm < EstadoJogo.InicioCartaPermanente,
        _ => false,
    };

    /// <summary>
    /// A Energia que volta para quem enviou quando a carta não é cumprida (decisão 0087): metade do preço, ou da
    /// soma na Fusão. A recusa devolve o preço inteiro (decisão 0089). Só para quem comprou a Provocação: a Jogada
    /// do DESAFIO DUPLO não devolve nada. A carta que voltou para a Mão pela regra antiga também não.
    /// </summary>
    public int Devolucao =>
        IsCartaDoRemetente
        && Situacao is SituacaoJogada.Recusada or SituacaoJogada.Falhou or SituacaoJogada.Expirada
        && !VoltouPelaRegraAntiga
            ? CalculoEnergia.GetDevolucao(Preco + PrecoFusao, IsRecusaComRevanche)
            : 0;

    /// <summary>Recusada desde a decisão 0089: devolve o preço inteiro e libera a Revanche.</summary>
    public bool IsRecusaComRevanche =>
        Situacao == SituacaoJogada.Recusada && Estado.RespondidaEm >= Fadiga.InicioRegras2;
}

/// <summary>
/// O que fica fixado no objetivo de uma Jogada: a duração-alvo, o tipo a evitar, o tipo exigido pela VOCÊ VAI DE…
/// (decisão 0093) e, nas cartas de duração, o desafio de onde saem os mínimos por tipo (decisão 0097).
/// </summary>
internal sealed record ParametrosObjetivo(
    int? DuracaoAlvoSegundos,
    string? TipoEvitar,
    string? TipoAtividade = null,
    Guid? DesafioId = null);

/// <param name="OrigemId">A Jogada original, na devolução do DESAFIO DUPLO.</param>
/// <param name="ExpiraLocal">O prazo no horário local do grupo.</param>
/// <param name="CartaFusaoId">A segunda Provocação, numa Fusão.</param>
internal sealed record NovaJogada(
    Guid GrupoId,
    Guid RemetenteId,
    Guid DestinatarioId,
    Guid CartaId,
    Guid? OrigemId,
    DateTimeOffset EnviadaEm,
    DateTime ExpiraLocal,
    ParametrosObjetivo Parametros,
    Guid? CartaFusaoId = null);

/// <summary>SQL compartilhado: as Jogadas e as atividades que podem cumpri-las.</summary>
internal static class Jogadas
{
    /// <summary>O objetivo em vigor: o trocado pela MUDANÇA DE PLANOS ou o da carta.</summary>
    public const string ObjetivoSql = "COALESCE(j.codigo_objetivo, c.codigo)";

    /// <summary>
    /// Se a atividade <paramref name="alias"/> começou antes do aceite da Jogada <c>j</c>, ou a Jogada ainda espera
    /// resposta (decisão 0076).
    /// </summary>
    public static string AntesDoAceiteSql(string alias) =>
        $"(j.respondida_em IS NULL OR {alias}.started_at < j.respondida_em)";

    /// <summary>
    /// Se a atividade <paramref name="alias"/> pode cumprir a Jogada <c>j</c>: começou entre o envio e o prazo, ou é
    /// um treino ao vivo que estava em andamento quando a carta chegou e terminou depois (decisão 0096). Este conta
    /// como treino de antes do aceite: cumpre se atingir o objetivo e nunca faz falhar.
    /// </summary>
    public static string NaJanelaDaJogadaSql(string alias) =>
        $"""
        {alias}.started_at <= j.expira_em
        AND ({alias}.started_at >= j.enviada_em OR ({alias}.ao_vivo AND {alias}.submitted_at > j.enviada_em))
        """;

    /// <summary>
    /// As Jogadas em que alguma das duas pessoas participa, em qualquer grupo. Para uma pessoa só,
    /// passe o mesmo identificador duas vezes.
    /// </summary>
    public static async Task<List<JogadaCarregada>> LoadAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        Guid usuarioA,
        Guid usuarioB,
        CancellationToken cancellationToken)
    {
        var linhas = new List<(Guid Id, Guid GrupoId, Guid RemetenteId, Guid DestinatarioId, Guid CartaId,
            string CodigoCarta, int Preco, Guid? CartaRespostaId, string? CodigoResposta, Guid? OrigemId,
            JogadaEstado Estado, DateTimeOffset? VistaEm, DateTimeOffset? ResultadoVistoEm,
            Guid? CartaFusaoId, int PrecoFusao, DateTime AgoraLocal, Guid? DesafioId)>();
        DateTimeOffset agora;

        await using (var command = new NpgsqlCommand($"""
            SELECT j.id, j.grupo_id, j.remetente_id, j.destinatario_id, j.carta_id, c.preco, {ObjetivoSql},
                j.enviada_em, j.expira_em, j.resposta, j.respondida_em, j.duracao_alvo_segundos, j.tipo_evitar,
                j.vista_em, j.resultado_visto_em, now(), c.codigo, j.carta_resposta_id, cr.codigo, j.origem_id,
                j.carta_fusao_id, cf.codigo, cf.preco, now() AT TIME ZONE g.fuso_horario, j.tipo_atividade,
                j.desafio_id
            FROM jogadas j
            JOIN grupos g ON g.id = j.grupo_id
            JOIN cartas c ON c.id = j.carta_id
            LEFT JOIN cartas cr ON cr.id = j.carta_resposta_id
            LEFT JOIN cartas cf ON cf.id = j.carta_fusao_id
            WHERE $1 IN (j.remetente_id, j.destinatario_id) OR $2 IN (j.remetente_id, j.destinatario_id)
            ORDER BY j.enviada_em DESC, j.id
            """, connection, transaction))
        {
            command.Parameters.AddWithValue(usuarioA);
            command.Parameters.AddWithValue(usuarioB);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            agora = DateTimeOffset.UtcNow;
            while (await reader.ReadAsync(cancellationToken))
            {
                agora = TimestampLeitura.FromReader(reader, 15);
                linhas.Add((
                    reader.GetGuid(0),
                    reader.GetGuid(1),
                    reader.GetGuid(2),
                    reader.GetGuid(3),
                    reader.GetGuid(4),
                    reader.GetString(16),
                    reader.GetInt32(5),
                    reader.IsDBNull(17) ? null : reader.GetGuid(17),
                    reader.IsDBNull(18) ? null : reader.GetString(18),
                    reader.IsDBNull(19) ? null : reader.GetGuid(19),
                    new JogadaEstado(
                        reader.GetString(6),
                        TimestampLeitura.FromReader(reader, 7),
                        TimestampLeitura.FromReader(reader, 8),
                        reader.IsDBNull(9) ? null : reader.GetString(9),
                        reader.IsDBNull(10) ? null : TimestampLeitura.FromReader(reader, 10),
                        reader.IsDBNull(11) ? null : reader.GetInt32(11),
                        reader.IsDBNull(12) ? null : reader.GetString(12),
                        reader.IsDBNull(21) ? null : reader.GetString(21),
                        reader.IsDBNull(24) ? null : reader.GetString(24)),
                    reader.IsDBNull(13) ? null : TimestampLeitura.FromReader(reader, 13),
                    reader.IsDBNull(14) ? null : TimestampLeitura.FromReader(reader, 14),
                    reader.IsDBNull(20) ? null : reader.GetGuid(20),
                    reader.IsDBNull(22) ? 0 : reader.GetInt32(22),
                    reader.GetDateTime(23),
                    reader.IsDBNull(25) ? null : reader.GetGuid(25)));
            }
        }

        var atividades = await LoadAtividadesAsync(connection, transaction, usuarioA, usuarioB, cancellationToken);

        return linhas
            .Select(l =>
            {
                var candidatas = atividades.TryGetValue(l.Id, out var lista) ? lista : [];
                var (situacao, falhouEm) = SituacaoJogada.Avaliar(l.Estado, candidatas, agora, l.AgoraLocal);
                return new JogadaCarregada(
                    l.Id,
                    l.GrupoId,
                    l.RemetenteId,
                    l.DestinatarioId,
                    l.CartaId,
                    l.CodigoCarta,
                    l.Preco,
                    l.CartaRespostaId,
                    l.CodigoResposta,
                    l.OrigemId,
                    l.Estado,
                    l.VistaEm,
                    l.ResultadoVistoEm,
                    situacao,
                    l.CartaFusaoId,
                    l.PrecoFusao,
                    falhouEm,
                    situacao == SituacaoJogada.Enviada && ObjetivoCarta.JaCumpre(l.Estado, candidatas),
                    situacao == SituacaoJogada.Concluida ? GetConcluidaEm(l.Estado, candidatas) : null,
                    l.DesafioId);
            })
            .ToList();
    }

    /// <summary>
    /// Quando a Jogada concluída foi cumprida, para a redenção da FADIGA (decisão 0089): a primeira verificação
    /// entre os treinos que contam. Na dúvida fica mais cedo, o que só faz a Energia crescer.
    /// </summary>
    private static DateTimeOffset? GetConcluidaEm(JogadaEstado estado, IReadOnlyList<AtividadeJogada> candidatas) =>
        ObjetivoCarta.GetVez(estado, candidatas)
            .Where(a => a.Verificada && a.VerificadaEm is not null)
            .Min(a => a.VerificadaEm);

    /// <summary>
    /// As atividades que podem cumprir cada Jogada aceita ou ainda sem resposta: não rejeitadas nem anuladas, do
    /// destinatário, no grupo da Jogada e com início entre o envio e o prazo (ou ao vivo e em andamento quando a
    /// carta chegou, <see cref="NaJanelaDaJogadaSql"/>), na ordem em que foram registradas.
    /// Cada uma diz se começou antes do aceite (decisão 0076) e traz o mínimo do tipo dela no desafio da Jogada
    /// (decisão 0097). O objetivo é conferido em <see cref="ObjetivoCarta"/>.
    /// </summary>
    public static async Task<Dictionary<Guid, List<AtividadeJogada>>> LoadAtividadesAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        Guid usuarioA,
        Guid usuarioB,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand($"""
            SELECT j.id, a.started_at AT TIME ZONE g.fuso_horario, a.tipo, a.duracao_segundos,
                a.situacao_verificacao = 'Verificada', a.created_at, {AntesDoAceiteSql("a")}, a.verified_at,
                {MinimoDoTipoSql}
            FROM jogadas j
            JOIN grupos g ON g.id = j.grupo_id
            JOIN atividades a ON a.usuario_id = j.destinatario_id AND a.grupo_id = j.grupo_id
            {JoinMinimoDoTipoSql("a")}
            WHERE ($1 IN (j.remetente_id, j.destinatario_id) OR $2 IN (j.remetente_id, j.destinatario_id))
              AND (j.resposta = 'Aceita' OR (j.resposta IS NULL AND j.expira_em > now()))
              AND a.situacao_verificacao NOT IN ('Rejeitada', 'Anulada', 'EmAndamento')
              AND {NaJanelaDaJogadaSql("a")}
            ORDER BY a.created_at, a.id
            """, connection, transaction);
        command.Parameters.AddWithValue(usuarioA);
        command.Parameters.AddWithValue(usuarioB);

        var atividades = new Dictionary<Guid, List<AtividadeJogada>>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var jogadaId = reader.GetGuid(0);
            if (!atividades.TryGetValue(jogadaId, out var lista))
            {
                atividades[jogadaId] = lista = [];
            }

            lista.Add(new AtividadeJogada(
                reader.GetDateTime(1),
                reader.GetString(2),
                reader.GetInt32(3),
                reader.GetBoolean(4),
                TimestampLeitura.FromReader(reader, 5),
                reader.GetBoolean(6),
                reader.IsDBNull(7) ? null : TimestampLeitura.FromReader(reader, 7),
                reader.IsDBNull(8) ? null : reader.GetInt32(8)));
        }

        return atividades;
    }

    /// <summary>O instante atual, também no horário local do grupo, de onde saem os prazos.</summary>
    public static async Task<(DateTimeOffset Utc, DateTime Local)> LoadAgoraAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid grupoId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "SELECT now(), now() AT TIME ZONE fuso_horario FROM grupos WHERE id = $1",
            connection,
            transaction);
        command.Parameters.AddWithValue(grupoId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return (TimestampLeitura.FromReader(reader, 0), reader.GetDateTime(1));
    }

    /// <summary>
    /// Fixa o objetivo para quem vai cumpri-lo (decisão 0035): +10 MIN e +20 MIN guardam a duração mínima do
    /// desafio <c>Ativo</c> mais os minutos da carta; a VARIEDADE guarda o tipo do último treino do destinatário
    /// que o observador já viu aprovado (decisão 0071). Numa Fusão, os minutos das duas cartas se somam
    /// (decisão 0070). O desafio fica gravado: o alvo de cada treino sai do mínimo do tipo dele (decisão 0097).
    /// </summary>
    /// <param name="observadorId">Quem joga a carta: o seu "dar moral" também faz um treino contar na VARIEDADE.</param>
    /// <param name="codigoFusao">A segunda Provocação, numa Fusão.</param>
    /// <returns>Os parâmetros, ou o erro <c>SEM_DESAFIO_ATIVO</c> numa carta de duração.</returns>
    public static async Task<(ParametrosObjetivo? Parametros, IResult? Erro)> FixarObjetivoAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string codigo,
        Guid grupoId,
        Guid destinatarioId,
        Guid observadorId,
        CancellationToken cancellationToken,
        string? codigoFusao = null)
    {
        int? duracaoAlvo = null;
        Guid? desafioId = null;
        var minutos = CatalogoCartas.GetMinutosExtras(codigo)
            + (codigoFusao is null ? 0 : CatalogoCartas.GetMinutosExtras(codigoFusao));
        if (minutos > 0)
        {
            if (await LoadDesafioAtivoAsync(connection, grupoId, cancellationToken) is not { } desafio)
            {
                return (null, SemDesafioAtivo());
            }

            duracaoAlvo = desafio.DuracaoMinimaSegundos + (minutos * 60);
            desafioId = desafio.Id;
        }

        var tipoEvitar = codigo == CodigoCarta.Variedade || codigoFusao == CodigoCarta.Variedade
            ? await LoadTipoEvitarAsync(connection, transaction, grupoId, destinatarioId, observadorId, cancellationToken)
            : null;

        return (new ParametrosObjetivo(duracaoAlvo, tipoEvitar, DesafioId: desafioId), null);
    }

    /// <summary>A duração mínima do desafio em destaque, se ele estiver <c>Ativo</c>.</summary>
    public static async Task<int?> LoadDuracaoMinimaAtivaAsync(
        NpgsqlConnection connection,
        Guid grupoId,
        CancellationToken cancellationToken) =>
        (await LoadDesafioAtivoAsync(connection, grupoId, cancellationToken))?.DuracaoMinimaSegundos;

    /// <summary>O desafio em destaque, se ele estiver <c>Ativo</c>.</summary>
    private static async Task<DesafioDestaque?> LoadDesafioAtivoAsync(
        NpgsqlConnection connection,
        Guid grupoId,
        CancellationToken cancellationToken)
    {
        var desafio = await DesafioDestaqueGrupo.LoadAsync(connection, grupoId, cancellationToken);
        return desafio is not null && desafio.Situacao == SituacaoDesafio.Ativo ? desafio : null;
    }

    /// <summary>
    /// O mínimo do tipo de uma atividade no desafio da Jogada <c>j</c> (decisão 0097), depois de
    /// <see cref="JoinMinimoDoTipoSql"/>: o da meta por tipo ou, sem meta, o do desafio. Nulo sem desafio gravado.
    /// </summary>
    public const string MinimoDoTipoSql = "coalesce(mt.duracao_minima_segundos, dj.duracao_minima_segundos)";

    /// <summary>Junta o desafio da Jogada <c>j</c> e a meta por tipo que inclui o tipo da atividade.</summary>
    public static string JoinMinimoDoTipoSql(string alias) =>
        $"""
        LEFT JOIN desafios dj ON dj.id = j.desafio_id
        {ContagensAtividadeDesafio.JoinMetaDoTipoSql("j.desafio_id", $"{alias}.tipo")}
        """;

    /// <summary>
    /// Os alvos por tipo das cartas de duração (decisão 0097), para a interface: o mínimo de cada meta por tipo do
    /// desafio mais os minutos das cartas, na ordem de criação das metas. Sem desafio ou sem metas, nenhum.
    /// </summary>
    public static async Task<Dictionary<Guid, List<AlvoPorTipoResponse>>> LoadMinimosPorTipoAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        Guid[] desafioIds,
        CancellationToken cancellationToken)
    {
        var minimos = new Dictionary<Guid, List<AlvoPorTipoResponse>>();
        if (desafioIds.Length == 0)
        {
            return minimos;
        }

        await using var command = new NpgsqlCommand("""
            SELECT desafio_id, nome, tipos, duracao_minima_segundos
            FROM metas_tipo_desafio
            WHERE desafio_id = ANY($1)
            ORDER BY desafio_id, ordem
            """, connection, transaction);
        command.Parameters.AddWithValue(desafioIds);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var desafioId = reader.GetGuid(0);
            if (!minimos.TryGetValue(desafioId, out var lista))
            {
                minimos[desafioId] = lista = [];
            }

            lista.Add(new AlvoPorTipoResponse(
                reader.IsDBNull(1) ? null : reader.GetString(1),
                reader.GetFieldValue<string[]>(2),
                reader.GetInt32(3)));
        }

        return minimos;
    }

    /// <summary>Os alvos por tipo de uma Jogada: os mínimos do desafio dela mais os minutos das cartas.</summary>
    public static IReadOnlyList<AlvoPorTipoResponse> GetAlvosPorTipo(
        Dictionary<Guid, List<AlvoPorTipoResponse>> minimos,
        Guid? desafioId,
        int minutosExtras) =>
        desafioId is { } id && minutosExtras > 0 && minimos.TryGetValue(id, out var lista)
            ? [.. lista.Select(m => m with { DuracaoAlvoSegundos = m.DuracaoAlvoSegundos + (minutosExtras * 60) })]
            : [];

    public static IResult SemDesafioAtivo() => ApiProblem.Create(
        StatusCodes.Status409Conflict,
        "SEM_DESAFIO_ATIVO",
        "Esta carta só pode ser jogada com um desafio ativo no grupo.");

    /// <summary>Se cada uma das duas pessoas está no modo Jogo: só assim cartas circulam entre elas.</summary>
    public static async Task<(bool A, bool B)> LoadModoJogoAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid usuarioA,
        Guid usuarioB,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("""
            SELECT
                coalesce(bool_or(id = $1 AND modo_inicio = 'Jogo'), false),
                coalesce(bool_or(id = $2 AND modo_inicio = 'Jogo'), false)
            FROM usuarios
            WHERE id IN ($1, $2)
            """, connection, transaction);
        command.Parameters.AddWithValue(usuarioA);
        command.Parameters.AddWithValue(usuarioB);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return (reader.GetBoolean(0), reader.GetBoolean(1));
    }

    /// <summary>Grava uma Jogada nova: um envio ou a devolução do DESAFIO DUPLO.</summary>
    public static async Task<(Guid Id, DateTimeOffset ExpiraEm)> InsertAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        NovaJogada jogada,
        CancellationToken cancellationToken)
    {
        await using var insert = new NpgsqlCommand("""
            INSERT INTO jogadas (
                grupo_id, remetente_id, destinatario_id, carta_id, origem_id, enviada_em, expira_em,
                duracao_alvo_segundos, tipo_evitar, carta_fusao_id, tipo_atividade, desafio_id)
            SELECT g.id, $2, $3, $4, $5, $6, $7 AT TIME ZONE g.fuso_horario, $8, $9, $10, $11, $12
            FROM grupos g
            WHERE g.id = $1
            RETURNING id, expira_em
            """, connection, transaction);
        insert.Parameters.AddWithValue(jogada.GrupoId);
        insert.Parameters.AddWithValue(jogada.RemetenteId);
        insert.Parameters.AddWithValue(jogada.DestinatarioId);
        insert.Parameters.AddWithValue(jogada.CartaId);
        insert.Parameters.AddWithValue(NpgsqlDbType.Uuid, (object?)jogada.OrigemId ?? DBNull.Value);
        insert.Parameters.AddWithValue(jogada.EnviadaEm);
        insert.Parameters.AddWithValue(DateTime.SpecifyKind(jogada.ExpiraLocal, DateTimeKind.Unspecified));
        insert.Parameters.AddWithValue(
            NpgsqlDbType.Integer, (object?)jogada.Parametros.DuracaoAlvoSegundos ?? DBNull.Value);
        insert.Parameters.AddWithValue(NpgsqlDbType.Text, (object?)jogada.Parametros.TipoEvitar ?? DBNull.Value);
        insert.Parameters.AddWithValue(NpgsqlDbType.Uuid, (object?)jogada.CartaFusaoId ?? DBNull.Value);
        insert.Parameters.AddWithValue(NpgsqlDbType.Text, (object?)jogada.Parametros.TipoAtividade ?? DBNull.Value);
        insert.Parameters.AddWithValue(NpgsqlDbType.Uuid, (object?)jogada.Parametros.DesafioId ?? DBNull.Value);
        await using var reader = await insert.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return (reader.GetGuid(0), TimestampLeitura.FromReader(reader, 1));
    }

    /// <summary>
    /// O tipo a evitar na VARIEDADE (decisão 0071): o do treino mais recente do destinatário neste grupo que
    /// esteja <c>Verificada</c>, ou que o observador tenha aprovado com <c>Kudos</c> e não esteja
    /// <c>Rejeitada</c> nem <c>Anulada</c>. Quando o observador é o próprio destinatário (MUDANÇA DE PLANOS),
    /// vale todo treino dele não rejeitado nem anulado.
    /// </summary>
    public static async Task<string?> LoadTipoEvitarAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid grupoId,
        Guid destinatarioId,
        Guid observadorId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("""
            SELECT a.tipo
            FROM atividades a
            WHERE a.grupo_id = $1 AND a.usuario_id = $2
              AND (a.situacao_verificacao = 'Verificada'
                OR (a.situacao_verificacao NOT IN ('Rejeitada', 'Anulada', 'EmAndamento')
                  AND ($3 = $2 OR EXISTS (
                    SELECT 1 FROM reacoes_atividade r
                    WHERE r.atividade_id = a.id AND r.usuario_id = $3 AND r.tipo = 'Kudos'))))
            ORDER BY a.started_at DESC, a.created_at DESC, a.id
            LIMIT 1
            """, connection, transaction);
        command.Parameters.AddWithValue(grupoId);
        command.Parameters.AddWithValue(destinatarioId);
        command.Parameters.AddWithValue(observadorId);
        return (string?)await command.ExecuteScalarAsync(cancellationToken);
    }
}
