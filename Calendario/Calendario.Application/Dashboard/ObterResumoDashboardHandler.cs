using Calendario.Application.Abstacoes;
using Calendario.Application.Pendencias;
using Calendario.Domain.Common;

namespace Calendario.Application.Dashboard;

/// <summary>
/// Os 4 números do dashboard (tela 2): hoje / esta semana / atrasadas / entregues no mês.
/// </summary>
public sealed record DashboardDto(
    int VencemHoje,
    int VencemProximos7Dias,
    int Atrasadas,
    int EntreguesNoMes,
    IReadOnlyList<PendenciaDto> ListaHoje,
    IReadOnlyList<PendenciaDto> ListaProximos7Dias,
    IReadOnlyList<PendenciaDto> ListaAtrasadas);

public sealed class ObterResumoDashboardHandler(
    ListarPendenciasHandler listar,
    IEntregaRepository entregas)
{
    public async Task<DashboardDto> HandleAsync(CancellationToken ct = default)
    {
        var hoje = DateOnly.FromDateTime(DateTime.UtcNow);
        var inicioMes = new DateTime(hoje.Year, hoje.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        var todas = await listar.HandleAsync(null, ct);
        var naoEntregues = todas.Where(p => p.Status != StatusEntrega.Entregue).ToList();

        var vencemHoje = naoEntregues.Where(p => p.Prazo == hoje).ToList();
        var proximos7 = naoEntregues.Where(p => p.Prazo > hoje && p.Prazo <= hoje.AddDays(7)).ToList();
        var atrasadas = naoEntregues.Where(p => p.Atrasada).ToList();

        var entreguesNoMes = await entregas.ContarEntreguesDesdeAsync(inicioMes, ct);

        return new DashboardDto(
            vencemHoje.Count, proximos7.Count, atrasadas.Count, entreguesNoMes,
            vencemHoje, proximos7, atrasadas);
    }
}
