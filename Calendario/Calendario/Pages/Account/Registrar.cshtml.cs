using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Calendario.Application.Escritorios;
using Calendario.Domain.Common;
using Calendario.Infrastructure.Identidade;
using Calendario.Infrastructure.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Calendario.Web.Pages.Account;

/// <summary>
/// Primeiro acesso: cria o escritório (tenant) + o usuário dono,
/// dentro de uma transação — escritório sem dono não pode existir.
/// </summary>
public class RegistrarModel(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    CriarEscritorioHandler criarEscritorio,
    AppDbContext db) : PageModel
{
    [BindProperty] public InputModel Input { get; set; } = new();

    public class InputModel
    {
        [Required(ErrorMessage = "Informe o nome do escritório.")]
        [Display(Name = "Nome do escritório")]
        public string NomeEscritorio { get; set; } = "";

        [Required(ErrorMessage = "Informe o e-mail.")]
        [EmailAddress(ErrorMessage = "E-mail inválido.")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Informe a senha.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "A senha deve ter ao menos 8 caracteres.")]
        [DataType(DataType.Password)]
        public string Senha { get; set; } = "";

        [Required(ErrorMessage = "Confirme a senha.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Senha), ErrorMessage = "As senhas não conferem.")]
        public string ConfirmarSenha { get; set; } = "";
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
            return Page();

        if (await userManager.FindByEmailAsync(Input.Email) is not null)
        {
            ModelState.AddModelError(string.Empty, "Já existe uma conta com este e-mail.");
            return Page();
        }

        await using var transacao = await db.Database.BeginTransactionAsync();

        var escritorioId = await criarEscritorio.HandleAsync(Input.NomeEscritorio);

        var usuario = new ApplicationUser
        {
            UserName = Input.Email,
            Email = Input.Email,
            EscritorioId = escritorioId
        };

        var criacao = await userManager.CreateAsync(usuario, Input.Senha);
        if (!criacao.Succeeded)
        {
            foreach (var erro in criacao.Errors)
                ModelState.AddModelError(string.Empty, erro.Description);
            return Page();
        }

        await userManager.AddToRoleAsync(usuario, "Dono");
        await userManager.AddClaimAsync(usuario, new Claim("EscritorioId", escritorioId.ToString()));

        await transacao.CommitAsync();

        await signInManager.SignInAsync(usuario, isPersistent: true);
        return RedirectToPage("/Dashboard/Index");
    }
}
