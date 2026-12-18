using Calendario.Domain.Common;

namespace Calendario.Domain.ValueObjects;

/// <summary>
/// Regra parametrizada de prazo (Regra de negócio crítica #1):
/// "dia base X, offset Y meses após a competência, ajustando (ou não) para dia útil".
/// Ex: PGDAS-D = dia 20 do mês seguinte, se cair em não-útil, antecipa.
/// </summary>
/// <param name="DiaBase">Dia do mês alvo (1–31). Se o mês alvo não tem esse dia, usa o último dia do mês.</param>
/// <param name="OffsetMeses">Meses após a competência (0 = mesmo mês, 1 = mês seguinte).</param>
/// <param name="ConsiderarDiasUteis">Se true, ajusta a data para o dia útil anterior quando cair em sábado/domingo/feriado.</param>
public sealed record RegraPrazo(int DiaBase, int OffsetMeses, bool ConsiderarDiasUteis)
{
    public static RegraPrazo DiaFixoDoMesSeguinte(int dia) => new(dia, 1, true);

    /// <summary>Ex: DARF 2089 — último dia útil do próprio mês da competência.</summary>
    public static RegraPrazo UltimoDiaUtilDoMes(int offsetMeses) => new(31, offsetMeses, true);

    /// <summary>Ex: DEFIS — dia fixo sem ajuste de dia útil (prazo já definido em lei).</summary>
    public static RegraPrazo DiaFixoSemAjuste(int dia, int offsetMeses) => new(dia, offsetMeses, false);

    public void ValidarOuFalhar()
    {
        if (DiaBase is < 1 or > 31)
            throw new DomainException($"Dia base da regra de prazo deve estar entre 1 e 31. Recebido: {DiaBase}.");
        if (OffsetMeses < 0)
            throw new DomainException($"Offset em meses não pode ser negativo. Recebido: {OffsetMeses}.");
    }
}
