using Calendario.Application.Abstacoes;
using Calendario.Domain.Clientes;
using Calendario.Domain.Escritorios;
using Calendario.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

using Calendario.Domain.ValueObjects;

namespace Calendario.Infrastructure.Repositorios;

/// <summary>
/// Repositório de clientes. O isolamento multi-tenant vem do filtro global
/// do DbContext — as queries aqui não precisam (e não podem) filtrar manualmente.
/// </summary>
public sealed class ClienteRepository(AppDbContext db, ICurrentTenant tenant) : IClienteRepository
{
    public Task<ClienteEmpresa?> ObterPorIdAsync(Guid id, CancellationToken ct = default) =>
        db.Clientes.FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<ClienteEmpresa?> ObterPorCnpjAsync(string cnpjDigitos, CancellationToken ct = default)
    {
        // Compara o VO inteiro (não .Numero): propriedade com value converter
        // não permite acesso a membro dentro da query.
        var cnpj = Cnpj.Criar(cnpjDigitos);
        return db.Clientes.FirstOrDefaultAsync(c => c.Cnpj == cnpj, ct);
    }

    public async Task<IReadOnlyList<ClienteEmpresa>> ListarAsync(CancellationToken ct = default) =>
        await db.Clientes.OrderBy(c => c.RazaoSocial).ToListAsync(ct);

    public void Adicionar(ClienteEmpresa cliente)
    {
        db.Entry(cliente).Property("EscritorioId").CurrentValue = tenant.EscritorioId;
        db.Clientes.Add(cliente);
    }
}

public sealed class EscritorioRepository(AppDbContext db) : IEscritorioRepository
{
    public Task<Escritorio?> ObterPorIdAsync(Guid id, CancellationToken ct = default) =>
        db.Escritorios.FirstOrDefaultAsync(e => e.Id == id, ct);

    public void Adicionar(Escritorio escritorio) => db.Escritorios.Add(escritorio);
}

public sealed class UnitOfWork(AppDbContext db) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
