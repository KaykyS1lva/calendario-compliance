using Calendario.Application.Clientes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Calendario.Web.Pages.Clientes;

[Authorize]
public class IndexModel(ListarClientesHandler listar) : PageModel
{
    public IReadOnlyList<Domain.Clientes.ClienteEmpresa> Clientes { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken ct) =>
        Clientes = await listar.HandleAsync(ct);
}
