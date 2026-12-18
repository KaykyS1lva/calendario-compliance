using System.Security.Claims;
using Calendario.Application.Abstacoes;
using Microsoft.AspNetCore.Http;

namespace Calendario.Infrastructure.MultiTenant;

/// <summary>
/// Resolve o tenant (escritório) do usuário logado a partir da claim
/// "EscritorioId" no cookie de autenticação. O job em background usa
/// Definir/Limpar para iterar todos os escritórios.
/// Sem usuário logado e sem override → Guid.Empty → o filtro global do
/// EF Core devolve ZERO linhas (fail-safe: sem vazar dados).
/// </summary>
public sealed class CurrentTenant(IHttpContextAccessor accessor) : ICurrentTenant, ITenantContext
{
    private Guid? _override;

    public Guid EscritorioId
    {
        get
        {
            if (_override is { } id)
                return id;

            var claim = accessor.HttpContext?.User.FindFirst("EscritorioId")?.Value;
            return Guid.TryParse(claim, out var guid) ? guid : Guid.Empty;
        }
    }

    public void Definir(Guid escritorioId) => _override = escritorioId;
    public void Limpar() => _override = null;
}
