using Calendario.Application.Abstacoes;
using Calendario.Domain.Escritorios;

namespace Calendario.Application.Escritorios;

/// <summary>
/// Cria o escritório (usado no primeiro acesso: registro cria escritório + dono).
/// </summary>
public sealed class CriarEscritorioHandler(IEscritorioRepository escritorios, IUnitOfWork uow)
{
    public async Task<Guid> HandleAsync(string nome, CancellationToken ct = default)
    {
        var escritorio = Escritorio.Criar(nome);
        escritorios.Adicionar(escritorio);
        await uow.SaveChangesAsync(ct);
        return escritorio.Id;
    }
}
