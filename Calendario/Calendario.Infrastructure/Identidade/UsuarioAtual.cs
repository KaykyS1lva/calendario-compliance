using System.Security.Claims;
using Calendario.Application.Abstacoes;
using Microsoft.AspNetCore.Http;

namespace Calendario.Infrastructure.Identidade;

/// <summary>Usuário autenticado atual, resolvido do HttpContext (claims do cookie).</summary>
public sealed class UsuarioAtual(IHttpContextAccessor accessor) : IUsuarioAtual
{
    public Guid Id
    {
        get
        {
            var claim = accessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return Guid.TryParse(claim, out var id) ? id : Guid.Empty;
        }
    }

    public string Nome =>
        accessor.HttpContext?.User.Identity?.Name ?? "—";

    public string Email =>
        accessor.HttpContext?.User.FindFirst(ClaimTypes.Email)?.Value ?? Nome;

    public bool EhDono =>
        accessor.HttpContext?.User.IsInRole("Dono") ?? false;
}
