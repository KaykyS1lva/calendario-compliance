using Calendario.Application.Abstacoes;
using Calendario.Domain.Pendencias;
using Calendario.Domain.ValueObjects;
using Calendario.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Calendario.Infrastructure.Repositorios;

public sealed class PendenciaRepository(AppDbContext db, ICurrentTenant tenant) : IPendenciaRepository
{
    public Task<ObrigacaoPendente?> ObterPorIdAsync(Guid id, CancellationToken ct = default) =>
        db.Pendencias.FirstOrDefaultAsync(p => p.Id == id, ct); // tracked: entrega/reabertura atualiza

    public Task<bool> ExisteAsync(Guid clienteId, string tipoCodigo, Competencia competencia, CancellationToken ct = default) =>
        db.Pendencias.AnyAsync(p =>
            p.ClienteId == clienteId &&
            p.TipoCodigo == tipoCodigo &&
            p.Competencia == competencia, ct);

    public async Task<IReadOnlyList<ObrigacaoPendente>> ListarAsync(FiltroPendencias filtro, CancellationToken ct = default)
    {
        var query = db.Pendencias.AsNoTracking().AsQueryable();

        if (filtro.Competencia is { } competencia)
            query = query.Where(p =>
                p.Competencia.Ano == competencia.Ano &&
                p.Competencia.Mes == competencia.Mes);
        if (filtro.ClienteId is { } clienteId)
            query = query.Where(p => p.ClienteId == clienteId);
        if (filtro.Status is { } status)
            query = query.Where(p => p.Status == status);

        return await query.OrderBy(p => p.Prazo).ToListAsync(ct);
    }

    public void Adicionar(ObrigacaoPendente pendencia)
    {
        db.Entry(pendencia).Property("EscritorioId").CurrentValue = tenant.EscritorioId;
        db.Pendencias.Add(pendencia);
    }
}
