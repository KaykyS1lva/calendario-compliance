using Microsoft.AspNetCore.Identity;

namespace Calendario.Infrastructure.Identidade;

/// <summary>
/// Usuário do sistema. O vínculo com o escritório (tenant) é a coluna
/// EscritorioId — resolvida do usuário logado em TODA query de negócio.
/// </summary>
public sealed class ApplicationUser : IdentityUser
{
    public Guid EscritorioId { get; set; }
}
