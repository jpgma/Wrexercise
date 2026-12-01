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

    /// <summary>Quanto tempo depois do fim do treino a foto da pose ainda vale.</summary>
    public static readonly TimeSpan PrazoFoto = TimeSpan.FromMinutes(30);

    /// <summary>A folga antes do fim: o relógio do aparelho e o do servidor não batem exatamente.</summary>
    public static readonly TimeSpan FolgaAntesDoFim = TimeSpan.FromMinutes(5);

    /// <summary>Se a foto foi enviada logo depois do fim do treino.</summary>
    public static bool IsNoPrazo(DateTimeOffset fimTreino, DateTimeOffset enviadaEm) =>
        enviadaEm >= fimTreino - FolgaAntesDoFim && enviadaEm <= fimTreino + PrazoFoto;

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

    /// <summary>
    /// O treino com a pose, do ponto de vista da Convocação: só conta verificado e com a pose aprovada, e a pose
    /// recusada tira o treino da disputa, como uma rejeição. Assim <see cref="SituacaoConvocacao"/> não muda.
    /// </summary>
    public static AtividadeConvocacao ToAtividadeConvocacao(FotoPose foto, ResultadoPose pose)
    {
        var atividade = foto.Atividade;
        if (!SituacaoConvocacao.IsViva(atividade))
        {
            // O treino já saiu da disputa (rejeitado ou anulado): a pose não muda nada.
            return atividade;
        }

        return pose.Situacao switch
        {
            Recusada => atividade with { Situacao = "Rejeitada", VerificadaEm = null, ResolvidaEm = pose.Em },
            Pendente when atividade.Situacao == "Verificada" =>
                atividade with { Situacao = "AguardandoFeedback", VerificadaEm = null },
            Aprovada when atividade is { Situacao: "Verificada", VerificadaEm: { } verificada } =>
                atividade with { VerificadaEm = verificada > pose.Em!.Value ? verificada : pose.Em },
            _ => atividade,
        };
    }
}
