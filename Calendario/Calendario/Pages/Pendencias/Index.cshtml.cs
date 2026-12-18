using Calendario.Application.Abstacoes;
using Calendario.Application.Clientes;
using Calendario.Application.Pendencias;
using Calendario.Domain.Common;
using Calendario.Domain.ValueObjects;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Calendario.Web.Pages.Pendencias;

[Authorize]
public class IndexModel(
    ListarPendenciasHandler listar,
    ListarClientesHandler listarClientes,
    GerarPendenciasHandler gerar,
    IUnitOfWork uow) : PageModel
{
    public IReadOnlyList<PendenciaDto> Pendencias { get; private set; } = [];
    public IReadOnlyList<Domain.Clientes.ClienteEmpresa> Clientes { get; private set; } = [];

    [BindProperty(SupportsGet = true)] public int Ano { get; set; } = DateTime.UtcNow.Year;
    [BindProperty(SupportsGet = true)] public int Mes { get; set; } = DateTime.UtcNow.Month;
    [BindProperty(SupportsGet = true)] public Guid? ClienteId { get; set; }
    [BindProperty(SupportsGet = true)] public string? Status { get; set; }

    public async Task OnGetAsync(CancellationToken ct)
    {
        Pendencias = await listar.HandleAsync(MontarFiltro(), ct);
        Clientes = await listarClientes.HandleAsync(ct);
    }

    public async Task<IActionResult> OnPostGerarAsync(int ano, int mes, CancellationToken ct)
    {
        var resultado = await gerar.HandleAsync(Competencia.Criar(ano, mes), ct);
        await uow.SaveChangesAsync(ct);

        TempData["Geracao"] = resultado.Geradas == 0
            ? $"Nada a gerar para {ano:D4}-{mes:D2} — {resultado.JaExistentes} pendências já existiam."
            : $"{resultado.Geradas} pendências geradas para {resultado.ClientesAfetados} cliente(s) em {ano:D4}-{mes:D2}.";

        return RedirectToPage(new { Ano = ano, Mes = mes });
    }

    private FiltroPendencias MontarFiltro() => new()
    {
        Competencia = Competencia.Criar(Ano, mes: Mes),
        ClienteId = ClienteId,
        Status = Status switch
        {
            "Pendente" => StatusEntrega.Pendente,
            "EmAndamento" => StatusEntrega.EmAndamento,
            "Entregue" => StatusEntrega.Entregue,
            _ => null
        },
        SomenteAtrasadas = Status == "Atrasada"
    };

    public string TextoStatus(StatusEntrega status) => status switch
    {
        StatusEntrega.Pendente => "Pendente",
        StatusEntrega.EmAndamento => "Em andamento",
        StatusEntrega.Entregue => "Entregue",
        _ => status.ToString()
    };

    public string BadgeStatus(StatusEntrega status) => status switch
    {
        StatusEntrega.Pendente => "bg-warning text-dark",
        StatusEntrega.EmAndamento => "bg-info text-dark",
        StatusEntrega.Entregue => "bg-success",
        _ => "bg-secondary"
    };
}
