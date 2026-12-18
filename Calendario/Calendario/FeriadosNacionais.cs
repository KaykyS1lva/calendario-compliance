using Calendario.Domain.Feriados;

namespace Calendario.Web;

/// <summary>
/// Feriados nacionais brasileiros (lei 9.093/1995 + pontos facultativos
/// que caem no meio de semana e afetam prazos: Carnaval, Sexta-feira Santa,
/// Corpus Christi). Seed inicial da tabela editável.
/// </summary>
public static class FeriadosNacionais
{
    public static List<Feriado> Todos()
    {
        var fixos = new List<Feriado>();

        foreach (var ano in new[] { 2025, 2026, 2027 })
        {
            fixos.Add(new(new DateOnly(ano, 1, 1), "Confraternização Universal"));
            fixos.Add(new(new DateOnly(ano, 4, 21), "Tiradentes"));
            fixos.Add(new(new DateOnly(ano, 5, 1), "Dia do Trabalho"));
            fixos.Add(new(new DateOnly(ano, 9, 7), "Independência"));
            fixos.Add(new(new DateOnly(ano, 10, 12), "Nossa Senhora Aparecida"));
            fixos.Add(new(new DateOnly(ano, 11, 2), "Finados"));
            fixos.Add(new(new DateOnly(ano, 11, 15), "Proclamação da República"));
            fixos.Add(new(new DateOnly(ano, 12, 25), "Natal"));
        }

        var moveis = new List<Feriado>
        {
            // 2025
            new(new DateOnly(2025, 3, 3), "Carnaval"),
            new(new DateOnly(2025, 3, 4), "Carnaval"),
            new(new DateOnly(2025, 4, 18), "Sexta-feira Santa"),
            new(new DateOnly(2025, 6, 19), "Corpus Christi"),
            // 2026
            new(new DateOnly(2026, 2, 16), "Carnaval"),
            new(new DateOnly(2026, 2, 17), "Carnaval"),
            new(new DateOnly(2026, 4, 3), "Sexta-feira Santa"),
            new(new DateOnly(2026, 6, 4), "Corpus Christi"),
            // 2027
            new(new DateOnly(2027, 2, 8), "Carnaval"),
            new(new DateOnly(2027, 2, 9), "Carnaval"),
            new(new DateOnly(2027, 3, 26), "Sexta-feira Santa"),
            new(new DateOnly(2027, 5, 27), "Corpus Christi")
        };

        return [.. fixos, .. moveis];
    }
}
