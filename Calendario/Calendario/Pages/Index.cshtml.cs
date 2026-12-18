using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Calendario.Web.Pages;

/// <summary>Landing: logado vai direto ao dashboard; anônimo vê o hero.</summary>
[AllowAnonymous]
public class IndexModel : PageModel
{
    public IActionResult OnGet() =>
        User.Identity?.IsAuthenticated == true
            ? RedirectToPage("/Dashboard/Index")
            : Page();
}
