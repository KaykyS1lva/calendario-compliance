using Calendario.Application.Abstacoes;
using Calendario.Domain.Pendencias;

namespace Calendario.Application.Tests.Fakes;

public sealed class EntregaRepositoryFake : IEntregaRepository
{
    public List<Entrega> Dados { get; } = [];

    public Task<Entrega?> ObterPorIdAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(Dados.FirstOrDefault(e => e.Id == id));

    public Task<int> ContarEntreguesDesdeAsync(DateTime desde, CancellationToken ct = default) =>
        Task.FromResult(Dados.Count(e => e.EntregueEm >= desde));

    public void Adicionar(Entrega entrega) => Dados.Add(entrega);
}

public sealed class AuditoriaRepositoryFake : IAuditoriaRepository
{
    public List<EventoAuditoria> Dados { get; } = [];

    public void Adicionar(EventoAuditoria evento) => Dados.Add(evento);

    public Task<IReadOnlyList<EventoAuditoria>> ListarPorPendenciaAsync(Guid pendenciaId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<EventoAuditoria>>(
            Dados.Where(e => e.PendenciaId == pendenciaId)
                 .OrderByDescending(e => e.OcorridoEm).ToList());
}

public sealed class UsuarioAtualFake : IUsuarioAtual
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Nome { get; set; } = "Maria Auxiliar";
    public string Email { get; set; } = "maria@exemplo.com.br";
    public bool EhDono { get; set; }
}

public sealed class ComprovanteStorageFake : IComprovanteStorage
{
    public List<(string Caminho, byte[] Conteudo)> Salvos { get; } = [];

    public Task<string> SalvarAsync(Guid escritorioId, Guid pendenciaId, string nomeArquivo,
        Stream conteudo, CancellationToken ct = default)
    {
        using var ms = new MemoryStream();
        conteudo.Position = 0;
        conteudo.CopyTo(ms);
        var caminho = $"{escritorioId}/{pendenciaId}/{nomeArquivo}";
        Salvos.Add((caminho, ms.ToArray()));
        return Task.FromResult(caminho);
    }

    public Task<(Stream Conteudo, string NomeArquivo)> AbrirAsync(string caminho, CancellationToken ct = default)
    {
        var salvo = Salvos.First(s => s.Caminho == caminho);
        return Task.FromResult<(Stream, string)>((new MemoryStream(salvo.Conteudo), caminho));
    }
}
