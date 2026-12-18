using Calendario.Domain.Obrigacoes;
using Calendario.Domain.ValueObjects;

namespace Calendario.Domain.Prazos;

/// <summary>
/// Motor de cálculo de prazos (Regras de negócio críticas #1 e #2).
///
/// Ordem de precedência:
///   1. Prorrogação por portaria para a competência (mais específica vence);
///   2. Regra padrão do tipo de obrigação:
///      a. mês alvo = competência + offset;
///      b. dia base, limitado ao último dia do mês alvo (ex: dia 31 em abril → 30);
///      c. se considerar dias úteis e cair em sábado/domingo/feriado,
///         antecipa para o dia útil anterior (pode cruzar o mês anterior).
/// </summary>
public sealed class MotorPrazos
{
    /// <param name="feriados">Datas de feriado (tabela editável por escritório; nacionais + locais).</param>
    public DateOnly Calcular(
        RegraPrazo regra,
        Competencia competencia,
        IReadOnlySet<DateOnly> feriados,
        IReadOnlyList<Prorrogacao>? prorrogacoes = null)
    {
        ArgumentNullException.ThrowIfNull(regra);
        ArgumentNullException.ThrowIfNull(feriados);
        regra.ValidarOuFalhar();

        // 1. Exceção por portaria vence a regra padrão.
        var prorrogacao = prorrogacoes?.FirstOrDefault(p => p.Competencia == competencia);
        if (prorrogacao is not null)
            return prorrogacao.NovoPrazo;

        // 2a. Mês alvo.
        var alvo = competencia.PrimeiroDia.AddMonths(regra.OffsetMeses);

        // 2b. Dia base, limitado ao último dia do mês alvo.
        var dia = Math.Min(regra.DiaBase, DateTime.DaysInMonth(alvo.Year, alvo.Month));
        var prazo = new DateOnly(alvo.Year, alvo.Month, dia);

        // 2c. Antecipa para o dia útil anterior (se a regra pedir).
        if (regra.ConsiderarDiasUteis)
            prazo = AnteciparParaDiaUtil(prazo, feriados);

        return prazo;
    }

    public bool EhDiaUtil(DateOnly data, IReadOnlySet<DateOnly> feriados) =>
        data.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday
        && !feriados.Contains(data);

    private DateOnly AnteciparParaDiaUtil(DateOnly data, IReadOnlySet<DateOnly> feriados)
    {
        while (!EhDiaUtil(data, feriados))
            data = data.AddDays(-1);
        return data;
    }
}
