using Npgsql;
using Wrexercise.Infrastructure.Authentication;
using Wrexercise.Infrastructure.Errors;
using Wrexercise.Infrastructure.Json;

namespace Wrexercise.Features.Jogo;

/// <summary>Compra um Descanso na Loja (ADR 0104): modo Jogo, saldo e nenhum Descanso guardado.</summary>
internal static class ComprarDescanso
{
    public static async Task<IResult> HandleAsync(
        HttpContext context,
        NpgsqlDataSource dataSource,
        CancellationToken cancellationToken)
    {
        var usuarioId = context.GetSessaoAtual().UsuarioId;
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        // Duas compras ao mesmo tempo esperam uma pela outra: o saldo lido abaixo já inclui a anterior.
        await EstadoJogo.LockUsuariosAsync(connection, transaction, [usuarioId], cancellationToken);

        if (!await Descansos.IsModoJogoAsync(connection, transaction, usuarioId, cancellationToken))
        {
            return ApiProblem.Create(
                StatusCodes.Status409Conflict,
                "MODO_JOGO_NECESSARIO",
                "Ative o modo Jogo para comprar um Descanso.");
        }

        var estado = await EstadoJogo.LoadAsync(connection, transaction, usuarioId, cancellationToken);
        if (estado.DiasSeguidos?.Resultado.Guardados >= Descansos.MaxGuardados)
        {
            return ApiProblem.Create(
                StatusCodes.Status409Conflict,
                "DESCANSO_JA_GUARDADO",
                "Você já tem um Descanso guardado.");
        }

        if (estado.Saldo < Descansos.Preco)
        {
            return ApiProblem.Create(
                StatusCodes.Status409Conflict,
                "SALDO_INSUFICIENTE",
                "Você não tem Energia suficiente para o Descanso.");
        }

        await using (var insert = new NpgsqlCommand(
            "INSERT INTO descansos (usuario_id, origem, preco) VALUES ($1, 'Compra', $2)",
            connection,
            transaction))
        {
            insert.Parameters.AddWithValue(usuarioId);
            insert.Parameters.AddWithValue(Descansos.Preco);
            await insert.ExecuteNonQueryAsync(cancellationToken);
        }

        var depois = await EstadoJogo.LoadAsync(connection, transaction, usuarioId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Results.Json(
            Descansos.ToResponse(depois, modoJogo: true),
            AppJsonContext.Default.DescansoResponse,
            statusCode: StatusCodes.Status201Created);
    }
}
