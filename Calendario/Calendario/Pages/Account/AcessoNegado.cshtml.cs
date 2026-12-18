using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Calendario.Web.Pages.Account;

[AllowAnonymous]
public class AcessoNegadoModel : PageModel
{
    public void OnGet() { }
}
