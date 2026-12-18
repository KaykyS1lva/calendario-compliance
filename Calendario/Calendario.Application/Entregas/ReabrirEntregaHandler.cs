using Calendario.Application.Abstacoes;
using Calendario.Domain.Common;
using Calendario.Domain.Pendencias;

namespace Calendario.Application.Entregas;

public sealed record ReabrirEntregaCommand(Guid PendenciaId, string Motivo);

/// <summary>
/// Reabre uma entrega (Regra #5): SOMENTE o dono do escritório,
/// com motivo obrigatório, gravando evento de auditoria.
/// </summary>
public sealed class ReabrirEntregaHandler(
    IUsuarioAtual usuario,
    IPendenciaRepository pendencias,
    IAuditoriaRepository auditoria,
    IUnitOfWork uow)
{
    public async Task HandleAsync(ReabrirEntregaCommand command, CancellationToken ct = default)
    {
        if (!usuario.EhDono)
            throw new DomainException(
                "Somente o dono do escritório pode reabrir entregas (Regra #5).");

        var pendencia = await pendencias.ObterPorIdAsync(command.PendenciaId, ct)
            ?? throw new DomainException("Pendência não encontrada neste escritório.");

        pendencia.Reabrir();
        auditoria.Adicionar(EventoAuditoria.EntregaReaberta(
            pendencia.Id, usuario.Id, usuario.Nome, command.Motivo));

        await uow.SaveChangesAsync(ct);
    }
}
