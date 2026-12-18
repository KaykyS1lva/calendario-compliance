using Calendario.Application.Abstacoes;
using Calendario.Domain.Clientes;
using Calendario.Domain.Common;

namespace Calendario.Application.Clientes;

/// <summary>
/// Lista os clientes do escritório do usuário logado (multi-tenant: o filtro
/// global do EF Core garante o isolamento — nenhuma query esquece o filtro).
/// </summary>
public sealed class ListarClientesHandler(IClienteRepository clientes)
{
    public async Task<IReadOnlyList<ClienteEmpresa>> HandleAsync(CancellationToken ct = default) =>
        await clientes.ListarAsync(ct);
}
