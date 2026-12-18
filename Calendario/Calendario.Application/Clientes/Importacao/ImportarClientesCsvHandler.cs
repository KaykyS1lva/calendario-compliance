using Calendario.Application.Abstacoes;
using Calendario.Domain.Clientes;
using Calendario.Domain.Common;
using Calendario.Domain.ValueObjects;

namespace Calendario.Application.Clientes.Importacao;

/// <summary>
/// Importa clientes em massa via CSV (M1 — a feature que faz o escritório migrar
/// da planilha). Linhas inválidas são REPORTADAS, não abortam a importação:
/// importar 40 clientes e falhar na linha 38 seria péssimo.
/// </summary>
public sealed class ImportarClientesCsvHandler(
    ICurrentTenant tenant,
    IClienteRepository clientes,
    IUnitOfWork uow)
{
    public async Task<ResultadoImportacao> HandleAsync(string conteudoCsv, CancellationToken ct = default)
    {
        var linhas = CsvClientesParser.Ler(conteudoCsv);
        var erros = new List<ErroImportacao>();
        var vistosNoArquivo = new HashSet<string>(StringComparer.Ordinal);
        var importados = 0;

        foreach (var linha in linhas)
        {
            var motivo = await ValidarLinhaAsync(linha, vistosNoArquivo, clientes, ct);

            if (motivo is not null)
            {
                erros.Add(new ErroImportacao(linha.Numero, linha.Conteudo, motivo));
                continue;
            }

            var cliente = ClienteEmpresa.Criar(linha.RazaoSocial!, linha.Cnpj!, ParseRegime(linha.Regime!));
            cliente.AlterarCnae(linha.Cnae);
            clientes.Adicionar(cliente);
            importados++;
        }

        if (importados > 0)
            await uow.SaveChangesAsync(ct);

        return new ResultadoImportacao
        {
            TotalLinhas = linhas.Count,
            Importados = importados,
            Erros = erros
        };
    }

    private async Task<string?> ValidarLinhaAsync(LinhaCsv linha, HashSet<string> vistos,
        IClienteRepository repositorio, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(linha.RazaoSocial))
            return "Razão social ausente.";

        if (string.IsNullOrWhiteSpace(linha.Cnpj))
            return "CNPJ ausente.";

        var digitos = new string(linha.Cnpj.Where(char.IsDigit).ToArray());
        if (!Cnpj.TryCriar(linha.Cnpj, out _))
            return $"CNPJ inválido: '{linha.Cnpj}'.";

        if (!vistos.Add(digitos))
            return $"CNPJ duplicado no arquivo: '{linha.Cnpj}'.";

        if (await repositorio.ObterPorCnpjAsync(digitos, ct) is not null)
            return $"CNPJ já cadastrado no escritório: '{linha.Cnpj}'.";

        if (!RegimeParser.TryParse(linha.Regime, out _))
            return $"Regime tributário inválido: '{linha.Regime}'.";

        return null;
    }

    private static RegimeTributario ParseRegime(string texto) =>
        RegimeParser.TryParse(texto, out var regime)
            ? regime
            : throw new DomainException($"Regime inválido: {texto}"); // inalcançável: validado antes
}
