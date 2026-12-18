using Calendario.Domain.Common;

namespace Calendario.Domain.ValueObjects;

/// <summary>
/// Value Object de competência (ano, mês). Evita bugs de "mês 13" e
/// de mês/ano trocados — invariantes garantidas na construção.
/// </summary>
public sealed record Competencia
{
    private const int AnoMinimo = 2000;

    public int Ano { get; }
    public int Mes { get; }

    private Competencia(int ano, int mes) => (Ano, Mes) = (ano, mes);

    /// <summary>Construtor para materialização do EF Core — não usar no domínio.</summary>
    private Competencia() => (Ano, Mes) = (0, 0);

    /// <summary>Cria uma competência. Lança <see cref="DomainException"/> se ano/mês inválidos.</summary>
    public static Competencia Criar(int ano, int mes)
    {
        if (ano < AnoMinimo)
            throw new DomainException($"Ano da competência deve ser >= {AnoMinimo}. Recebido: {ano}.");
        if (mes is < 1 or > 12)
            throw new DomainException($"Mês da competência deve estar entre 1 e 12. Recebido: {mes}.");

        return new Competencia(ano, mes);
    }

    public DateOnly PrimeiroDia => new(Ano, Mes, 1);

    /// <summary>Competência à qual pertence uma data.</summary>
    public static Competencia De(DateOnly data) => new(data.Year, data.Month);

    /// <summary>Avança/retrocede N meses preservando o dia 1 (sem overflow de mês).</summary>
    public Competencia AdicionarMeses(int meses)
    {
        var total = Ano * 12 + (Mes - 1) + meses;
        return new Competencia(total / 12, total % 12 + 1);
    }

    public override string ToString() => $"{Ano:D4}-{Mes:D2}";
}
