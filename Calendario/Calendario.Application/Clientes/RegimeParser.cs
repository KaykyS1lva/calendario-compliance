using Calendario.Domain.Common;

namespace Calendario.Application.Clientes;

/// <summary>
/// Converte o texto do regime da planilha/UI para o enum.
/// Aceita variações comuns: "Simples", "Simples Nacional", "Presumido", "Lucro Presumido", "Real"...
/// </summary>
public static class RegimeParser
{
    public static bool TryParse(string? texto, out RegimeTributario regime)
    {
        regime = default;
        if (string.IsNullOrWhiteSpace(texto))
            return false;

        var normalizado = texto.Trim()
            .Replace("-", " ")
            .Replace("_", " ");

        if (normalizado.Contains("simples", StringComparison.OrdinalIgnoreCase))
        {
            regime = RegimeTributario.SimplesNacional;
            return true;
        }
        if (normalizado.Contains("presumido", StringComparison.OrdinalIgnoreCase))
        {
            regime = RegimeTributario.LucroPresumido;
            return true;
        }
        if (normalizado.Contains("real", StringComparison.OrdinalIgnoreCase))
        {
            regime = RegimeTributario.LucroReal;
            return true;
        }
        return false;
    }
}
