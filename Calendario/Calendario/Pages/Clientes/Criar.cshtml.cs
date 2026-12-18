using System.ComponentModel.DataAnnotations;
using Calendario.Application.Clientes;
using Calendario.Domain.Common;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Calendario.Web.Pages.Clientes;

[Authorize]
public class CriarModel(CadastrarClienteHandler cadastrar) : PageModel
{
    [BindProperty] public InputModel Input { get; set; } = new();

    public class InputModel
    {
        [Required(ErrorMessage = "Informe a razão social.")]
        [Display(Name = "Razão social")]
        public string RazaoSocial { get; set; } = "";

        [Required(ErrorMessage = "Informe o CNPJ.")]
        public string Cnpj { get; set; } = "";

        [Required(ErrorMessage = "Selecione o regime tributário.")]
        [Display(Name = "Regime tributário")]
        public string Regime { get; set; } = "";

        [Display(Name = "CNAE")]
        public string? Cnae { get; set; }
    }

    public IActionResult OnGet() => Page();

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return Page();

        try
        {
            await cadastrar.HandleAsync(new CadastrarClienteCommand(
                Input.RazaoSocial, Input.Cnpj, Input.Regime), ct);

            TempData["Sucesso"] = $"Cliente '{Input.RazaoSocial}' cadastrado.";
            return RedirectToPage("Index");
        }
        catch (DomainException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return Page();
        }
        catch (FluentValidation.ValidationException ex)
        {
            foreach (var erro in ex.Errors)
                ModelState.AddModelError(string.Empty, erro.ErrorMessage);
            return Page();
        }
    }
}
