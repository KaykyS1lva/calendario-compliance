using Calendario.Application.Abstacoes;
using Microsoft.Extensions.Hosting;

namespace Calendario.Infrastructure.Armazenamento;

/// <summary>
/// File storage dos comprovantes em disco: App_Data/Comprovantes/{escritorio}/{pendencia}/{hash}{ext}.
/// O hash no nome garante deduplicação e imutabilidade (mesmo conteúdo = mesmo arquivo).
/// </summary>
public sealed class ComprovanteStorageEmDisco(IHostEnvironment ambiente) : IComprovanteStorage
{
    private string Raiz => Path.Combine(ambiente.ContentRootPath, "App_Data", "Comprovantes");

    public async Task<string> SalvarAsync(Guid escritorioId, Guid pendenciaId, string nomeArquivo,
        Stream conteudo, CancellationToken ct = default)
    {
        var extensao = Path.GetExtension(nomeArquivo);
        var hash = await System.Security.Cryptography.SHA256.HashDataAsync(conteudo, ct);
        var nomeArquivoHash = Convert.ToHexString(hash).ToLowerInvariant() + extensao;

        var caminhoRelativo = Path.Combine(escritorioId.ToString(), pendenciaId.ToString(), nomeArquivoHash);
        var caminhoFisico = Path.Combine(Raiz, caminhoRelativo);

        Directory.CreateDirectory(Path.GetDirectoryName(caminhoFisico)!);

        conteudo.Position = 0;
        await using var destino = File.Create(caminhoFisico);
        await conteudo.CopyToAsync(destino, ct);

        return caminhoRelativo;
    }

    public Task<(Stream Conteudo, string NomeArquivo)> AbrirAsync(string caminho, CancellationToken ct = default)
    {
        // Proteção contra path traversal: normaliza e exige que fique dentro da raiz.
        var caminhoFisico = Path.GetFullPath(Path.Combine(Raiz, caminho));
        if (!caminhoFisico.StartsWith(Raiz, StringComparison.OrdinalIgnoreCase) || !File.Exists(caminhoFisico))
            throw new FileNotFoundException("Comprovante não encontrado.");

        var nomeArquivo = Path.GetFileName(caminhoFisico);
        return Task.FromResult<(Stream, string)>((File.OpenRead(caminhoFisico), nomeArquivo));
    }
}
