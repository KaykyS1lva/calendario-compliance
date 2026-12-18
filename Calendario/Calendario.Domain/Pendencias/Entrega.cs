using Calendario.Domain.Common;

namespace Calendario.Domain.Pendencias;

/// <summary>
/// Registro de entrega de uma pendência. Só existe se houve entrega —
/// e SEMPRE com comprovante (Regra #4: invariante do agregado).
/// Auditoria: quem marcou, quando, o que anexou.
/// </summary>
public sealed class Entrega
{
    public Guid Id { get; }
    public Guid PendenciaId { get; }
    public Guid ResponsavelId { get; }

    /// <summary>Snapshot do nome de quem marcou (trilha de auditoria legível).</summary>
    public string ResponsavelNome { get; }

    public DateTime EntregueEm { get; }
    public Comprovante Comprovante { get; }

    private Entrega(Guid id, Guid pendenciaId, Guid responsavelId, string responsavelNome, DateTime entregueEm, Comprovante comprovante)
        => (Id, PendenciaId, ResponsavelId, ResponsavelNome, EntregueEm, Comprovante)
            = (id, pendenciaId, responsavelId, responsavelNome, entregueEm, comprovante);

    /// <summary>Construtor para materialização do EF Core — não usar no domínio.</summary>
    private Entrega() => Comprovante = null!;

    public static Entrega Registrar(Guid pendenciaId, Guid responsavelId, string responsavelNome, Comprovante comprovante)
    {
        if (pendenciaId == Guid.Empty)
            throw new DomainException("Pendência da entrega é obrigatória.");
        if (responsavelId == Guid.Empty)
            throw new DomainException("Responsável pela entrega é obrigatório (auditoria).");
        if (string.IsNullOrWhiteSpace(responsavelNome))
            throw new DomainException("Nome do responsável pela entrega é obrigatório (auditoria).");
        ArgumentNullException.ThrowIfNull(comprovante);

        return new Entrega(Guid.NewGuid(), pendenciaId, responsavelId, responsavelNome.Trim(),
            DateTime.UtcNow, comprovante);
    }
}
