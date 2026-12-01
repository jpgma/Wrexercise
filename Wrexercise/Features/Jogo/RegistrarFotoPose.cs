using Npgsql;
using Wrexercise.Features.Grupos.Contracts;
using Wrexercise.Features.Notificacoes.Contracts;
using Wrexercise.Infrastructure.Authentication;
using Wrexercise.Infrastructure.Database;
using Wrexercise.Infrastructure.Errors;
using Wrexercise.Infrastructure.Json;

namespace Wrexercise.Features.Jogo;

/// <summary>
/// Marca uma foto do treino como a foto da pose do IMITA EU! (decisão 0094). A foto já foi anexada ao treino como
/// evidência, com a câmera do aplicativo, até 30 minutos depois do fim ou do registro do treino. A pose recusada
/// pode ser refeita uma vez, no mesmo treino, em até 24 horas. Quem ainda não respondeu o convite entra: tirar a
/// foto da pose é o "Tô dentro!".
/// </summary>
internal static class RegistrarFotoPose
{
    public static async Task<IResult> HandleAsync(
        Guid grupoId,
        Guid convocacaoId,
        RegistrarFotoPoseRequest request,
        HttpContext context,
        NpgsqlDataSource dataSource,
        CancellationToken cancellationToken)
    {
        if (request.EvidenciaId is not { } evidenciaId)
        {
            return ErrosJogo.DadosInvalidos();
        }

        var usuarioId = context.GetSessaoAtual().UsuarioId;
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        if (await GrupoAcesso.GetPapelAsync(connection, transaction, grupoId, usuarioId, cancellationToken) is null)
        {
            return GrupoAcesso.GrupoNaoEncontrado();
        }

        // Trava o convite, como ao responder: a foto e uma recusa ao mesmo tempo não passam juntas.
        string? decisao;
        bool ativa;
        DateTimeOffset criadaEm;
        DateTimeOffset expiraEm;
        await using (var command = new NpgsqlCommand("""
            SELECT p.decisao, c.expira_em > now(), c.created_at, c.expira_em
            FROM participantes_convocacao p
            JOIN convocacoes c ON c.id = p.convocacao_id
            JOIN cartas ca ON ca.id = c.carta_id
            WHERE p.convocacao_id = $1 AND p.usuario_id = $2 AND c.grupo_id = $3 AND ca.codigo = $4
            FOR UPDATE OF p
            """, connection, transaction))
        {
            command.Parameters.AddWithValue(convocacaoId);
            command.Parameters.AddWithValue(usuarioId);
            command.Parameters.AddWithValue(grupoId);
            command.Parameters.AddWithValue(CodigoCarta.ImitaEu);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return ErrosJogo.ConvocacaoNaoEncontrada();
            }

            decisao = reader.IsDBNull(0) ? null : reader.GetString(0);
            ativa = reader.GetBoolean(1);
            criadaEm = TimestampLeitura.FromReader(reader, 2);
            expiraEm = TimestampLeitura.FromReader(reader, 3);
        }

        // Depois do prazo, só quem já participa manda a pose de um treino registrado antes dele.
        if (!ativa && decisao is null)
        {
            return ConvocacaoEncerrada();
        }

        if (decisao is SituacaoConvocacao.DecisaoRecusada or SituacaoConvocacao.DecisaoDesistiu)
        {
            return ApiProblem.Create(
                StatusCodes.Status409Conflict,
                "DECISAO_INVALIDA",
                "Você já saiu desta Convocação.");
        }

        // A foto: do treino de quem envia, neste grupo, com início no prazo, ainda na disputa, da câmera do app e
        // enviada logo depois do fim ou do registro. O fim é o início mais a duração (no treino ao vivo, o
        // "Terminar treino").
        Guid atividadeId;
        DateTimeOffset startedAt;
        DateTimeOffset fim;
        DateTimeOffset enviadaEm;
        string situacao;
        string tipoMime;
        string? origem;
        DateTimeOffset registradaEm;
        DateTimeOffset agora;
        await using (var command = new NpgsqlCommand("""
            SELECT a.id, a.started_at, a.started_at + make_interval(secs => a.duracao_segundos), e.created_at,
                a.situacao_verificacao, e.tipo_mime, e.origem_data_captura, a.submitted_at, now()
            FROM evidencias_atividade e
            JOIN atividades a ON a.id = e.atividade_id
            WHERE e.id = $1 AND a.usuario_id = $2 AND a.grupo_id = $3
            FOR UPDATE OF a
            """, connection, transaction))
        {
            command.Parameters.AddWithValue(evidenciaId);
            command.Parameters.AddWithValue(usuarioId);
            command.Parameters.AddWithValue(grupoId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return ApiProblem.Create(
                    StatusCodes.Status404NotFound,
                    "EVIDENCIA_NAO_ENCONTRADA",
                    "Foto não encontrada.");
            }

            atividadeId = reader.GetGuid(0);
            startedAt = TimestampLeitura.FromReader(reader, 1);
            fim = TimestampLeitura.FromReader(reader, 2);
            enviadaEm = TimestampLeitura.FromReader(reader, 3);
            situacao = reader.GetString(4);
            tipoMime = reader.GetString(5);
            origem = reader.IsDBNull(6) ? null : reader.GetString(6);
            registradaEm = TimestampLeitura.FromReader(reader, 7);
            agora = TimestampLeitura.FromReader(reader, 8);
        }

        if (!tipoMime.StartsWith("image/", StringComparison.Ordinal) || origem != "Camera")
        {
            return ErrosJogo.PoseSemCamera();
        }

        if (situacao is "EmAndamento" or "Rejeitada" or "Anulada" || startedAt < criadaEm || startedAt >= expiraEm)
        {
            return ErrosJogo.PoseForaDoPrazo();
        }

        // Um treino registrado depois do prazo não entra no IMITA EU!.
        if (registradaEm >= expiraEm)
        {
            return ConvocacaoEncerrada();
        }

        // A primeira foto vale até 30 minutos depois do fim ou do registro; a refeita, até 24 horas depois da
        // recusa. Só a pose recusada pode ser refeita, uma vez.
        var convocacao = (await Convocacoes.LoadAsync(connection, transaction, grupoId, convocacaoId, cancellationToken))!;
        var anteriores = convocacao.Poses!
            .Where(p => p.Foto.AtividadeId == atividadeId)
            .OrderBy(p => p.Foto.EnviadaEm)
            .ToList();
        if (anteriores.Count == 0)
        {
            var prazo = AvaliacaoPose.GetPrazoFoto(fim, registradaEm);
            if (!AvaliacaoPose.IsNoPrazo(fim, registradaEm, enviadaEm) || agora > prazo + AvaliacaoPose.FolgaEnvio)
            {
                return ErrosJogo.PoseForaDoPrazo();
            }
        }
        else if (anteriores.Count < AvaliacaoPose.MaximoFotosPorTreino
            && anteriores[^1].Resultado is { Situacao: AvaliacaoPose.Recusada, Em: { } recusadaEm })
        {
            if (!AvaliacaoPose.IsNoPrazoRefazer(recusadaEm, enviadaEm)
                || agora > recusadaEm + AvaliacaoPose.PrazoRefazer + AvaliacaoPose.FolgaEnvio)
            {
                return ErrosJogo.PoseForaDoPrazo();
            }
        }
        else
        {
            return ErrosJogo.PoseJaEnviada();
        }

        await using (var insert = new NpgsqlCommand("""
            INSERT INTO fotos_pose (convocacao_id, usuario_id, atividade_id, evidencia_id)
            VALUES ($1, $2, $3, $4)
            ON CONFLICT DO NOTHING
            """, connection, transaction))
        {
            insert.Parameters.AddWithValue(convocacaoId);
            insert.Parameters.AddWithValue(usuarioId);
            insert.Parameters.AddWithValue(atividadeId);
            insert.Parameters.AddWithValue(evidenciaId);
            if (await insert.ExecuteNonQueryAsync(cancellationToken) == 0)
            {
                return ErrosJogo.PoseJaEnviada();
            }
        }

        if (decisao is null)
        {
            await using var update = new NpgsqlCommand("""
                UPDATE participantes_convocacao
                SET decisao = $3, decidida_em = now()
                WHERE convocacao_id = $1 AND usuario_id = $2
                """, connection, transaction);
            update.Parameters.AddWithValue(convocacaoId);
            update.Parameters.AddWithValue(usuarioId);
            update.Parameters.AddWithValue(SituacaoConvocacao.DecisaoAceita);
            await update.ExecuteNonQueryAsync(cancellationToken);
            await NotificacoesConvocacao.MarcarLidaAsync(
                connection, transaction, convocacaoId, usuarioId, cancellationToken);
        }

        var resultado = (await Convocacoes.LoadAsync(connection, transaction, grupoId, convocacaoId, cancellationToken))!;
        await transaction.CommitAsync(cancellationToken);
        return Results.Json(
            Convocacoes.ToResponse(resultado, usuarioId),
            AppJsonContext.Default.ConvocacaoResponse,
            statusCode: StatusCodes.Status201Created);
    }

    private static IResult ConvocacaoEncerrada() => ApiProblem.Create(
        StatusCodes.Status409Conflict,
        "CONVOCACAO_ENCERRADA",
        "O prazo desta Convocação já acabou.");
}
