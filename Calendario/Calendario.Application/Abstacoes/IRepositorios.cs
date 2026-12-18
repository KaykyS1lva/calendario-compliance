using Calendario.Domain.Clientes;
using Calendario.Domain.Escritorios;

namespace Calendario.Application.Abstacoes;

public interface IClienteRepository
{
    Task<ClienteEmpresa?> ObterPorIdAsync(Guid id, CancellationToken ct = default);
    Task<ClienteEmpresa?> ObterPorCnpjAsync(string cnpjDigitos, CancellationToken ct = default);
    Task<IReadOnlyList<ClienteEmpresa>> ListarAsync(CancellationToken ct = default);
    void Adicionar(ClienteEmpresa cliente);
}

public interface IEscritorioRepository
{
    Task<Escritorio?> ObterPorIdAsync(Guid id, CancellationToken ct = default);
    void Adicionar(Escritorio escritorio);
}

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
