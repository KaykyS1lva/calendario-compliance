using Calendario.Domain.Common;
using Calendario.Domain.Pendencias;
using Calendario.Domain.ValueObjects;

namespace Calendario.Application.Abstacoes;

/// <summary>
/// Tabela de feriados (nacionais + locais) usada pelo motor de prazos.
/// </summary>
public interface IFeriados
{
    Task<IReadOnlySet<DateOnly>> ObterAsync(CancellationToken ct = default);
}

public sealed record FiltroPendencias(
    Competencia? Competencia = null,
    Guid? ClienteId = null,
    StatusEntrega? Status = null,
    bool SomenteAtrasadas = false);

public interface IPendenciaRepository
{
    Task<ObrigacaoPendente?> ObterPorIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>Idempotência do job: já existe linha (cliente × tipo × competência)?</summary>
    Task<bool> ExisteAsync(Guid clienteId, string tipoCodigo, Competencia competencia, CancellationToken ct = default);

    Task<IReadOnlyList<ObrigacaoPendente>> ListarAsync(FiltroPendencias filtro, CancellationToken ct = default);

    void Adicionar(ObrigacaoPendente pendencia);
}

/// <summary>
/// Permite ao job em background definir o tenant ativo (o job não tem
/// usuário logado — itera todos os escritórios).
/// </summary>
public interface ITenantContext
{
    Guid EscritorioId { get; }
    void Definir(Guid escritorioId);
    void Limpar();
}
