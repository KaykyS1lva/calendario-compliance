using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Calendario.Web.Pages.Account;

public class LoginModel(SignInManager<Infrastructure.Identidade.ApplicationUser> signInManager) : PageModel
{
    public void OnGet() { }

    public async Task<IActionResult> OnPostLogoutAsync()
    {
        await signInManager.SignOutAsync();
        return RedirectToPage("/Account/Login");
    }
    [BindProperty] public InputModel Input { get; set; } = new();

    public class InputModel
    {
        [Required(ErrorMessage = "Informe o e-mail.")]
        [EmailAddress(ErrorMessage = "E-mail inválido.")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Informe a senha.")]
        [DataType(DataType.Password)]
        public string Senha { get; set; } = "";
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        if (!ModelState.IsValid)
            return Page();

        var resultado = await signInManager.PasswordSignInAsync(
            Input.Email, Input.Senha, isPersistent: true, lockoutOnFailure: true);

        if (resultado.Succeeded)
            return LocalRedirect(returnUrl ?? "/Dashboard");

        ModelState.AddModelError(string.Empty,
            resultado.IsLockedOut
                ? "Conta bloqueada por tentativas inválidas. Tente novamente mais tarde."
                : "E-mail ou senha inválidos.");
        return Page();
    }
}
