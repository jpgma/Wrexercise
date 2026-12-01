using Wrexercise.Infrastructure.Errors;

namespace Wrexercise.Features.Jogo;

/// <summary>Erros usados por duas ou mais operações do Jogo.</summary>
internal static class ErrosJogo
{
    public static IResult DadosInvalidos() => ApiProblem.Create(
        StatusCodes.Status400BadRequest,
        "DADOS_INVALIDOS",
        "Verifique os dados informados.");

    public static IResult FolhaInvalida() => ApiProblem.Create(
        StatusCodes.Status400BadRequest,
        "FOLHA_INVALIDA",
        "A folha de sprites precisa ser um PNG de 432×10800 px (ou 432×6192 e 432×4656, as versões anteriores), com até 1000 KB.");

    public static IResult AvatarNaoEncontrado() => ApiProblem.Create(
        StatusCodes.Status404NotFound,
        "AVATAR_NAO_ENCONTRADO",
        "Avatar não encontrado.");

    public static IResult MembroNaoEncontrado() => ApiProblem.Create(
        StatusCodes.Status404NotFound,
        "MEMBRO_NAO_ENCONTRADO",
        "Membro não encontrado.");

    public static IResult CartaInvalida() => ApiProblem.Create(
        StatusCodes.Status400BadRequest,
        "CARTA_INVALIDA",
        "Esta carta não está disponível.");

    public static IResult FusaoInvalida() => ApiProblem.Create(
        StatusCodes.Status400BadRequest,
        "FUSAO_INVALIDA",
        "A fusão junta duas Provocações diferentes.");

    public static IResult CartaNaoEncontrada() => ApiProblem.Create(
        StatusCodes.Status404NotFound,
        "CARTA_NAO_ENCONTRADA",
        "Carta não encontrada.");

    public static IResult DestinatarioForaDoJogo() => ApiProblem.Create(
        StatusCodes.Status409Conflict,
        "DESTINATARIO_FORA_DO_JOGO",
        "Esta pessoa não está no modo Jogo.");

    /// <summary>Com FADIGA, ninguém provoca (decisão 0089).</summary>
    public static IResult FadigaAtiva(int restantes) => ApiProblem.Create(
        StatusCodes.Status409Conflict,
        "FADIGA_ATIVA",
        restantes == 1
            ? "Quem não aguenta, não provoca: falta 1 treino pra recarregar."
            : $"Quem não aguenta, não provoca: faltam {restantes} treinos pra recarregar.");

    public static IResult JogadaNaoEncontrada() => ApiProblem.Create(
        StatusCodes.Status404NotFound,
        "JOGADA_NAO_ENCONTRADA",
        "Jogada não encontrada.");

    public static IResult ConvocacaoNaoEncontrada() => ApiProblem.Create(
        StatusCodes.Status404NotFound,
        "CONVOCACAO_NAO_ENCONTRADA",
        "Convocação não encontrada.");

    /// <summary>A pose do IMITA EU! é sempre da câmera do aplicativo (decisão 0094).</summary>
    public static IResult PoseSemCamera() => ApiProblem.Create(
        StatusCodes.Status400BadRequest,
        "POSE_SEM_CAMERA",
        "A foto da pose precisa ser tirada com a câmera do app.");

    public static IResult PoseForaDoPrazo() => ApiProblem.Create(
        StatusCodes.Status409Conflict,
        "POSE_FORA_DO_PRAZO",
        "A foto da pose vale até 30 minutos depois do fim de um treino desta Convocação.");

    public static IResult PoseJaEnviada() => ApiProblem.Create(
        StatusCodes.Status409Conflict,
        "POSE_JA_ENVIADA",
        "Este treino já tem uma foto da pose.");

    public static IResult PoseNaoEncontrada() => ApiProblem.Create(
        StatusCodes.Status404NotFound,
        "POSE_NAO_ENCONTRADA",
        "Este treino não tem foto da pose.");

    public static IResult PoseJaAvaliada() => ApiProblem.Create(
        StatusCodes.Status409Conflict,
        "POSE_JA_AVALIADA",
        "Você já avaliou esta pose.");

    public static IResult PoseEncerrada() => ApiProblem.Create(
        StatusCodes.Status409Conflict,
        "POSE_ENCERRADA",
        "A avaliação desta pose já terminou.");

    /// <summary>"A pose vale?" vem depois de avaliar o treino com 💪 ou 🤨.</summary>
    public static IResult AvalieOTreinoPrimeiro() => ApiProblem.Create(
        StatusCodes.Status409Conflict,
        "AVALIE_O_TREINO_PRIMEIRO",
        "Avalie o treino primeiro, depois a pose.");

    public static IResult VotacaoFechada() => ApiProblem.Create(
        StatusCodes.Status409Conflict,
        "VOTACAO_FECHADA",
        "A votação da melhor pose não está aberta.");

    public static IResult Limite(string codigo) => ApiProblem.Create(
        StatusCodes.Status409Conflict,
        codigo,
        codigo switch
        {
            LimitesJogada.ErroPar => "Você já tem uma carta aberta com esta pessoa.",
            LimitesJogada.ErroRecente => "Você já enviou uma carta para esta pessoa nas últimas 24 horas.",
            LimitesJogada.ErroEnviadas => "Você já tem 2 cartas enviadas esperando resposta ou atividade.",
            LimitesJogada.ErroRecebidas => "Esta pessoa já tem 2 cartas recebidas em aberto.",
            _ => "Não é possível jogar esta carta agora.",
        });

    public static CartaCatalogoResponse ToResponse(Carta carta) =>
        new(carta.Codigo, carta.Nome, carta.Tipo, carta.Preco, carta.Efeito);
}
