using Npgsql;
using Wrexercise.Features.Usuarios.Contracts;

namespace Wrexercise.Features.Jogo;

/// <summary>SQL da vitrine de Enfeites, usado por mais de uma operação (docs/gamificacao.md §9.2).</summary>
internal static class Vitrines
{
    public static async Task<(string[] Vitrine, string[] Vistos)> LoadGuardadaAsync(
        NpgsqlConnection connection,
        Guid usuarioId,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "SELECT vitrine, enfeites_vistos FROM avatares WHERE usuario_id = $1",
            connection);
        command.Parameters.AddWithValue(usuarioId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken)
            ? (reader.GetFieldValue<string[]>(0), reader.GetFieldValue<string[]>(1))
            : ([], []);
    }

    public sealed record EstadoVitrine(
        IReadOnlyList<EnfeiteLiberado> Liberados,
        IReadOnlyList<string> Vitrine,
        IReadOnlyList<string> Novos,
        IReadOnlyList<EnfeiteBloqueado> Bloqueados,
        IReadOnlyList<ConquistaNovaResponse> ConquistasNovas,
        IReadOnlyDictionary<string, IReadOnlyList<NivelEnfeite>> Niveis);

    /// <summary>Os Enfeites liberados, a vitrine em vigor, o que a pessoa ainda não viu e o que falta liberar.</summary>
    public static async Task<EstadoVitrine> LoadEstadoAsync(
        NpgsqlConnection connection,
        Guid usuarioId,
        CancellationToken cancellationToken)
    {
        var progresso = await ConquistasDoUsuario.LoadProgressoAsync(connection, usuarioId, cancellationToken);
        var liberados = Enfeites.Liberados(progresso.Where(c => c.Liberada).Select(c => c.Codigo));
        var (guardada, vistos) = await LoadGuardadaAsync(connection, usuarioId, cancellationToken);
        var (vitrine, novos) = Enfeites.Resolver(liberados, guardada, vistos);
        var titulos = progresso.ToDictionary(c => c.Codigo, c => c.Titulo, StringComparer.Ordinal);
        var conquistasNovas = Enfeites.ConquistasNovas(liberados, vistos)
            .Select(e => new ConquistaNovaResponse(e.Conquista, titulos[e.Conquista], e.Codigo, e.Nome))
            .ToList();
        return new EstadoVitrine(liberados, vitrine, novos, Enfeites.Bloqueados(progresso), conquistasNovas, Enfeites.Niveis(progresso));
    }

    /// <summary>Guarda a vitrine e marca todos os Enfeites liberados, e o nível de cada um, como vistos.</summary>
    public static async Task SalvarAsync(
        NpgsqlConnection connection,
        Guid usuarioId,
        IReadOnlyList<string> vitrine,
        IReadOnlyList<EnfeiteLiberado> liberados,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("""
            INSERT INTO avatares (usuario_id, vitrine, enfeites_vistos) VALUES ($1, $2, $3)
            ON CONFLICT (usuario_id)
            DO UPDATE SET vitrine = EXCLUDED.vitrine, enfeites_vistos = EXCLUDED.enfeites_vistos, updated_at = now()
            """, connection);
        command.Parameters.AddWithValue(usuarioId);
        command.Parameters.AddWithValue(NpgsqlTypes.NpgsqlDbType.Array | NpgsqlTypes.NpgsqlDbType.Text, vitrine.ToArray());
        command.Parameters.AddWithValue(
            NpgsqlTypes.NpgsqlDbType.Array | NpgsqlTypes.NpgsqlDbType.Text,
            Enfeites.Vistos(liberados));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public static EnfeiteResponse ToResponse(EnfeiteLiberado enfeite) =>
        new(enfeite.Codigo, enfeite.Conquista, enfeite.Nome);

    public static EnfeiteLiberadoResponse ToResponse(EnfeiteLiberado enfeite, EstadoVitrine estado) =>
        new(enfeite.Codigo, enfeite.Conquista, enfeite.Nome, ToNiveis(enfeite.Codigo, estado));

    private static IReadOnlyList<NivelEnfeiteResponse> ToNiveis(string codigo, EstadoVitrine estado) =>
        estado.Niveis.TryGetValue(codigo, out var niveis)
            ? niveis
                .Select(n => new NivelEnfeiteResponse(
                    n.Conquista, n.Nome, n.TituloConquista, n.Descricao, n.Atual, n.Alvo, n.Liberada, n.Falta))
                .ToList()
            : [];

    public static EnfeiteBloqueadoResponse ToResponse(EnfeiteBloqueado enfeite, EstadoVitrine estado) =>
        new(
            enfeite.Codigo,
            enfeite.Conquista,
            enfeite.Nome,
            enfeite.TituloConquista,
            enfeite.Atual,
            enfeite.Alvo,
            enfeite.Falta,
            ToNiveis(enfeite.Codigo, estado));

    public static IReadOnlyList<EnfeiteResponse> ToResponses(
        IReadOnlyList<EnfeiteLiberado> liberados,
        IEnumerable<string> codigos) =>
        codigos
            .Select(codigo => liberados.FirstOrDefault(e => e.Codigo == codigo))
            .Where(e => e.Codigo is not null)
            .Select(ToResponse)
            .ToList();
}
