using Calendario.Application.Abstacoes;
using Calendario.Domain.Pendencias;
using Calendario.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Calendario.Infrastructure.Repositorios;

public sealed class EntregaRepository(AppDbContext db, ICurrentTenant tenant) : IEntregaRepository
{
    public Task<Entrega?> ObterPorIdAsync(Guid id, CancellationToken ct = default) =>
        db.Entregas.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id, ct);

    public Task<int> ContarEntreguesDesdeAsync(DateTime desde, CancellationToken ct = default) =>
        db.Entregas.AsNoTracking().CountAsync(e => e.EntregueEm >= desde, ct);

    public void Adicionar(Entrega entrega)
    {
        db.Entry(entrega).Property("EscritorioId").CurrentValue = tenant.EscritorioId;
        db.Entregas.Add(entrega);
    }
}

public sealed class AuditoriaRepository(AppDbContext db, ICurrentTenant tenant) : IAuditoriaRepository
{
    public Task<IReadOnlyList<EventoAuditoria>> ListarPorPendenciaAsync(Guid pendenciaId, CancellationToken ct = default) =>
        db.EventosAuditoria.AsNoTracking()
            .Where(e => e.PendenciaId == pendenciaId)
            .OrderByDescending(e => e.OcorridoEm)
            .ToListAsync(ct)
            .ContinueWith<IReadOnlyList<EventoAuditoria>>(t => t.Result, ct);

    public void Adicionar(EventoAuditoria evento)
    {
        db.Entry(evento).Property("EscritorioId").CurrentValue = tenant.EscritorioId;
        db.EventosAuditoria.Add(evento);
    }
}
