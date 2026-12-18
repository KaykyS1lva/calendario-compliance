namespace Calendario.Application.Clientes.Importacao;

/// <summary>
/// Lê o CSV de clientes (delimitador ';' — padrão do Excel PT-BR).
/// Colunas (cabeçalho, qualquer ordem, sem acento): RazaoSocial;Cnpj;Regime;CNAE (opcional).
/// Funciona com ou sem linha de cabeçalho.
/// </summary>
public static class CsvClientesParser
{
    private static readonly Dictionary<string, int> ColunasPadrao = new()
    {
        ["razaosocial"] = 0,
        ["cnpj"] = 1,
        ["regime"] = 2,
        ["cnae"] = 3
    };

    public static IReadOnlyList<LinhaCsv> Ler(string conteudo)
    {
        if (string.IsNullOrWhiteSpace(conteudo))
            throw new InvalidOperationException("Arquivo CSV vazio.");

        var linhas = conteudo
            .Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.Trim())
            .Where(l => l.Length > 0)
            .ToList();

        if (linhas.Count == 0)
            throw new InvalidOperationException("Arquivo CSV sem linhas.");

        var temCabecalho = TemCabecalho(linhas[0]);
        var colunas = temCabecalho ? MapearCabecalho(linhas[0]) : ColunasPadrao;
        var primeira = temCabecalho ? 1 : 0;

        var registros = new List<LinhaCsv>();
        for (var i = primeira; i < linhas.Count; i++)
        {
            var campos = linhas[i].Split(';');
            registros.Add(new LinhaCsv(
                Numero: i + 1, // 1-based, contando o cabeçalho quando houver
                Conteudo: linhas[i],
                RazaoSocial: Valor(colunas, campos, "razaosocial"),
                Cnpj: Valor(colunas, campos, "cnpj"),
                Regime: Valor(colunas, campos, "regime"),
                Cnae: Valor(colunas, campos, "cnae")));
        }

        return registros;
    }

    /// <summary>Se a primeira linha é cabeçalho (contém "cnpj" ou "razaosocial").</summary>
    public static bool TemCabecalho(string primeiraLinha) =>
        primeiraLinha.Split(';').Select(Normalizar).Any(c => c is "cnpj" or "razaosocial");

    private static Dictionary<string, int> MapearCabecalho(string linha)
    {
        var normalizados = linha.Split(';').Select(Normalizar).ToList();
        return normalizados.Select((nome, idx) => (nome, idx)).ToDictionary();
    }

    private static string? Valor(Dictionary<string, int> colunas, string[] campos, string nome)
    {
        if (!colunas.TryGetValue(nome, out var idx) || idx >= campos.Length)
            return null;
        var valor = campos[idx].Trim().Trim('"');
        return valor.Length == 0 ? null : valor;
    }

    private static string Normalizar(string valor) =>
        new(valor.Trim().Trim('"')
            .ToLowerInvariant()
            .Where(c => !char.IsWhiteSpace(c) && c != '-' && c != '_')
            .ToArray());
}

/// <summary>Uma linha do CSV, com número original para reportar erros.</summary>
public sealed record LinhaCsv(
    int Numero,
    string Conteudo,
    string? RazaoSocial,
    string? Cnpj,
    string? Regime,
    string? Cnae);
