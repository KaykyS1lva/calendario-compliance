using Calendario.Application.Clientes;
using Calendario.Application.Entregas;
using Calendario.Application.Pendencias;
using Calendario.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Calendario.Web.Pages.Pendencias;

[Authorize]
public class DetalheModel(
    ObterDetalhePendenciaHandler obterDetalhe,
    MarcarEntregaHandler marcarEntrega,
    ReabrirEntregaHandler reabrirEntrega,
    ListarClientesHandler listarClientes,
    Application.Abstacoes.IComprovanteStorage storage) : PageModel
{
    public DetalhePendenciaDto? Detalhe { get; private set; }
    public string NomeCliente { get; private set; } = "—";

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken ct)
    {
        await CarregarAsync(id, ct);
        return Detalhe is null ? NotFound() : Page();
    }

    public async Task<IActionResult> OnPostEntregarAsync(Guid id, IFormFile? comprovante, CancellationToken ct)
    {
        if (comprovante is null || comprovante.Length == 0)
        {
            ModelState.AddModelError(string.Empty, "Selecione o comprovante (obrigatório).");
            await CarregarAsync(id, ct);
            return Page();
        }

        try
        {
            await using var stream = comprovante.OpenReadStream();
            await marcarEntrega.HandleAsync(new MarcarEntregaCommand(
                id, comprovante.FileName, comprovante.Length, stream), ct);
        }
        catch (DomainException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await CarregarAsync(id, ct);
            return Page();
        }

        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostReabrirAsync(Guid id, string? motivo, CancellationToken ct)
    {
        try
        {
            await reabrirEntrega.HandleAsync(new ReabrirEntregaCommand(id, motivo ?? ""), ct);
        }
        catch (DomainException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await CarregarAsync(id, ct);
            return Page();
        }

        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnGetDownloadAsync(Guid id, CancellationToken ct)
    {
        await CarregarAsync(id, ct);
        if (Detalhe?.Entrega is not { } entrega)
            return NotFound();

        var (conteudo, _) = await storage.AbrirAsync(entrega.Comprovante.Caminho, ct);
        return File(conteudo, "application/octet-stream",
            $"comprovante-{Detalhe.TipoCodigo}-{Detalhe.Competencia}{Path.GetExtension(entrega.Comprovante.NomeArquivo)}");
    }

    private async Task CarregarAsync(Guid id, CancellationToken ct)
    {
        Detalhe = await obterDetalhe.HandleAsync(id, ct);
        if (Detalhe is null) return;

        var clientes = await listarClientes.HandleAsync(ct);
        NomeCliente = clientes.FirstOrDefault(c => c.Id == Detalhe.ClienteId)?.RazaoSocial ?? "—";
    }
}
