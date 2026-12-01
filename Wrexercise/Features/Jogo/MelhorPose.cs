namespace Wrexercise.Features.Jogo;

/// <summary>Um voto na melhor pose do IMITA EU!: de qualquer membro do grupo, numa foto do álbum.</summary>
internal sealed record VotoMelhorPose(Guid UsuarioId, Guid EvidenciaId);

/// <summary>Uma foto da pose com o resultado da avaliação.</summary>
internal sealed record PoseAvaliada(FotoPose Foto, ResultadoPose Resultado)
{
    public Guid UsuarioId => Foto.UsuarioId;

    public Guid EvidenciaId => Foto.EvidenciaId;
}

/// <summary>A votação da melhor pose, depois que o IMITA EU! encerra.</summary>
/// <param name="Votos">Os votos válidos que cada foto do álbum recebeu, pela evidência.</param>
/// <param name="Vencedores">Quem ganhou o bônus: vazio enquanto a votação está aberta ou sem votos.</param>
internal sealed record VotacaoMelhorPose(
    DateTimeOffset AbreEm,
    DateTimeOffset FechaEm,
    bool Aberta,
    IReadOnlyDictionary<Guid, int> Votos,
    IReadOnlyList<Guid> Vencedores,
    IReadOnlyList<VotoMelhorPose> Registrados)
{
    public bool IsVencedor(Guid usuarioId) => Vencedores.Contains(usuarioId);

    public Guid? GetVoto(Guid usuarioId) => Registrados.FirstOrDefault(v => v.UsuarioId == usuarioId)?.EvidenciaId;
}

/// <summary>
/// O fim do IMITA EU! (decisão 0094): o álbum com a foto de cada pessoa que cumpriu, e a votação da melhor pose.
/// A votação abre quando a Convocação encerra, dura 48 horas e precisa de 2 fotos ou mais. Cada membro do grupo
/// vota numa foto que não é a dele; quem empata em primeiro ganha +10 EN.
/// </summary>
internal static class MelhorPose
{
    public const int Bonus = 10;
    public const int MinimoFotos = 2;
    public static readonly TimeSpan Duracao = TimeSpan.FromHours(48);

    /// <summary>A foto de cada pessoa que cumpriu: a primeira pose aprovada num treino verificado.</summary>
    public static IReadOnlyList<PoseAvaliada> GetAlbum(
        ConvocacaoFatos fatos,
        IReadOnlyList<PoseAvaliada> poses,
        IReadOnlyList<ResultadoParticipante> resultados) =>
        resultados
            .Where(r => r.Situacao == SituacaoConvocacao.Concluida)
            .Select(r => poses
                .Where(p => p.UsuarioId == r.UsuarioId)
                .Select(p => (Pose: p, Atividade: AvaliacaoPose.ToAtividadeConvocacao(p.Foto, p.Resultado)))
                .Where(x => x.Atividade is { Situacao: "Verificada", VerificadaEm: not null })
                .OrderBy(x => x.Atividade.VerificadaEm)
                .Select(x => x.Pose)
                .FirstOrDefault())
            .OfType<PoseAvaliada>()
            .ToList();

    /// <summary>Quando a Convocação encerrou: no prazo, ou no último resultado final que veio depois.</summary>
    public static DateTimeOffset GetEncerradaEm(ConvocacaoFatos fatos, IReadOnlyList<ResultadoParticipante> resultados) =>
        resultados.Select(r => r.Em).OfType<DateTimeOffset>().Append(fatos.ExpiraEm).Max();

    /// <summary>A votação, se o álbum tem fotos suficientes. Só chame com a Convocação encerrada.</summary>
    public static VotacaoMelhorPose? GetVotacao(
        ConvocacaoFatos fatos,
        IReadOnlyList<PoseAvaliada> album,
        IReadOnlyList<ResultadoParticipante> resultados,
        DateTimeOffset agora)
    {
        if (album.Count < MinimoFotos)
        {
            return null;
        }

        var abre = GetEncerradaEm(fatos, resultados);
        var fecha = abre + Duracao;
        var registrados = fatos.VotosMelhorPose ?? [];
        var votos = album.ToDictionary(
            p => p.EvidenciaId,
            p => registrados.Count(v => v.EvidenciaId == p.EvidenciaId && v.UsuarioId != p.UsuarioId));

        IReadOnlyList<Guid> vencedores = [];
        var maximo = votos.Values.DefaultIfEmpty(0).Max();
        if (agora >= fecha && maximo > 0)
        {
            vencedores = album.Where(p => votos[p.EvidenciaId] == maximo).Select(p => p.UsuarioId).ToList();
        }

        return new VotacaoMelhorPose(abre, fecha, agora >= abre && agora < fecha, votos, vencedores, registrados);
    }
}
