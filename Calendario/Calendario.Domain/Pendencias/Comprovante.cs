using System.Text.RegularExpressions;
using Calendario.Domain.Common;

namespace Calendario.Domain.Pendencias;

/// <summary>
/// Comprovante de entrega (upload do DARF/recibo) — Value Object.
/// Regra #4: não existe 'Entregue' sem comprovante. O hash SHA-256
/// prova que o arquivo anexado é exatamente o que foi enviado.
/// </summary>
public sealed partial record Comprovante
{
    public string NomeArquivo { get; }
    public long TamanhoBytes { get; }

    /// <summary>Hash SHA-256 do conteúdo (64 caracteres hexadecimais).</summary>
    public string HashSha256 { get; }

    /// <summary>Localização no file storage (relativa à raiz de armazenamento).</summary>
    public string Caminho { get; }

    private Comprovante(string nomeArquivo, long tamanhoBytes, string hashSha256, string caminho)
        => (NomeArquivo, TamanhoBytes, HashSha256, Caminho)
            = (nomeArquivo, tamanhoBytes, hashSha256, caminho);

    /// <summary>Construtor para materialização do EF Core — não usar no domínio.</summary>
    private Comprovante() : this("-", 0, new string('0', 64), "-") { }

    public static Comprovante Criar(string nomeArquivo, long tamanhoBytes, string hashSha256, string caminho)
    {
        if (string.IsNullOrWhiteSpace(nomeArquivo))
            throw new DomainException("Nome do arquivo do comprovante é obrigatório.");
        if (tamanhoBytes <= 0)
            throw new DomainException("Comprovante não pode ser um arquivo vazio.");
        if (!RegexHash64().IsMatch(hashSha256 ?? ""))
            throw new DomainException("Hash SHA-256 do comprovante inválido (esperados 64 hexadecimais).");
        if (string.IsNullOrWhiteSpace(caminho))
            throw new DomainException("Caminho de armazenamento do comprovante é obrigatório.");

        return new Comprovante(nomeArquivo.Trim(), tamanhoBytes, hashSha256.ToLowerInvariant(), caminho);
    }

    public override string ToString() => $"{NomeArquivo} (sha256:{HashSha256[..12]}…)";

    [GeneratedRegex("^[0-9a-fA-F]{64}$")]
    private static partial Regex RegexHash64();
}
