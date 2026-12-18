using System.Text.RegularExpressions;
using Calendario.Domain.Common;

namespace Calendario.Domain.ValueObjects;

/// <summary>
/// Value Object de CNPJ — imutável, valida dígitos verificadores (módulo 11).
/// Armazena apenas os 14 dígitos numéricos.
/// </summary>
public sealed partial class Cnpj
{
    private static readonly int[] PesosDv1 = [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
    private static readonly int[] PesosDv2 = [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];

    public string Numero { get; }

    private Cnpj(string numero) => Numero = numero;

    [GeneratedRegex(@"^\d{14}$")]
    private static partial Regex Regex14Digitos();

    /// <summary>Cria um CNPJ a partir de texto formatado ou apenas dígitos. Lança <see cref="DomainException"/> se inválido.</summary>
    public static Cnpj Criar(string valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
            throw new DomainException("CNPJ não pode ser vazio.");

        var digitos = new string(valor.Where(char.IsDigit).ToArray());

        if (!Regex14Digitos().IsMatch(digitos))
            throw new DomainException($"CNPJ deve ter 14 dígitos numéricos. Recebido: '{valor}'.");

        if (digitos.All(d => d == digitos[0]))
            throw new DomainException($"CNPJ '{valor}' inválido: todos os dígitos são iguais.");

        if (!DvsValidos(digitos))
            throw new DomainException($"CNPJ '{valor}' inválido: dígitos verificadores não conferem.");

        return new Cnpj(digitos);
    }

    public static bool TryCriar(string valor, out Cnpj? cnpj)
    {
        try
        {
            cnpj = Criar(valor);
            return true;
        }
        catch (DomainException)
        {
            cnpj = null;
            return false;
        }
    }

    private static bool DvsValidos(string digitos)
    {
        var dv1 = CalcularDv(digitos[..12], PesosDv1);
        var dv2 = CalcularDv(digitos[..13], PesosDv2);
        return digitos[12] - '0' == dv1 && digitos[13] - '0' == dv2;
    }

    private static int CalcularDv(string base12, int[] pesos)
    {
        var soma = 0;
        for (var i = 0; i < base12.Length; i++)
            soma += (base12[i] - '0') * pesos[i];

        var resto = soma % 11;
        return resto < 2 ? 0 : 11 - resto;
    }

    public override string ToString() =>
        $"{Numero[..2]}.{Numero[2..5]}.{Numero[5..8]}/{Numero[8..12]}-{Numero[12..]}";

    // Nota: sem sobrecarga de == / != deliberadamente — operadores customizados
    // quebram a tradução de queries do EF Core. Igualdade é via Equals (por Numero).
    public override bool Equals(object? obj) => obj is Cnpj other && Numero == other.Numero;
    public override int GetHashCode() => Numero.GetHashCode();
}
