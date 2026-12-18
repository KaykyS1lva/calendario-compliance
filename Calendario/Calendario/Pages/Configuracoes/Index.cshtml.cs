using Calendario.Application.Abstacoes;
using Calendario.Application.Alertas;
using Calendario.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Calendario.Web.Pages.Configuracoes;

[Authorize(Roles = "Dono")]
public class IndexModel(
    ICurrentTenant tenant,
    IEscritorioRepository escritorios,
    IUnitOfWork uow,
    GerarDigestAlertaHandler gerarDigest,
    IEmailSender email,
    IUsuarioAtual usuario) : PageModel
{
    [BindProperty] public string NomeEscritorio { get; set; } = "";
    [BindProperty] public int DiasAntecipacao { get; set; }

    public string EmailUsuario => usuario.Email;

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        var escritorio = await CarregarEscritorioAsync(ct);
        if (escritorio is null)
            return NotFound();

        NomeEscritorio = escritorio.Nome;
        DiasAntecipacao = escritorio.ConfigAlerta.DiasAntecipacao;
        return Page();
    }

    public async Task<IActionResult> OnPostSalvarAlertaAsync(CancellationToken ct)
    {
        var escritorio = await CarregarEscritorioAsync(ct);
        if (escritorio is null)
            return NotFound();

        try
        {
            escritorio.AlterarNome(NomeEscritorio);
            escritorio.ConfigurarAlerta(DiasAntecipacao);
            await uow.SaveChangesAsync(ct);
        }
        catch (DomainException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return Page();
        }

        TempData["Mensagem"] = "Configurações salvas.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostTestarDigestAsync(CancellationToken ct)
    {
        var digest = await gerarDigest.HandleAsync(ct);
        if (digest is null)
            return NotFound();

        var (assunto, corpo) = DigestEmailRenderer.Render(digest);
        await email.EnviarAsync(usuario.Email, assunto, corpo, ct);

        TempData["Mensagem"] =
            $"Digest de teste gerado: {digest.VencemHoje.Count} vencem hoje, " +
            $"{digest.VencemNosProximosDias.Count} nos próximos {digest.DiasAntecipacao} dias, " +
            $"{digest.Atrasadas.Count} atrasada(s). Verifique seu e-mail (ou o log, se SMTP não estiver configurado).";
        return RedirectToPage();
    }

    private async Task<Domain.Escritorios.Escritorio?> CarregarEscritorioAsync(CancellationToken ct) =>
        await escritorios.ObterPorIdAsync(tenant.EscritorioId, ct);
}
