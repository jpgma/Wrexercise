namespace Wrexercise.Features.Usuarios.Contracts;

/// <summary>
/// Os dias seguidos de uma pessoa (ADR 0103 e 0104), calculados na leitura.
/// </summary>
/// <param name="DiasSeguidos">
/// A sequência atual do calendário: dias com treino não rejeitado (pendente conta), ligados pelos Descansos.
/// </param>
/// <param name="Descansos">Os dias sem treino que um Descanso cobriu, em ordem.</param>
/// <param name="Guardados">Quantos Descansos a pessoa ainda tem, sem uso.</param>
/// <param name="MelhorVerificado">
/// A maior sequência da história só com dias de treino <c>Verificada</c>, ligados pelos mesmos Descansos. É a
/// que rende Energia e conquistas.
/// </param>
/// <param name="Marcos">
/// O dia em que a sequência verificada chegou pela primeira vez a cada marco de <see cref="SequenciaDias.Marcos"/>.
/// </param>
internal sealed record ResultadoDiasSeguidos(
    int DiasSeguidos,
    IReadOnlyList<DateOnly> Descansos,
    int Guardados,
    int MelhorVerificado,
    IReadOnlyDictionary<int, DateOnly> Marcos)
{
    public static readonly ResultadoDiasSeguidos Vazio = new(0, [], 0, 0, new Dictionary<int, DateOnly>());
}

/// <summary>
/// A regra dos dias seguidos (ADR 0103 e 0104). Hoje sem treino ainda não quebra a sequência: ela conta a partir
/// de ontem, porque o dia ainda não acabou.
/// <para>
/// Um Descanso cobre um dia D sem treino quando a sequência até D-1 tem pelo menos
/// <see cref="MinimoParaDescanso"/> dias com treino, a semana de D (segunda a domingo) ainda não usou um, a pessoa
/// já tinha o Descanso até o fim de D+1 (dá para comprar hoje e salvar ontem) e D+1 tem treino ou é hoje. Dois dias
/// seguidos sem treino quebram a sequência, e o Descanso de D volta. O dia do Descanso liga a sequência, mas não
/// soma.
/// </para>
/// </summary>
internal static class SequenciaDias
{
    public const int MinimoParaDescanso = 3;

    /// <summary>Os marcos dos dias seguidos verificados: Energia (7, 14, 30) e conquistas (7, 30, 100).</summary>
    public static readonly int[] Marcos = [7, 14, 30, 100];

    /// <param name="dias">Os dias com treino não rejeitado, com <c>true</c> quando algum treino do dia está verificado.</param>
    /// <param name="descansosObtidos">O dia em que cada Descanso foi obtido, no mesmo fuso de <paramref name="hoje"/>.</param>
    public static ResultadoDiasSeguidos Calcular(
        IReadOnlyDictionary<DateOnly, bool> dias,
        IReadOnlyList<DateOnly> descansosObtidos,
        DateOnly hoje)
    {
        var comTreino = dias.Keys.Where(d => d <= hoje).ToHashSet();
        var disponiveis = descansosObtidos.Order().ToList();
        if (comTreino.Count == 0)
        {
            return ResultadoDiasSeguidos.Vazio with { Guardados = disponiveis.Count(d => d <= hoje) };
        }

        var descansos = new List<DateOnly>();
        var semanasComDescanso = new HashSet<DateOnly>();
        var sequencia = 0;
        for (var dia = comTreino.Min(); dia <= hoje; dia = dia.AddDays(1))
        {
            if (comTreino.Contains(dia))
            {
                sequencia++;
                continue;
            }

            if (dia == hoje)
            {
                break;
            }

            var seguinte = dia.AddDays(1);
            var indice = disponiveis.FindIndex(obtido => obtido <= seguinte);
            if (sequencia >= MinimoParaDescanso
                && indice >= 0
                && (comTreino.Contains(seguinte) || seguinte == hoje)
                && semanasComDescanso.Add(GetSegunda(dia)))
            {
                disponiveis.RemoveAt(indice);
                descansos.Add(dia);
                continue;
            }

            sequencia = 0;
        }

        var (melhor, marcos) = CalcularVerificados(dias, descansos.ToHashSet(), hoje);
        return new ResultadoDiasSeguidos(sequencia, descansos, disponiveis.Count(d => d <= hoje), melhor, marcos);
    }

    /// <summary>
    /// A sequência de um grupo só (página do membro): os treinos do grupo, ligados pelos Descansos que a conta de
    /// todos os grupos já usou. Ficam só os Descansos entre dois dias do grupo (ou entre um dia dele e hoje), para não
    /// revelar treinos de outros grupos.
    /// </summary>
    /// <param name="dias">Os dias com treino não rejeitado no grupo.</param>
    /// <param name="descansosUsados">Os <see cref="ResultadoDiasSeguidos.Descansos"/> de todos os grupos.</param>
    public static (int DiasSeguidos, IReadOnlyList<DateOnly> Descansos) CalcularDoGrupo(
        IReadOnlyDictionary<DateOnly, bool> dias,
        IReadOnlyList<DateOnly> descansosUsados,
        DateOnly hoje)
    {
        var descansos = descansosUsados
            .Where(d => d < hoje
                && dias.ContainsKey(d.AddDays(-1))
                && (dias.ContainsKey(d.AddDays(1)) || d.AddDays(1) == hoje))
            .ToList();

        var sequencia = 0;
        for (var dia = dias.ContainsKey(hoje) ? hoje : hoje.AddDays(-1); ; dia = dia.AddDays(-1))
        {
            if (dias.ContainsKey(dia))
            {
                sequencia++;
            }
            else if (!descansos.Contains(dia))
            {
                return (sequencia, descansos);
            }
        }
    }

    /// <summary>A segunda-feira da semana de <paramref name="dia"/>.</summary>
    public static DateOnly GetSegunda(DateOnly dia) => dia.AddDays(-(((int)dia.DayOfWeek + 6) % 7));

    /// <summary>
    /// A maior sequência só com dias verificados, ligados pelos Descansos já usados, e o primeiro dia de cada marco.
    /// Um dia só com treino pendente quebra essa sequência até ser verificado.
    /// </summary>
    private static (int Melhor, Dictionary<int, DateOnly> Marcos) CalcularVerificados(
        IReadOnlyDictionary<DateOnly, bool> dias,
        HashSet<DateOnly> descansos,
        DateOnly hoje)
    {
        var verificados = dias.Where(d => d.Value && d.Key <= hoje).Select(d => d.Key).ToHashSet();
        var marcos = new Dictionary<int, DateOnly>();
        if (verificados.Count == 0)
        {
            return (0, marcos);
        }

        var melhor = 0;
        var sequencia = 0;
        for (var dia = verificados.Min(); dia <= hoje; dia = dia.AddDays(1))
        {
            if (verificados.Contains(dia))
            {
                sequencia++;
                melhor = Math.Max(melhor, sequencia);
                foreach (var marco in Marcos)
                {
                    if (sequencia == marco)
                    {
                        marcos.TryAdd(marco, dia);
                    }
                }
            }
            else if (!descansos.Contains(dia))
            {
                sequencia = 0;
            }
        }

        return (melhor, marcos);
    }
}
