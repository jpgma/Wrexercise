using Npgsql;
using Wrexercise.Features.Usuarios.Contracts;

namespace Wrexercise.Features.Atividades;

/// <summary>
/// O selo "🔥 N dias seguidos" (ADR 0104): vai no primeiro treino verificado do dia em que a sequência verificada da
/// pessoa chegou, pela primeira vez, a 7, 14 ou 30 dias. Calculado na leitura, sem coluna nova.
/// </summary>
internal static class MarcoDiasSeguidos
{
    private static readonly int[] Marcos = [7, 14, 30];

    /// <summary>O marco de cada atividade verificada que o tem, por id.</summary>
    public static async Task<IReadOnlyDictionary<Guid, int>> LoadAsync(
        NpgsqlConnection connection,
        IEnumerable<(Guid AtividadeId, Guid UsuarioId, string Situacao)> atividades,
        CancellationToken cancellationToken)
    {
        var resultado = new Dictionary<Guid, int>();
        var autores = atividades
            .Where(a => a.Situacao == SituacaoVerificacao.Verificada)
            .Select(a => a.UsuarioId)
            .Distinct()
            .ToList();
        foreach (var autorId in autores)
        {
            var dias = await DiasSeguidosDoUsuario.LoadAsync(connection, null, autorId, cancellationToken);
            foreach (var marco in Marcos)
            {
                if (!dias.Resultado.Marcos.TryGetValue(marco, out var dia))
                {
                    continue;
                }

                await using var command = new NpgsqlCommand("""
                    SELECT a.id
                    FROM atividades a
                    JOIN grupos g ON g.id = a.grupo_id
                    WHERE a.usuario_id = $1 AND a.situacao_verificacao = 'Verificada'
                        AND (a.started_at AT TIME ZONE g.fuso_horario)::date = $2
                    ORDER BY a.started_at, a.id
                    LIMIT 1
                    """, connection);
                command.Parameters.AddWithValue(autorId);
                command.Parameters.AddWithValue(dia);
                if (await command.ExecuteScalarAsync(cancellationToken) is Guid atividadeId)
                {
                    resultado[atividadeId] = marco;
                }
            }
        }

        return resultado;
    }
}
