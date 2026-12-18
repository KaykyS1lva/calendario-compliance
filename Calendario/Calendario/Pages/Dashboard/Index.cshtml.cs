using Calendario.Application.Dashboard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Calendario.Web.Pages.Dashboard;

[Authorize]
public class IndexModel(ObterResumoDashboardHandler obterResumo) : PageModel
{
    public DashboardDto Resumo { get; private set; } = null!;

    public async Task OnGetAsync(CancellationToken ct) =>
        Resumo = await obterResumo.HandleAsync(ct);
}
