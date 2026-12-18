namespace Wrexercise.Features.Usuarios;

/// <summary>
/// A sequência de dias seguidos com treino do calendário do Perfil. Hoje sem treino ainda não quebra a
/// sequência: ela conta a partir de ontem, porque o dia ainda não acabou.
/// </summary>
internal static class SequenciaDias
{
    public static int Calcular(IReadOnlyCollection<DateOnly> dias, DateOnly hoje)
    {
        var comTreino = dias.ToHashSet();
        var dia = comTreino.Contains(hoje) ? hoje : hoje.AddDays(-1);
        var sequencia = 0;
        while (comTreino.Contains(dia))
        {
            sequencia++;
            dia = dia.AddDays(-1);
        }

        return sequencia;
    }

    /// <summary>A segunda-feira da semana de <paramref name="dia"/>.</summary>
    public static DateOnly GetSegunda(DateOnly dia) => dia.AddDays(-(((int)dia.DayOfWeek + 6) % 7));
}
