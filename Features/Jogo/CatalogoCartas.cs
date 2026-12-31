using Wrexercise.Features.Atividades.Contracts;
using Wrexercise.Infrastructure.FeatureFlags;

namespace Wrexercise.Features.Jogo;

internal static class TipoCarta
{
    public const string Provocacao = "Provocacao";
    public const string Resposta = "Resposta";

    /// <summary>Vale para o grupo inteiro, não para uma pessoa (decisão 0091).</summary>
    public const string Global = "Global";
}

internal static class CodigoCarta
{
    public const string Mais10Min = "Mais10Min";
    public const string Mais20Min = "Mais20Min";
    public const string Variedade = "Variedade";
    public const string FimDeSemana = "FimDeSemana";
    public const string AntesDas8 = "AntesDas8";

    /// <summary>Um treino que começa a partir das 18h e termina até a meia-noite (decisão 0102).</summary>
    public const string DepoisDas18 = "DepoisDas18";

    /// <summary>Quem joga escolhe o tipo do próximo treino de quem recebe (decisão 0093).</summary>
    public const string VoceVaiDe = "VoceVaiDe";
    public const string DesafioDuplo = "DesafioDuplo";
    public const string Aposta = "Aposta";
    public const string PrazoExtra = "PrazoExtra";
    public const string MudancaDePlanos = "MudancaDePlanos";

    /// <summary>Aceita a VOCÊ VAI DE… trocando o tipo escolhido por outro (decisão 0093).</summary>
    public const string Contraproposta = "Contraproposta";
    public const string TodoMundo = "TodoMundo";

    /// <summary>O anfitrião tira uma foto fazendo uma pose, e a galera imita depois de um treino (decisão 0094).</summary>
    public const string ImitaEu = "ImitaEu";
}

internal sealed record Carta(string Codigo, string Nome, string Tipo, int Preco, string Efeito);

/// <summary>
/// O catálogo fica no código, sem tabela (docs/gamificacao.md §6.1). O efeito é o texto curto que a interface
/// mostra; a regra exata de cada carta está na documentação.
/// </summary>
internal static class CatalogoCartas
{
    public static readonly IReadOnlyList<Carta> Todas =
    [
        new(CodigoCarta.Mais10Min, "+10 MIN", TipoCarta.Provocacao, 30,
            "Num mesmo dia, treinar 10 min a mais que o mínimo do tipo de treino."),
        new(CodigoCarta.Mais20Min, "+20 MIN", TipoCarta.Provocacao, 45,
            "Num mesmo dia, treinar 20 min a mais que o mínimo do tipo de treino."),
        new(CodigoCarta.Variedade, "VARIEDADE", TipoCarta.Provocacao, 35,
            "Um treino de outro tipo: não vale repetir o do último treino."),
        new(CodigoCarta.FimDeSemana, "FIM DE SEMANA", TipoCarta.Provocacao, 35,
            "Um treino no sábado ou no domingo."),
        new(CodigoCarta.AntesDas8, "ANTES DAS 8", TipoCarta.Provocacao, 40,
            "Um treino que termine até as 8h."),
        new(CodigoCarta.DepoisDas18, "DEPOIS DAS 18", TipoCarta.Provocacao, 40,
            "Um treino que comece depois das 18h e termine até a meia-noite."),
        new(CodigoCarta.VoceVaiDe, "VOCÊ VAI DE…", TipoCarta.Provocacao, 50,
            "Você escolhe o tipo do próximo treino do colega."),
        new(CodigoCarta.DesafioDuplo, "DESAFIO DUPLO", TipoCarta.Resposta, 40,
            "Você aceita e devolve o mesmo desafio pra quem mandou."),
        new(CodigoCarta.Aposta, "APOSTA", TipoCarta.Resposta, 25,
            "Você aceita valendo o dobro. Se não cumprir, a APOSTA se perde."),
        new(CodigoCarta.PrazoExtra, "PRAZO EXTRA", TipoCarta.Resposta, 20,
            "Você aceita com 24 horas a mais de prazo."),
        new(CodigoCarta.MudancaDePlanos, "MUDANÇA DE PLANOS", TipoCarta.Resposta, 25,
            "Você aceita, mas troca o objetivo por outro do mesmo nível."),
        new(CodigoCarta.Contraproposta, "CONTRAPROPOSTA", TipoCarta.Resposta, 20,
            "Contra a VOCÊ VAI DE…: você aceita, mas escolhe outro tipo de treino."),
        new(CodigoCarta.TodoMundo, "TODO MUNDO", TipoCarta.Global, 150,
            "Essa semana todo mundo vai de um treino que você escolhe. Quem cumprir ganha +30 EN."),
        new(CodigoCarta.ImitaEu, "IMITA EU!", TipoCarta.Global, 120,
            "Você faz uma pose na foto, e a galera imita em todo dia de treino. Quem acertar todas ganha +30 EN."),
    ];

    public static Carta? Find(string? codigo) => Todas.FirstOrDefault(c => c.Codigo == codigo);

    /// <summary>O TODO MUNDO só aparece, só se compra e só se joga com a flag TodoMundo ligada (decisão 0092).</summary>
    public static bool IsLiberada(Carta carta, FeatureFlagsOptions flags) =>
        carta.Codigo != CodigoCarta.TodoMundo || flags.TodoMundo;

    public static bool IsDuracao(string codigo) => codigo is CodigoCarta.Mais10Min or CodigoCarta.Mais20Min;

    /// <summary>O bônus de quem cumpre uma Fusão, em % da soma dos preços das duas cartas (decisão 0070).</summary>
    public const int BonusFusaoPorCento = 20;

    /// <summary>Uma Fusão junta duas Provocações diferentes numa Jogada só (decisão 0070).</summary>
    /// <remarks>
    /// VOCÊ VAI DE… e VARIEDADE se contradizem e não se fundem (decisão 0093). ANTES DAS 8 e DEPOIS DAS 18 também
    /// não: nenhum treino cabe nas duas janelas (decisão 0102).
    /// </remarks>
    public static bool PodeFundir(Carta a, Carta b) =>
        a.Tipo == TipoCarta.Provocacao && b.Tipo == TipoCarta.Provocacao && a.Codigo != b.Codigo
        && !(IsPar(a, b, CodigoCarta.VoceVaiDe, CodigoCarta.Variedade))
        && !(IsPar(a, b, CodigoCarta.AntesDas8, CodigoCarta.DepoisDas18));

    private static bool IsPar(Carta a, Carta b, string x, string y) =>
        (a.Codigo == x && b.Codigo == y) || (a.Codigo == y && b.Codigo == x);

    /// <summary>Se a Jogada pede um tipo de treino escolhido: tem a VOCÊ VAI DE…, sozinha ou numa Fusão.</summary>
    public static bool ExigeTipo(string codigo, string? codigoFusao) =>
        codigo == CodigoCarta.VoceVaiDe || codigoFusao == CodigoCarta.VoceVaiDe;

    /// <summary>
    /// Os tipos que se podem escolher para alguém, na VOCÊ VAI DE… e na Convocação: todos, menos os genéricos demais
    /// para um objetivo comum (<c>Outro</c> e <c>Esporte</c>).
    /// </summary>
    public static readonly IReadOnlyList<string> TiposEscolhiveis =
    [
        TipoAtividade.Musculacao,
        TipoAtividade.Corrida,
        TipoAtividade.Caminhada,
        TipoAtividade.Ciclismo,
        TipoAtividade.Natacao,
        TipoAtividade.Futebol,
        TipoAtividade.Volei,
        TipoAtividade.Luta,
        TipoAtividade.Yoga,
        TipoAtividade.Calistenia,
    ];

    /// <summary>
    /// Os objetivos que a MUDANÇA DE PLANOS pode pôr no lugar de uma Provocação: os da mesma faixa de preço
    /// (decisão 0036).
    /// </summary>
    public static IReadOnlyList<string> GetEquivalentes(string codigo) => codigo switch
    {
        CodigoCarta.Mais10Min => [CodigoCarta.Variedade, CodigoCarta.FimDeSemana],
        CodigoCarta.Variedade => [CodigoCarta.Mais10Min, CodigoCarta.FimDeSemana],
        CodigoCarta.FimDeSemana => [CodigoCarta.Mais10Min, CodigoCarta.Variedade],
        CodigoCarta.Mais20Min => [CodigoCarta.AntesDas8, CodigoCarta.DepoisDas18],
        CodigoCarta.AntesDas8 => [CodigoCarta.Mais20Min, CodigoCarta.DepoisDas18],
        CodigoCarta.DepoisDas18 => [CodigoCarta.Mais20Min, CodigoCarta.AntesDas8],
        _ => [],
    };

    /// <summary>Os minutos a mais sobre a duração mínima do desafio, nas cartas de duração.</summary>
    public static int GetMinutosExtras(string codigo) => codigo switch
    {
        CodigoCarta.Mais10Min => 10,
        CodigoCarta.Mais20Min => 20,
        _ => 0,
    };
}
