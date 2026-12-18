using Calendario.Application.Abstacoes;
using Calendario.Domain.Pendencias;

namespace Calendario.Application.Entregas;

/// <summary>
/// Detalhe de uma pendência para a tela 5: dados da pendência,
/// entrega atual (se houver) e trilha de auditoria completa.
/// </summary>
public sealed class ObterDetalhePendenciaHandler(
    IPendenciaRepository pendencias,
    IAuditoriaRepository auditoria,
    IEntregaRepository entregas)
{
    public async Task<DetalhePendenciaDto?> HandleAsync(Guid pendenciaId, CancellationToken ct = default)
    {
        var pendencia = await pendencias.ObterPorIdAsync(pendenciaId, ct);
        if (pendencia is null)
            return null;

        var eventos = await auditoria.ListarPorPendenciaAsync(pendenciaId, ct);

        var entrega = pendencia.EntregaId is { } entregaId
            ? await entregas.ObterPorIdAsync(entregaId, ct)
            : null;

        return new DetalhePendenciaDto(
            pendencia.Id,
            pendencia.ClienteId,
            pendencia.TipoCodigo,
            pendencia.Competencia,
            pendencia.Prazo,
            pendencia.Status,
            pendencia.EstaAtrasada(DateOnly.FromDateTime(DateTime.UtcNow)),
            entrega,
            [.. eventos.OrderByDescending(e => e.OcorridoEm)]);
    }
}

public sealed record DetalhePendenciaDto(
    Guid Id,
    Guid ClienteId,
    string TipoCodigo,
    Domain.ValueObjects.Competencia Competencia,
    DateOnly Prazo,
    Domain.Common.StatusEntrega Status,
    bool Atrasada,
    Entrega? Entrega,
    IReadOnlyList<EventoAuditoria> Auditoria);
