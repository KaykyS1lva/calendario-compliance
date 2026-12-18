using Calendario.Application.Abstacoes;
using Calendario.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Calendario.Infrastructure.Repositorios;

/// <summary>Carrega a tabela de feriados para o motor de prazos.</summary>
public sealed class FeriadosProvider(AppDbContext db) : IFeriados
{
    public async Task<IReadOnlySet<DateOnly>> ObterAsync(CancellationToken ct = default) =>
        new HashSet<DateOnly>(await db.Feriados.AsNoTracking().Select(f => f.Data).ToListAsync(ct));
}
