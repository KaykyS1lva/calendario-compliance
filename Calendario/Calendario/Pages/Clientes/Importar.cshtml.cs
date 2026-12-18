using System.ComponentModel.DataAnnotations;
using Calendario.Application.Clientes.Importacao;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Calendario.Web.Pages.Clientes;

[Authorize]
public class ImportarModel(ImportarClientesCsvHandler importar) : PageModel
{
    [BindProperty]
    [Required(ErrorMessage = "Selecione um arquivo CSV.")]
    public IFormFile? Arquivo { get; set; }

    public ResultadoImportacao? Resultado { get; private set; }

    public IActionResult OnGet() => Page();

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (Arquivo is null || Arquivo.Length == 0)
        {
            ModelState.AddModelError(nameof(Arquivo), "Selecione um arquivo CSV.");
            return Page();
        }

        using var leitor = new StreamReader(Arquivo.OpenReadStream());
        var conteudo = await leitor.ReadToEndAsync(ct);

        try
        {
            Resultado = await importar.HandleAsync(conteudo, ct);
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
        }

        return Page();
    }
}
