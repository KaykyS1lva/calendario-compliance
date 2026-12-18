using Calendario.Application.Abstacoes;
using Calendario.Application.Pendencias;
using Calendario.Domain.Common;

namespace Calendario.Application.Alertas;

/// <summary>
/// Digest diário (M4): "Hoje vencem 3. Nos próximos X dias, 12. Atrasadas: 1."
/// A janela de antecipação vem da configuração do escritório.
/// </summary>
public sealed record DigestAlertaDto(
    string EscritorioNome,
    int DiasAntecipacao,
    IReadOnlyList<PendenciaDto> VencemHoje,
    IReadOnlyList<PendenciaDto> VencemNosProximosDias,
    IReadOnlyList<PendenciaDto> Atrasadas)
{
    public bool TemConteudo => VencemHoje.Count > 0 || VencemNosProximosDias.Count > 0 || Atrasadas.Count > 0;
}

public sealed class GerarDigestAlertaHandler(
    ICurrentTenant tenant,
    IEscritorioRepository escritorios,
    ListarPendenciasHandler listar)
{
    public async Task<DigestAlertaDto?> HandleAsync(CancellationToken ct = default)
    {
        var escritorio = await escritorios.ObterPorIdAsync(tenant.EscritorioId, ct);
        if (escritorio is null)
            return null;

        var hoje = DateOnly.FromDateTime(DateTime.UtcNow);
        var limite = hoje.AddDays(escritorio.ConfigAlerta.DiasAntecipacao);

        var todas = await listar.HandleAsync(null, ct);
        var naoEntregues = todas.Where(p => p.Status != StatusEntrega.Entregue).ToList();

        return new DigestAlertaDto(
            escritorio.Nome,
            escritorio.ConfigAlerta.DiasAntecipacao,
            [.. naoEntregues.Where(p => p.Prazo == hoje)],
            [.. naoEntregues.Where(p => p.Prazo > hoje && p.Prazo <= limite)],
            [.. naoEntregues.Where(p => p.Atrasada)]);
    }
}
