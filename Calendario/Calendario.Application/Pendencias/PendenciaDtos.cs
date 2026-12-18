using Calendario.Domain.Common;
using Calendario.Domain.ValueObjects;

namespace Calendario.Application.Pendencias;

/// <summary>Linha da tela de pendências (status 'Atrasada' já vem derivado).</summary>
public sealed record PendenciaDto(
    Guid Id,
    string ClienteRazaoSocial,
    string TipoCodigo,
    Competencia Competencia,
    DateOnly Prazo,
    StatusEntrega Status,
    bool Atrasada);

/// <summary>Resultado da geração de pendências de uma competência.</summary>
public sealed record ResultadoGeracaoPendencias(
    int Geradas,
    int JaExistentes,
    int ClientesAfetados)
{
    public int TotalAnalisadas => Geradas + JaExistentes;
}
