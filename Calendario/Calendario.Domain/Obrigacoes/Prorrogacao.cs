using Calendario.Domain.ValueObjects;

namespace Calendario.Domain.Obrigacoes;

/// <summary>
/// Exceção datada por portaria (Regra de negócio crítica #2).
/// Ex: "DCTF de 03/2026 → prazo 31/03/2026 por portaria X".
/// Tem vigência por competência — vence a regra padrão do tipo de obrigação.
/// </summary>
/// <param name="TipoCodigo">Código da obrigação à qual a prorrogação se aplica (ex: "DCTF").</param>
/// <param name="Competencia">Competência afetada.</param>
/// <param name="NovoPrazo">Prazo exato definido pela portaria (usado como está, sem ajuste de dia útil).</param>
/// <param name="Portaria">Referência da portaria (auditoria/confiança do contador).</param>
public sealed record Prorrogacao(string TipoCodigo, Competencia Competencia, DateOnly NovoPrazo, string Portaria);
