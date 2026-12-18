namespace Calendario.Application.Abstacoes;

/// <summary>
/// Tenant atual (escritório do usuário logado), resolvido pela infraestrutura.
/// Use cases NUNCA recebem escritorioId como parâmetro solto — vêm daqui.
/// Sem tenant = bug de configuração, não estado válido.
/// </summary>
public interface ICurrentTenant
{
    Guid EscritorioId { get; }
}
