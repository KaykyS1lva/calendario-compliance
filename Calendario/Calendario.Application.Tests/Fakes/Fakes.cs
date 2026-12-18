using Calendario.Application.Abstacoes;
using Calendario.Domain.Clientes;
using Calendario.Domain.Escritorios;
using Calendario.Domain.Pendencias;
using Calendario.Domain.ValueObjects;

namespace Calendario.Application.Tests.Fakes;

/// <summary>Tenant fixo para testes.</summary>
public sealed class TenantFake : ICurrentTenant
{
    public Guid EscritorioId { get; set; } = Guid.NewGuid();
}

/// <summary>Repositório de clientes em memória.</summary>
public sealed class ClienteRepositoryFake : IClienteRepository
{
    public List<ClienteEmpresa> Dados { get; } = [];

    public Task<ClienteEmpresa?> ObterPorIdAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(Dados.FirstOrDefault(c => c.Id == id));

    public Task<ClienteEmpresa?> ObterPorCnpjAsync(string cnpjDigitos, CancellationToken ct = default) =>
        Task.FromResult(Dados.FirstOrDefault(c => c.Cnpj.Numero == cnpjDigitos));

    public Task<IReadOnlyList<ClienteEmpresa>> ListarAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<ClienteEmpresa>>(Dados);

    public void Adicionar(ClienteEmpresa cliente) => Dados.Add(cliente);
}

public sealed class EscritorioRepositoryFake : IEscritorioRepository
{
    public List<Escritorio> Dados { get; } = [];

    public Task<Escritorio?> ObterPorIdAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(Dados.FirstOrDefault(e => e.Id == id));

    public void Adicionar(Escritorio escritorio) => Dados.Add(escritorio);
}

public sealed class UnitOfWorkFake : IUnitOfWork
{
    public int Commits { get; private set; }

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        Commits++;
        return Task.FromResult(1);
    }
}

public sealed class PendenciaRepositoryFake : IPendenciaRepository
{
    public List<ObrigacaoPendente> Dados { get; } = [];

    public Task<ObrigacaoPendente?> ObterPorIdAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(Dados.FirstOrDefault(p => p.Id == id));

    public Task<bool> ExisteAsync(Guid clienteId, string tipoCodigo, Competencia competencia, CancellationToken ct = default) =>
        Task.FromResult(Dados.Any(p =>
            p.ClienteId == clienteId && p.TipoCodigo == tipoCodigo && p.Competencia == competencia));

    public Task<IReadOnlyList<ObrigacaoPendente>> ListarAsync(FiltroPendencias filtro, CancellationToken ct = default)
    {
        IEnumerable<ObrigacaoPendente> query = Dados;

        if (filtro.Competencia is { } c)
            query = query.Where(p => p.Competencia == c);
        if (filtro.ClienteId is { } clienteId)
            query = query.Where(p => p.ClienteId == clienteId);
        if (filtro.Status is { } status)
            query = query.Where(p => p.Status == status);

        return Task.FromResult<IReadOnlyList<ObrigacaoPendente>>(query.OrderBy(p => p.Prazo).ToList());
    }

    public void Adicionar(ObrigacaoPendente pendencia) => Dados.Add(pendencia);
}

public sealed class FeriadosFake : IFeriados
{
    public HashSet<DateOnly> Datas { get; } = [];

    public Task<IReadOnlySet<DateOnly>> ObterAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlySet<DateOnly>>(Datas);
}
