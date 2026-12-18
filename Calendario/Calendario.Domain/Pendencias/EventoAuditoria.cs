using Calendario.Domain.Common;

namespace Calendario.Domain.Pendencias;

/// <summary>
/// Evento imutável da trilha de auditoria (M3): quem marcou, quando, o que anexou,
/// e reaberturas com motivo (Regra #5). Nunca é editado ou apagado.
/// </summary>
public sealed class EventoAuditoria
{
    public Guid Id { get; }
    public Guid PendenciaId { get; }
    public string Tipo { get; }
    public Guid ResponsavelId { get; }
    public string ResponsavelNome { get; }
    public DateTime OcorridoEm { get; }

    /// <summary>Ex: "Comprovante recibo.pdf (sha256:abc123…) anexado" ou "Motivo: ...".</summary>
    public string Detalhes { get; }

    private EventoAuditoria(Guid id, Guid pendenciaId, string tipo, Guid responsavelId,
        string responsavelNome, DateTime ocorridoEm, string detalhes)
        => (Id, PendenciaId, Tipo, ResponsavelId, ResponsavelNome, OcorridoEm, Detalhes)
            = (id, pendenciaId, tipo, responsavelId, responsavelNome, ocorridoEm, detalhes);

    /// <summary>Construtor para materialização do EF Core — não usar no domínio.</summary>
    private EventoAuditoria() { }

    public static EventoAuditoria EntregaRegistrada(Guid pendenciaId, Entrega entrega) =>
        new(Guid.NewGuid(), pendenciaId, "Entrega registrada", entrega.ResponsavelId,
            entrega.ResponsavelNome, entrega.EntregueEm,
            $"Comprovante {entrega.Comprovante}");

    public static EventoAuditoria EntregaReaberta(Guid pendenciaId, Guid responsavelId, string responsavelNome, string motivo)
    {
        if (string.IsNullOrWhiteSpace(motivo))
            throw new DomainException("Reabertura de entrega exige motivo (auditoria).");

        return new EventoAuditoria(Guid.NewGuid(), pendenciaId, "Entrega reaberta",
            responsavelId, responsavelNome, DateTime.UtcNow, $"Motivo: {motivo.Trim()}");
    }
}
