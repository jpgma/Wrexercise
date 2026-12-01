using Npgsql;
using Wrexercise.Features.Notificacoes.Contracts;
using Wrexercise.Infrastructure.Authentication;
using Wrexercise.Infrastructure.Json;

namespace Wrexercise.Features.Jogo;

/// <summary>
/// "A pose vale?" (decisão 0094): o voto de quem revisa o treino na foto da pose do IMITA EU!. Vem depois de avaliar
/// o treino com 💪 ou 🤨; quem rejeitou o treino não avalia a pose. O voto não muda. Vale para a última foto da
/// pose do treino: a refeita, depois de uma recusa. O voto que recusa a pose avisa a pessoa.
/// </summary>
internal static class VotarPose
{
    public static async Task<IResult> HandleAsync(
        Guid id,
        VotarPoseRequest request,
        HttpContext context,
        NpgsqlDataSource dataSource,
        CancellationToken cancellationToken)
    {
        if (request.Vale is not { } vale)
        {
            return ErrosJogo.DadosInvalidos();
        }

        var usuarioId = context.GetSessaoAtual().UsuarioId;
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        // Trava a foto da pose: dois votos ao mesmo tempo contam um depois do outro. A reação e o papel de revisor
        // vêm por SQL explícito, sem os detalhes da fatia de Reações.
        Guid grupoId;
        Guid convocacaoId;
        Guid evidenciaId;
        bool revisor;
        string? reacao;
        await using (var command = new NpgsqlCommand("""
            SELECT c.grupo_id, f.convocacao_id, f.evidencia_id,
                EXISTS (SELECT 1 FROM revisores_atividade r WHERE r.atividade_id = f.atividade_id AND r.usuario_id = $2),
                (SELECT x.tipo FROM reacoes_atividade x WHERE x.atividade_id = f.atividade_id AND x.usuario_id = $2)
            FROM fotos_pose f
            JOIN convocacoes c ON c.id = f.convocacao_id
            JOIN membros_grupo m ON m.grupo_id = c.grupo_id AND m.usuario_id = $2 AND m.removed_at IS NULL
            WHERE f.atividade_id = $1
            ORDER BY f.created_at DESC
            LIMIT 1
            FOR UPDATE OF f
            """, connection, transaction))
        {
            command.Parameters.AddWithValue(id);
            command.Parameters.AddWithValue(usuarioId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return ErrosJogo.PoseNaoEncontrada();
            }

            grupoId = reader.GetGuid(0);
            convocacaoId = reader.GetGuid(1);
            evidenciaId = reader.GetGuid(2);
            revisor = reader.GetBoolean(3);
            reacao = reader.IsDBNull(4) ? null : reader.GetString(4);
        }

        if (!revisor)
        {
            return ErrosJogo.PoseNaoEncontrada();
        }

        if (reacao is not ("Kudos" or "Suspeito"))
        {
            return ErrosJogo.AvalieOTreinoPrimeiro();
        }

        var convocacao = (await Convocacoes.LoadAsync(connection, transaction, grupoId, convocacaoId, cancellationToken))!;
        var pose = convocacao.Poses!.First(p => p.EvidenciaId == evidenciaId);
        if (pose.Resultado.Situacao != AvaliacaoPose.Pendente)
        {
            return ErrosJogo.PoseEncerrada();
        }

        await using (var insert = new NpgsqlCommand("""
            INSERT INTO votos_pose (evidencia_id, usuario_id, vale) VALUES ($1, $2, $3)
            ON CONFLICT DO NOTHING
            """, connection, transaction))
        {
            insert.Parameters.AddWithValue(evidenciaId);
            insert.Parameters.AddWithValue(usuarioId);
            insert.Parameters.AddWithValue(vale);
            if (await insert.ExecuteNonQueryAsync(cancellationToken) == 0)
            {
                return ErrosJogo.PoseJaAvaliada();
            }
        }

        var resultado = (await Convocacoes.LoadAsync(connection, transaction, grupoId, convocacaoId, cancellationToken))!;
        if (resultado.Poses!.First(p => p.EvidenciaId == evidenciaId).Resultado.Situacao == AvaliacaoPose.Recusada)
        {
            await NotificacoesConvocacao.NotificarPoseRecusadaAsync(
                connection, transaction, pose.Foto.AtividadeId, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return Results.Json(Convocacoes.ToResponse(resultado, usuarioId), AppJsonContext.Default.ConvocacaoResponse);
    }
}
