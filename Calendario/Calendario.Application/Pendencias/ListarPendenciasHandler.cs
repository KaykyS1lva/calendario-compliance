using Calendario.Application.Abstacoes;
using Calendario.Domain.Clientes;
using Calendario.Domain.ValueObjects;

namespace Calendario.Application.Pendencias;

/// <summary>
/// Lista as pendências do escritório com filtros (cliente, status, competência).
/// 'Atrasada' é calculada na leitura (Regra #3) — nunca armazenada.
/// </summary>
public sealed class ListarPendenciasHandler(
    IPendenciaRepository pendencias,
    IClienteRepository clientes)
{
    public async Task<IReadOnlyList<PendenciaDto>> HandleAsync(
        FiltroPendencias? filtro = null, CancellationToken ct = default)
    {
        filtro ??= new FiltroPendencias();
        var linhas = await pendencias.ListarAsync(filtro, ct);
        var todosClientes = await clientes.ListarAsync(ct);
        var nomes = todosClientes.ToDictionary(c => c.Id, c => c.RazaoSocial);

        var hoje = DateOnly.FromDateTime(DateTime.UtcNow);

        return linhas
            .Where(p => !filtro.SomenteAtrasadas || p.EstaAtrasada(hoje))
            .OrderBy(p => p.Prazo)
            .ThenBy(p => nomes.GetValueOrDefault(p.ClienteId, "—"))
            .Select(p => new PendenciaDto(
                p.Id,
                nomes.GetValueOrDefault(p.ClienteId, "—"),
                p.TipoCodigo,
                p.Competencia,
                p.Prazo,
                p.Status,
                p.EstaAtrasada(hoje)))
            .ToList();
    }
}
