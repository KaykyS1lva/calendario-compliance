using Calendario.Domain.Common;

namespace Calendario.Application.Clientes.Importacao;

/// <summary>Resultado da importação: sucessos + erros por linha (nada aborta em bloco).</summary>
public sealed record ResultadoImportacao
{
    public int TotalLinhas { get; init; }
    public int Importados { get; init; }
    public IReadOnlyList<ErroImportacao> Erros { get; init; } = [];

    public bool Sucesso => Erros.Count == 0;
}

public sealed record ErroImportacao(int Linha, string Conteudo, string Motivo);
