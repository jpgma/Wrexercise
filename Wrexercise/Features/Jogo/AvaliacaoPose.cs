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
    public const string DiaComPose = "DiaComPose";

    /// <summary>
    /// A pose de cada dia de treino da pessoa no IMITA EU! (decisões 0094 e 0098): cada dia com treino precisa de
    /// uma pose aprovada, em qualquer treino do dia. Entra o treino que começou no prazo da Convocação e foi
    /// registrado antes do fim dele, desde que a pessoa entrou; o de antes do "Tô dentro!" só entra se tem a foto
    /// da pose. Treinos rejeitados, anulados ou ainda ao vivo ficam de fora. No dia em que convocou, o anfitrião
    /// já tem a pose: a foto de referência.
    /// </summary>
    public static PosesParticipante AvaliarTreinos(
        ConvocacaoFatos fatos,
        ParticipanteConvocacao participante,
        IReadOnlyList<PoseAvaliada> poses,
        DateTimeOffset agora)
    {
        DateTimeOffset? entrou = participante.Decisao == SituacaoConvocacao.DecisaoAceita
            ? participante.DecididaEm
            : null;
        var elegiveis = new List<TreinoDoDia>();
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

            elegiveis.Add(new TreinoDoDia(atividade, registrada, fotos));
        }

        var treinos = new List<TreinoPose>();
        var dias = new List<DiaPose>();
        foreach (var doDia in elegiveis.GroupBy(t => t.Atividade.Dia).OrderBy(g => g.Key))
        {
            var referencia = participante.UsuarioId == fatos.AnfitriaoId && doDia.Key == fatos.DiaReferencia;
            var dia = AvaliarDia(fatos, participante.UsuarioId, doDia.OrderBy(t => t.Registrada).ToList(), referencia, agora);
            treinos.AddRange(dia.Treinos);
            dias.Add(dia.Dia);
        }

        return new PosesParticipante(treinos, dias);
    }

    private sealed record TreinoDoDia(AtividadeConvocacao Atividade, DateTimeOffset Registrada, List<PoseAvaliada> Fotos);

    /// <summary>O treino avaliado sozinho, e quando ele deixou de poder dar a pose do dia.</summary>
    private sealed record TreinoAvaliado(TreinoPose Treino, DateTimeOffset? SemChanceEm);

    /// <summary>
    /// Um dia de treino. A pose em avaliação ou aprovada de um treino vale para o dia todo. O dia só falha quando
    /// acaba e nenhum treino dele ainda pode dar a pose; um treino registrado depois disso não entra.
    /// </summary>
    private static (List<TreinoPose> Treinos, DiaPose Dia) AvaliarDia(
        ConvocacaoFatos fatos,
        Guid usuarioId,
        List<TreinoDoDia> doDia,
        bool referencia,
        DateTimeOffset agora)
    {
        var fim = doDia[0].Atividade.FimDoDia is { } f && f < fatos.ExpiraEm ? f : fatos.ExpiraEm;
        var avaliados = new List<TreinoAvaliado>();
        foreach (var treino in doDia)
        {
            if (!referencia && GetFalha(avaliados, fim, agora) is { } falhou && treino.Registrada >= falhou)
            {
                break;
            }

            avaliados.Add(AvaliarTreino(treino.Atividade, treino.Registrada, treino.Fotos, agora));
        }

        var coberto = referencia || avaliados.Any(a => a.Treino.Situacao is Pendente or Aprovada);
        var falha = referencia ? null : GetFalha(avaliados, fim, agora);
        var treinos = avaliados
            .Select(a => a.Treino switch
            {
                // O treino sem foto num dia que já tem a pose não precisa de outra.
                { Pose: null } t when coberto => t with { Situacao = DiaComPose, PrazoEm = null },
                // A pose desse treino não veio, mas outro treino do dia ainda pode trazê-la.
                { Situacao: PoseFaltou } t when falha is null && agora < fim => t with { PrazoEm = fim },
                var t => t,
            })
            .ToList();

        // Cumpre com a pose aprovada num treino verificado; no dia da referência, com um treino verificado.
        var cumprido = referencia
            ? avaliados
                .Where(a => a.Treino.Atividade is { Situacao: "Verificada", VerificadaEm: not null })
                .Select(a => a.Treino.Atividade.VerificadaEm)
                .Min()
            : avaliados.Select(a => a.Treino.CumpridoEm).Min();
        return (treinos, new DiaPose(usuarioId, doDia[0].Atividade.Dia, coberto, cumprido, falha));
    }

    /// <summary>Quando o dia falhou: acabou, e todos os treinos dele ficaram sem chance de dar a pose.</summary>
    private static DateTimeOffset? GetFalha(List<TreinoAvaliado> avaliados, DateTimeOffset fim, DateTimeOffset agora)
    {
        if (avaliados.Count == 0 || avaliados.Any(a => a.SemChanceEm is null))
        {
            return null;
        }

        var ultima = avaliados.Max(a => a.SemChanceEm!.Value);
        var falha = ultima > fim ? ultima : fim;
        return agora >= falha ? falha : null;
    }

    private static TreinoAvaliado AvaliarTreino(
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
                ? new TreinoAvaliado(new TreinoPose(atividade, SemPose, null, prazo), null)
                : new TreinoAvaliado(new TreinoPose(atividade, PoseFaltou, null, null), falha);
        }

        var ultima = fotos[^1];
        switch (ultima.Resultado.Situacao)
        {
            case Pendente:
                return new TreinoAvaliado(new TreinoPose(atividade, Pendente, ultima, null), null);
            case Aprovada:
                // A pose aprovada só cumpre com o treino verificado, no instante do último dos dois.
                DateTimeOffset? cumprido = atividade is { Situacao: "Verificada", VerificadaEm: { } verificada }
                    ? (verificada > ultima.Resultado.Em!.Value ? verificada : ultima.Resultado.Em)
                    : null;
                return new TreinoAvaliado(new TreinoPose(atividade, Aprovada, ultima, null, cumprido), null);
        }

        var recusadaEm = ultima.Resultado.Em!.Value;
        if (fotos.Count >= MaximoFotosPorTreino)
        {
            return new TreinoAvaliado(new TreinoPose(atividade, Recusada, ultima, null), recusadaEm);
        }

        var refazerAte = recusadaEm + PrazoRefazer;
        var limite = refazerAte + FolgaEnvio;
        return agora < limite
            ? new TreinoAvaliado(new TreinoPose(atividade, Refazer, ultima, refazerAte), null)
            : new TreinoAvaliado(new TreinoPose(atividade, Recusada, ultima, null), limite);
    }
}

/// <summary>A pose de um treino de quem participa do IMITA EU!.</summary>
/// <param name="Situacao">
/// <c>SemPose</c> (ainda dá para mandar), <c>PoseFaltou</c>, <c>Pendente</c>, <c>Aprovada</c>, <c>Refazer</c>
/// (recusada, ainda dá para refazer), <c>Recusada</c> ou <c>DiaComPose</c> (sem foto, mas o dia já tem a pose).
/// </param>
/// <param name="Pose">A última foto da pose do treino, se houver.</param>
/// <param name="PrazoEm">
/// Até quando dá para mandar a pose (<c>SemPose</c>) ou refazer (<c>Refazer</c>); em <c>PoseFaltou</c>, o fim do
/// dia, enquanto outro treino ainda pode trazer a pose.
/// </param>
/// <param name="CumpridoEm">Quando o treino cumpriu: pose aprovada e treino verificado.</param>
internal sealed record TreinoPose(
    AtividadeConvocacao Atividade,
    string Situacao,
    PoseAvaliada? Pose,
    DateTimeOffset? PrazoEm,
    DateTimeOffset? CumpridoEm = null)
{
    public Guid AtividadeId => Atividade.AtividadeId;

    public Guid UsuarioId => Atividade.UsuarioId;
}

/// <summary>Um dia de treino de quem participa do IMITA EU! (decisão 0098).</summary>
/// <param name="Coberto">O dia já tem a pose: em avaliação, aprovada ou a referência do anfitrião.</param>
/// <param name="CumpridoEm">Quando o dia cumpriu: pose aprovada num treino verificado.</param>
/// <param name="FalhouEm">Quando o dia acabou sem pose, o que faz a Convocação falhar.</param>
internal sealed record DiaPose(
    Guid UsuarioId,
    DateOnly Dia,
    bool Coberto,
    DateTimeOffset? CumpridoEm,
    DateTimeOffset? FalhouEm);

/// <summary>Os treinos e os dias de uma pessoa no IMITA EU!.</summary>
internal sealed record PosesParticipante(IReadOnlyList<TreinoPose> Treinos, IReadOnlyList<DiaPose> Dias);
