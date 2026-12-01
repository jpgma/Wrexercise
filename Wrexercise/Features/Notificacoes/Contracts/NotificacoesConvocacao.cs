using Npgsql;

namespace Wrexercise.Features.Notificacoes.Contracts;

internal static class TipoNotificacaoConvocacao
{
    public const string Convocacao = "Convocacao";

    /// <summary>A situação do aviso do IMITA EU!, que não tem tipo de treino (decisão 0094).</summary>
    public const string SituacaoPose = "ImitaEu";

    /// <summary>O grupo recusou a foto da pose (decisão 0094).</summary>
    public const string PoseRecusada = "PoseRecusada";

    /// <summary>A situação do aviso da segunda recusa: não dá mais para refazer.</summary>
    public const string SituacaoFalhou = "Falhou";
}

/// <summary>
/// Aviso da Convocação (decisão 0091), gravado na transação de quem chamou. A situação leva o tipo de treino do
/// TODO MUNDO, ou <c>ImitaEu</c> no IMITA EU! (decisão 0094).
/// </summary>
internal static class NotificacoesConvocacao
{
    /// <summary>Avisa cada convidado, menos o anfitrião, que é o ator. Um aviso só: não há lembretes.</summary>
    public static async Task NotificarAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid convocacaoId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand($"""
            INSERT INTO notificacoes (usuario_id, grupo_id, convocacao_id, tipo, ator_id, situacao)
            SELECT p.usuario_id, c.grupo_id, c.id, '{TipoNotificacaoConvocacao.Convocacao}', c.anfitriao_id,
                coalesce(c.tipo_atividade, '{TipoNotificacaoConvocacao.SituacaoPose}')
            FROM convocacoes c
            JOIN participantes_convocacao p ON p.convocacao_id = c.id
            WHERE c.id = $1 AND p.usuario_id <> c.anfitriao_id
            """, connection, transaction);
        command.Parameters.AddWithValue(convocacaoId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>
    /// Avisa quem mandou a foto da pose que o grupo a recusou (decisão 0094): a primeira recusa deixa refazer em
    /// até 24 horas; a segunda faz o IMITA EU! falhar. Leva ao treino.
    /// </summary>
    public static async Task NotificarPoseRecusadaAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid atividadeId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand($"""
            INSERT INTO notificacoes (usuario_id, grupo_id, atividade_id, tipo, situacao)
            SELECT a.usuario_id, a.grupo_id, a.id, '{TipoNotificacaoConvocacao.PoseRecusada}',
                CASE WHEN (SELECT count(*) FROM fotos_pose f WHERE f.atividade_id = a.id) > 1
                    THEN '{TipoNotificacaoConvocacao.SituacaoFalhou}' END
            FROM atividades a
            WHERE a.id = $1
            """, connection, transaction);
        command.Parameters.AddWithValue(atividadeId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>Marca o aviso como lido: a pessoa já respondeu.</summary>
    public static async Task MarcarLidaAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid convocacaoId,
        Guid usuarioId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("""
            UPDATE notificacoes
            SET read_at = now()
            WHERE convocacao_id = $1 AND usuario_id = $2 AND read_at IS NULL
            """, connection, transaction);
        command.Parameters.AddWithValue(convocacaoId);
        command.Parameters.AddWithValue(usuarioId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
