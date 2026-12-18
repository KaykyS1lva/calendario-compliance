namespace Calendario.Domain.Common;

public enum RegimeTributario
{
    SimplesNacional = 1,
    LucroPresumido = 2,
    LucroReal = 3
}

public enum Frequencia
{
    Mensal = 1,
    Trimestral = 2,
    Anual = 3
}

/// <summary>
/// Status armazenado da entrega. <b>"Atrasada" NÃO é status</b> —
/// é derivado de (Prazo &lt; hoje &amp;&amp; Status != Entregue).
/// Status manual mentindo é bug clássico de planilha.
/// </summary>
public enum StatusEntrega
{
    Pendente = 0,
    EmAndamento = 1,
    Entregue = 2
}
