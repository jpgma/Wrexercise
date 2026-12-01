using Wrexercise.Features.Reacoes.Contracts;

namespace Wrexercise.Features.Jogo;

/// <summary>Um voto em "A pose vale?", de quem revisa o treino (decisão 0094). O voto não muda.</summary>
internal sealed record VotoPose(Guid UsuarioId, bool Vale, DateTimeOffset Em);

/// <summary>
/// A foto da pose de um treino no IMITA EU!, com os fatos do treino e da revisão. As situações são calculadas
/// em <see cref="AvaliacaoPose"/>.
/// </summary>
/// <param name="Atividade">O treino, como numa Convocação comum.</param>
/// <param name="EnviadaEm">Quando a foto virou a foto da pose.</param>
/// <param name="SubmittedAt">Quando o treino entrou na verificação.</param>
/// <param name="Revisores">Quantos revisam o treino.</param>
/// <param name="RejeitaramTreino">Quantos reagiram com Rejeitar: esses não avaliam a pose.</param>
internal sealed record FotoPose(
    Guid AtividadeId,
    Guid EvidenciaId,
    AtividadeConvocacao Atividade,
    DateTimeOffset EnviadaEm,
    DateTimeOffset SubmittedAt,
    int Revisores,
    int RejeitaramTreino,
    IReadOnlyList<VotoPose> Votos)
{
    public Guid UsuarioId => Atividade.UsuarioId;
}

/// <summary>O resultado da pose: <c>Pendente</c>, <c>Aprovada</c> ou <c>Recusada</c>, e quando ficou final.</summary>
internal sealed record ResultadoPose(string Situacao, DateTimeOffset? Em, int Vale, int NaoVale, int Necessarios);

/// <summary>
/// "A pose vale?" (decisão 0094): a mesma regra da rejeição do treino. A pose é recusada quando os votos
/// "Não vale" chegam ao limite de <see cref="LimitesRevisao.CalculateRejeicoesNecessarias"/>; é aprovada quando
/// todos que podem votar votaram, ou quando a janela de 48 horas fecha (o silêncio aprova). Sem revisores, a pose
/// é aprovada na hora.
/// </summary>
internal static class AvaliacaoPose
{
    public const string Pendente = "Pendente";
    public const string Aprovada = "Aprovada";
    public const string Recusada = "Recusada";

    /// <summary>
    /// Quanto tempo a foto da pose ainda vale: 30 minutos depois do fim do treino ou do registro, o que vier por
    /// último. Assim o "Já treinei" registrado mais tarde também tem a sua pose.
    /// </summary>
    public static readonly TimeSpan PrazoFoto = TimeSpan.FromMinutes(30);

    /// <summary>A folga antes do fim: o relógio do aparelho e o do servidor não batem exatamente.</summary>
    public static readonly TimeSpan FolgaAntesDoFim = TimeSpan.FromMinutes(5);

    /// <summary>
    /// A folga depois do prazo para marcar a foto como a pose: o envio da foto e a marcação são duas chamadas.
    /// A falha por falta da pose só acontece depois dela.
    /// </summary>
    public static readonly TimeSpan FolgaEnvio = TimeSpan.FromMinutes(5);

    /// <summary>Quanto tempo a pessoa tem para refazer a pose recusada, no mesmo treino.</summary>
    public static readonly TimeSpan PrazoRefazer = TimeSpan.FromHours(24);

    /// <summary>Quantas fotos da pose um treino pode ter: a primeira e uma refeita.</summary>
    public const int MaximoFotosPorTreino = 2;

    /// <summary>Até quando o treino aceita a primeira foto da pose: 30 minutos depois do fim ou do registro.</summary>
    public static DateTimeOffset GetPrazoFoto(DateTimeOffset fimTreino, DateTimeOffset registradoEm) =>
        (fimTreino > registradoEm ? fimTreino : registradoEm) + PrazoFoto;

    /// <summary>Se a foto da pose chegou dentro do prazo do treino.</summary>
    public static bool IsNoPrazo(DateTimeOffset fimTreino, DateTimeOffset registradoEm, DateTimeOffset enviadaEm) =>
        enviadaEm >= fimTreino - FolgaAntesDoFim && enviadaEm <= GetPrazoFoto(fimTreino, registradoEm);

    /// <summary>Se a foto refeita chegou depois da recusa e dentro das 24 horas.</summary>
    public static bool IsNoPrazoRefazer(DateTimeOffset recusadaEm, DateTimeOffset enviadaEm) =>
        enviadaEm >= recusadaEm && enviadaEm <= recusadaEm + PrazoRefazer;

    public static ResultadoPose Avaliar(FotoPose foto, DateTimeOffset agora)
    {
        var necessarios = LimitesRevisao.CalculateRejeicoesNecessarias(foto.Revisores);
        var vale = foto.Votos.Count(v => v.Vale);
        var naoVale = foto.Votos.Where(v => !v.Vale).OrderBy(v => v.Em).ToList();
        var limite = foto.Revisores == 0 ? 0 : necessarios;

        if (foto.Revisores == 0)
        {
            return new ResultadoPose(Aprovada, foto.EnviadaEm, 0, 0, limite);
        }

        if (naoVale.Count >= necessarios)
        {
            return new ResultadoPose(Recusada, naoVale[necessarios - 1].Em, vale, naoVale.Count, limite);
        }

        // Quem rejeitou o treino não avalia a pose: todos os outros votaram, a pose está aprovada.
        var podemVotar = Math.Max(0, foto.Revisores - foto.RejeitaramTreino);
        if (foto.Votos.Count >= podemVotar)
        {
            var ultimo = foto.Votos.Select(v => v.Em).DefaultIfEmpty(foto.EnviadaEm).Max();
            return new ResultadoPose(Aprovada, ultimo, vale, naoVale.Count, limite);
        }

        var fecha = GetJanelaFechaEm(foto);
        return agora >= fecha
            ? new ResultadoPose(Aprovada, fecha, vale, naoVale.Count, limite)
            : new ResultadoPose(Pendente, null, vale, naoVale.Count, limite);
    }

    /// <summary>A janela da pose: 48 horas desde o que veio por último, o envio do treino ou o da foto.</summary>
    public static DateTimeOffset GetJanelaFechaEm(FotoPose foto) =>
        (foto.SubmittedAt > foto.EnviadaEm ? foto.SubmittedAt : foto.EnviadaEm) + LimitesRevisao.DuracaoJanela;

    // As situações da pose de cada treino de quem participa.
    public const string SemPose = "SemPose";
    public const string PoseFaltou = "PoseFaltou";
    public const string Refazer = "Refazer";

    /// <summary>
    /// A pose de cada treino da pessoa no IMITA EU! (decisão 0094): todo treino que começou no prazo da Convocação
    /// e foi registrado antes do fim dele precisa da foto da pose, desde que a pessoa entrou. Um treino de antes do
    /// "Tô dentro!" só entra se tem a foto da pose. Treinos rejeitados, anulados ou ainda ao vivo ficam de fora.
    /// </summary>
    public static IReadOnlyList<TreinoPose> AvaliarTreinos(
        ConvocacaoFatos fatos,
        ParticipanteConvocacao participante,
        IReadOnlyList<PoseAvaliada> poses,
        DateTimeOffset agora)
    {
        DateTimeOffset? entrou = participante.Decisao == SituacaoConvocacao.DecisaoAceita
            ? participante.DecididaEm
            : null;
        var treinos = new List<TreinoPose>();
        foreach (var atividade in fatos.Atividades.Where(a => a.UsuarioId == participante.UsuarioId))
        {
            if (atividade.Situacao is "Rejeitada" or "Anulada" or "EmAndamento"
                || atividade.SubmittedAt is not { } registrada
                || registrada >= fatos.ExpiraEm)
            {
                continue;
            }

            var fotos = poses
                .Where(p => p.Foto.AtividadeId == atividade.AtividadeId)
                .OrderBy(p => p.Foto.EnviadaEm)
                .ToList();
            if (fotos.Count == 0 && (entrou is not { } e || registrada < e))
            {
                continue;
            }

            treinos.Add(AvaliarTreino(atividade, registrada, fotos, agora));
        }

        return treinos;
    }

    private static TreinoPose AvaliarTreino(
        AtividadeConvocacao atividade,
        DateTimeOffset registrada,
        List<PoseAvaliada> fotos,
        DateTimeOffset agora)
    {
        if (fotos.Count == 0)
        {
            var prazo = GetPrazoFoto(atividade.FimEm ?? registrada, registrada);
            var falha = prazo + FolgaEnvio;
            return agora < falha
                ? new TreinoPose(atividade, SemPose, null, prazo)
                : new TreinoPose(atividade, PoseFaltou, null, null, FalhouEm: falha);
        }

        var ultima = fotos[^1];
        switch (ultima.Resultado.Situacao)
        {
            case Pendente:
                return new TreinoPose(atividade, Pendente, ultima, null);
            case Aprovada:
                // A pose aprovada só cumpre com o treino verificado, no instante do último dos dois.
                DateTimeOffset? cumprido = atividade is { Situacao: "Verificada", VerificadaEm: { } verificada }
                    ? (verificada > ultima.Resultado.Em!.Value ? verificada : ultima.Resultado.Em)
                    : null;
                return new TreinoPose(atividade, Aprovada, ultima, null, cumprido);
        }

        var recusadaEm = ultima.Resultado.Em!.Value;
        if (fotos.Count >= MaximoFotosPorTreino)
        {
            return new TreinoPose(atividade, Recusada, ultima, null, FalhouEm: recusadaEm);
        }

        var refazerAte = recusadaEm + PrazoRefazer;
        var limite = refazerAte + FolgaEnvio;
        return agora < limite
            ? new TreinoPose(atividade, Refazer, ultima, refazerAte)
            : new TreinoPose(atividade, Recusada, ultima, null, FalhouEm: limite);
    }
}

/// <summary>A pose de um treino de quem participa do IMITA EU!.</summary>
/// <param name="Situacao">
/// <c>SemPose</c> (ainda dá para mandar), <c>PoseFaltou</c>, <c>Pendente</c>, <c>Aprovada</c>, <c>Refazer</c>
/// (recusada, ainda dá para refazer) ou <c>Recusada</c>.
/// </param>
/// <param name="Pose">A última foto da pose do treino, se houver.</param>
/// <param name="PrazoEm">Até quando dá para mandar a pose (<c>SemPose</c>) ou refazer (<c>Refazer</c>).</param>
/// <param name="CumpridoEm">Quando o treino cumpriu: pose aprovada e treino verificado.</param>
/// <param name="FalhouEm">Quando a falta da pose ou a recusa fez a Convocação falhar.</param>
internal sealed record TreinoPose(
    AtividadeConvocacao Atividade,
    string Situacao,
    PoseAvaliada? Pose,
    DateTimeOffset? PrazoEm,
    DateTimeOffset? CumpridoEm = null,
    DateTimeOffset? FalhouEm = null)
{
    public Guid AtividadeId => Atividade.AtividadeId;

    public Guid UsuarioId => Atividade.UsuarioId;
}
