namespace Calendario.Domain.Feriados;

/// <summary>
/// Feriado da tabela editável (nacionais + locais). Usado pelo motor de prazos.
/// </summary>
public sealed class Feriado
{
    public DateOnly Data { get; set; }
    public string Descricao { get; set; } = "";

    public Feriado() { } // EF

    public Feriado(DateOnly data, string descricao) => (Data, Descricao) = (data, descricao);
}
