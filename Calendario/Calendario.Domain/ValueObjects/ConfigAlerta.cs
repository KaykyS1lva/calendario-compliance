using Calendario.Domain.Common;

namespace Calendario.Domain.ValueObjects;

/// <summary>
/// Configuração de alertas por escritório (M4): com quantos dias de
/// antecedência o digest diário avisa das pendências.
/// </summary>
/// <param name="DiasAntecipacao">1–30 dias antes do prazo.</param>
public sealed record ConfigAlerta(int DiasAntecipacao)
{
    public const int Padrão = 5;

    public static ConfigAlerta Padrao() => new(Padrão);

    public void ValidarOuFalhar()
    {
        if (DiasAntecipacao is < 1 or > 30)
            throw new DomainException(
                $"Dias de antecipação do alerta deve estar entre 1 e 30. Recebido: {DiasAntecipacao}.");
    }
}
