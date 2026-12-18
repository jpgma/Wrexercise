using Npgsql;
using Wrexercise.Features.Usuarios.Contracts;

namespace Wrexercise.Features.Jogo;

/// <summary>
/// O Descanso da Loja (ADR 0104, docs/gamificacao.md §6.7): segura os dias seguidos num dia sem treino. Só no modo
/// Jogo, e a pessoa guarda no máximo 1. O uso é calculado na leitura (<see cref="SequenciaDias"/>).
/// </summary>
internal static class Descansos
{
    public const int Preco = 60;
    public const int MaxGuardados = 1;

    /// <summary>Os marcos de dias seguidos verificados que dão um Descanso grátis, com a origem gravada.</summary>
    private static readonly (int Dias, string Origem)[] MarcosGratis = [(7, "Marco7"), (30, "Marco30")];

    /// <summary>Se a pessoa está no modo Jogo, o único em que o Descanso existe.</summary>
    public static async Task<bool> IsModoJogoAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        Guid usuarioId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "SELECT modo_inicio = 'Jogo' FROM usuarios WHERE id = $1",
            connection,
            transaction);
        command.Parameters.AddWithValue(usuarioId);
        return await command.ExecuteScalarAsync(cancellationToken) is true;
    }

    /// <summary>
    /// Grava o Descanso grátis do primeiro marco alcançado que ainda não deu o seu, se a pessoa está no modo Jogo e
    /// tem vaga. Sem vaga, o marco espera: o Descanso chega quando a vaga abrir. Devolve se gravou.
    /// </summary>
    public static async Task<bool> GarantirGratisAsync(
        NpgsqlConnection connection,
        EstadoJogo estado,
        CancellationToken cancellationToken)
    {
        if (estado.DiasSeguidos is not { } dias
            || dias.Resultado.Guardados >= MaxGuardados
            || !await IsModoJogoAsync(connection, null, estado.UsuarioId, cancellationToken))
        {
            return false;
        }

        foreach (var (marco, origem) in MarcosGratis)
        {
            if (!dias.Resultado.Marcos.ContainsKey(marco))
            {
                continue;
            }

            await using var insert = new NpgsqlCommand("""
                INSERT INTO descansos (usuario_id, origem, preco)
                VALUES ($1, $2, 0)
                ON CONFLICT DO NOTHING
                """, connection);
            insert.Parameters.AddWithValue(estado.UsuarioId);
            insert.Parameters.AddWithValue(origem);
            if (await insert.ExecuteNonQueryAsync(cancellationToken) > 0)
            {
                return true;
            }
        }

        return false;
    }

    /// <param name="modoJogo">Fora do modo Jogo, a Loja não vende o Descanso.</param>
    public static DescansoResponse ToResponse(EstadoJogo estado, bool modoJogo)
    {
        var resultado = estado.DiasSeguidos?.Resultado ?? ResultadoDiasSeguidos.Vazio;
        var hoje = estado.DiasSeguidos?.Hoje ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var segunda = SequenciaDias.GetSegunda(hoje);
        return new DescansoResponse(
            Preco,
            resultado.Guardados,
            MaxGuardados,
            resultado.Descansos.Any(d => d >= segunda),
            modoJogo);
    }
}
