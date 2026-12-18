namespace Calendario.Domain.Common;

/// <summary>
/// Exceção para violações de invariantes do domínio.
/// Regras de negócio violadas devem sempre lançar DomainException,
/// nunca ArgumentException genérica.
/// </summary>
public sealed class DomainException(string mensagem) : Exception(mensagem)
{
}
