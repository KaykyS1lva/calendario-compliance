using Calendario.Domain.Common;
using Calendario.Domain.ValueObjects;

namespace Calendario.Domain.Obrigacoes;

/// <summary>
/// Catálogo de tipos de obrigação (M2). Seed pré-cadastrado + editável por escritório.
/// </summary>
public sealed class TipoObrigacao
{
    public string Codigo { get; }
    public string Nome { get; }
    public Frequencia Frequencia { get; }
    public RegraPrazo RegraPrazo { get; }
    public IReadOnlyList<RegimeTributario> AplicaA { get; }

    private TipoObrigacao(string codigo, string nome, Frequencia frequencia,
        RegraPrazo regraPrazo, IReadOnlyList<RegimeTributario> aplicaA)
        => (Codigo, Nome, Frequencia, RegraPrazo, AplicaA) = (codigo, nome, frequencia, regraPrazo, aplicaA);

    public static TipoObrigacao Criar(string codigo, string nome, Frequencia frequencia,
        RegraPrazo regraPrazo, IReadOnlyList<RegimeTributario> aplicaA)
    {
        if (string.IsNullOrWhiteSpace(codigo))
            throw new DomainException("Código da obrigação é obrigatório.");
        if (string.IsNullOrWhiteSpace(nome))
            throw new DomainException("Nome da obrigação é obrigatório.");
        if (aplicaA.Count == 0)
            throw new DomainException($"Obrigação '{codigo}' deve aplicar-se a ao menos um regime tributário.");

        regraPrazo.ValidarOuFalhar();
        return new TipoObrigacao(codigo.Trim().ToUpperInvariant(), nome.Trim(), frequencia, regraPrazo, aplicaA);
    }

    public bool AplicaARegime(RegimeTributario regime) => AplicaA.Contains(regime);

    /// <summary>Regimes de todos os clientes — usado por ECD, EFD ICMS/IPI etc.</summary>
    public static RegimeTributario[] TodosRegimes =>
        [RegimeTributario.SimplesNacional, RegimeTributario.LucroPresumido, RegimeTributario.LucroReal];

    /// <summary>
    /// Catálogo padrão (M2). Competências anuais usam o mês 1 da competência como base
    /// (ex: DEFIS da competência 2026-01 → 31/03/2026).
    /// EFD ICMS/IPI aplica-se a indústrias/comércio — por ora, todos os regimes
    /// (refinamento por tipo de atividade fica para a semana de polimento).
    /// </summary>
    public static readonly IReadOnlyList<TipoObrigacao> CatalogoPadrao =
    [
        Criar("PGDAS-D", "Declaração do Simples Nacional", Frequencia.Mensal,
            RegraPrazo.DiaFixoDoMesSeguinte(20), [RegimeTributario.SimplesNacional]),

        Criar("DAS", "Documento de Arrecadação do Simples", Frequencia.Mensal,
            RegraPrazo.DiaFixoDoMesSeguinte(20), [RegimeTributario.SimplesNacional]),

        Criar("DCTF", "Declaração de Débitos e Créditos Tributários Federais", Frequencia.Mensal,
            RegraPrazo.DiaFixoDoMesSeguinte(25),
            [RegimeTributario.LucroPresumido, RegimeTributario.LucroReal]),

        Criar("DEFIS", "Declaração de Informações Socioeconômicas e Fiscais", Frequencia.Anual,
            RegraPrazo.DiaFixoSemAjuste(31, 2), [RegimeTributario.SimplesNacional]),

        Criar("ECD", "Escrituração Contábil Digital", Frequencia.Anual,
            new RegraPrazo(31, 4, true), TodosRegimes),

        Criar("EFD-ICMS-IPI", "Escrituração Fiscal Digital ICMS/IPI", Frequencia.Mensal,
            RegraPrazo.DiaFixoDoMesSeguinte(15), TodosRegimes),

        Criar("DARF-2089", "DARF IRPJ — Lucro Presumido", Frequencia.Mensal,
            RegraPrazo.UltimoDiaUtilDoMes(0), [RegimeTributario.LucroPresumido])
    ];
}
