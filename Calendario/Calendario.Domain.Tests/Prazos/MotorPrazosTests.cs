using Calendario.Domain.Common;
using Calendario.Domain.Prazos;
using Calendario.Domain.Obrigacoes;
using Calendario.Domain.ValueObjects;
using FluentAssertions;
using Xunit;

namespace Calendario.Domain.Tests.Prazos;

public class MotorPrazosTests
{
    private readonly MotorPrazos _motor = new();
    private static readonly HashSet<DateOnly> SemFeriados = [];

    private static DateOnly Calcular(RegraPrazo regra, Competencia competencia,
        IReadOnlySet<DateOnly>? feriados = null, IReadOnlyList<Prorrogacao>? prorrogacoes = null) =>
        new MotorPrazos().Calcular(regra, competencia, feriados ?? SemFeriados, prorrogacoes);

    // ── Regra padrão: dia fixo do mês seguinte ──────────────────────────

    [Fact]
    public void Dia_fixo_em_dia_util_calcula_direto()
    {
        // PGDAS-D da competência 05/2025 → dia 20 de junho/2025 (sexta-feira)
        var prazo = Calcular(RegraPrazo.DiaFixoDoMesSeguinte(20), Competencia.Criar(2025, 5));

        prazo.Should().Be(new DateOnly(2025, 6, 20));
    }

    [Fact]
    public void Dia_fixo_caindo_no_domingo_antecipa_para_sexta()
    {
        // Competência 06/2025 → 20/07/2025 é domingo → antecipa para sexta 18/07
        var prazo = Calcular(RegraPrazo.DiaFixoDoMesSeguinte(20), Competencia.Criar(2025, 6));

        prazo.Should().Be(new DateOnly(2025, 7, 18));
    }

    [Fact]
    public void Dia_fixo_caindo_no_sabado_antecipa_para_sexta()
    {
        // Competência 08/2025 → 20/09/2025 é sábado → antecipa para sexta 19/09
        var prazo = Calcular(RegraPrazo.DiaFixoDoMesSeguinte(20), Competencia.Criar(2025, 8));

        prazo.Should().Be(new DateOnly(2025, 9, 19));
    }

    [Fact]
    public void Dia_fixo_caindo_em_feriado_antecipa_para_dia_util_anterior()
    {
        // DCTF da competência 06/2025 → 25/07/2025 (sexta), mas é feriado → 24/07
        var feriados = new HashSet<DateOnly> { new(2025, 7, 25) };

        var prazo = Calcular(RegraPrazo.DiaFixoDoMesSeguinte(25), Competencia.Criar(2025, 6), feriados);

        prazo.Should().Be(new DateOnly(2025, 7, 24));
    }

    [Fact]
    public void Feriado_em_cadeia_antecipa_ate_o_primeiro_dia_util()
    {
        // 20/07/2025 é domingo; 18/07 (sexta) e 19/07 (sábado, feriado municipal).
        // Antecipa: dom → sáb(feriado) → sex(feriado) → qui 17/07
        var feriados = new HashSet<DateOnly> { new(2025, 7, 18), new(2025, 7, 19) };

        var prazo = Calcular(RegraPrazo.DiaFixoDoMesSeguinte(20), Competencia.Criar(2025, 6), feriados);

        prazo.Should().Be(new DateOnly(2025, 7, 17));
    }

    [Fact]
    public void Antecipacao_pode_cruzar_para_o_mes_anterior()
    {
        // Prazo 01/05/2025 (quinta) é feriado nacional (Dia do Trabalho) → 30/04
        var feriados = new HashSet<DateOnly> { new(2025, 5, 1) };

        var prazo = Calcular(new RegraPrazo(1, 4, true), Competencia.Criar(2025, 1), feriados);

        prazo.Should().Be(new DateOnly(2025, 4, 30));
    }

    // ── Clamp de dia base ──────────────────────────────────────────────

    [Theory]
    [InlineData(4, 30)]   // abril tem 30 dias
    [InlineData(2, 28)]   // fevereiro/2025 (não bissexto) tem 28
    [InlineData(6, 30)]   // junho tem 30
    public void Dia_base_31_em_mes_mais_curto_usa_o_ultimo_dia_do_mes(int mesCompetencia, int diaEsperado)
    {
        // DARF 2089: último dia útil do próprio mês (offset 0)
        var prazo = Calcular(RegraPrazo.UltimoDiaUtilDoMes(0), Competencia.Criar(2025, mesCompetencia));

        prazo.Should().Be(new DateOnly(2025, mesCompetencia, diaEsperado));
    }

    // ── Sem ajuste de dias úteis ────────────────────────────────────────

    [Fact]
    public void Regra_sem_dias_uteis_mantem_a_data_mesmo_caindo_no_domingo()
    {
        // DEFIS: 31/03, sem ajuste. Competência anual 2026-01 → 31/03/2026 (terça)
        var prazo = Calcular(RegraPrazo.DiaFixoSemAjuste(31, 2), Competencia.Criar(2026, 1));

        prazo.Should().Be(new DateOnly(2026, 3, 31));
    }

    [Fact]
    public void Regra_sem_dias_uteis_nao_move_data_que_cai_em_fim_de_semana()
    {
        // 20/07/2025 é domingo, mas a regra manda não ajustar
        var prazo = Calcular(RegraPrazo.DiaFixoSemAjuste(20, 1), Competencia.Criar(2025, 6));

        prazo.Should().Be(new DateOnly(2025, 7, 20));
    }

    // ── Regras reais do catálogo (integração regra + motor) ─────────────

    [Fact]
    public void ECD_ultimo_dia_util_de_maio_ajusta_sabado_para_sexta()
    {
        // ECD da competência anual 2025-01 → 31/05/2025 é sábado → 30/05
        var ecd = TipoObrigacao.CatalogoPadrao.Single(t => t.Codigo == "ECD");

        var prazo = Calcular(ecd.RegraPrazo, Competencia.Criar(2025, 1));

        prazo.Should().Be(new DateOnly(2025, 5, 30));
    }

    // ── Prorrogações por portaria (Regra crítica #2) ────────────────────

    [Fact]
    public void Prorrogacao_por_portaria_vez_a_regra_padrao()
    {
        // "DCTF de 03/2026 → prazo 31/03/2026 por portaria X"
        var prorrogacoes = new List<Prorrogacao>
        {
            new("DCTF", Competencia.Criar(2026, 3), new DateOnly(2026, 3, 31), "Portaria 123/2026")
        };

        var prazo = Calcular(RegraPrazo.DiaFixoDoMesSeguinte(25), Competencia.Criar(2026, 3),
            prorrogacoes: prorrogacoes);

        prazo.Should().Be(new DateOnly(2026, 3, 31));
    }

    [Fact]
    public void Prorrogacao_de_outra_competencia_nao_se_aplica()
    {
        var prorrogacoes = new List<Prorrogacao>
        {
            new("DCTF", Competencia.Criar(2026, 3), new DateOnly(2026, 3, 31), "Portaria 123/2026")
        };

        // Competência 02/2026 não tem prorrogação → regra padrão: 25/03/2026
        var prazo = Calcular(RegraPrazo.DiaFixoDoMesSeguinte(25), Competencia.Criar(2026, 2),
            prorrogacoes: prorrogacoes);

        prazo.Should().Be(new DateOnly(2026, 3, 25));
    }

    // ── Validação de regras inválidas ───────────────────────────────────

    [Theory]
    [InlineData(0, 1)]
    [InlineData(32, 1)]
    public void Regra_com_dia_base_invalido_lanca_DomainException(int diaBase, int offset)
    {
        var act = () => Calcular(new RegraPrazo(diaBase, offset, true), Competencia.Criar(2025, 1));

        act.Should().Throw<DomainException>().WithMessage("*dia base*");
    }

    [Fact]
    public void Regra_com_offset_negativo_lanca_DomainException()
    {
        var act = () => Calcular(new RegraPrazo(20, -1, true), Competencia.Criar(2025, 1));

        act.Should().Throw<DomainException>().WithMessage("*negativo*");
    }

    // ── EhDiaUtil ──────────────────────────────────────────────────────

    [Theory]
    [InlineData(2025, 7, 21, true)]   // segunda
    [InlineData(2025, 7, 19, false)]  // sábado
    [InlineData(2025, 7, 20, false)]  // domingo
    public void EhDiaUtil_considera_fim_de_semana(int ano, int mes, int dia, bool esperado)
    {
        _motor.EhDiaUtil(new DateOnly(ano, mes, dia), SemFeriados).Should().Be(esperado);
    }

    [Fact]
    public void EhDiaUtil_considera_feriado_da_tabela()
    {
        var feriados = new HashSet<DateOnly> { new(2025, 9, 7) }; // Independência

        _motor.EhDiaUtil(new DateOnly(2025, 9, 7), feriados).Should().BeFalse();
    }
}
