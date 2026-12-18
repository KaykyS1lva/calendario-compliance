using Calendario.Domain.Common;
using Calendario.Domain.Prazos;
using Calendario.Domain.Obrigacoes;
using Calendario.Domain.ValueObjects;
using FluentAssertions;
using Xunit;

namespace Calendario.Domain.Tests.Obrigacoes;

public class TipoObrigacaoTests
{
    [Fact]
    public void Catalogo_padrao_tem_os_sete_tipos_do_MVP()
    {
        var codigos = TipoObrigacao.CatalogoPadrao.Select(t => t.Codigo).ToList();

        codigos.Should().BeEquivalentTo(
            ["PGDAS-D", "DAS", "DCTF", "DEFIS", "ECD", "EFD-ICMS-IPI", "DARF-2089"]);
    }

    [Theory]
    [InlineData("PGDAS-D", RegimeTributario.SimplesNacional, true)]
    [InlineData("PGDAS-D", RegimeTributario.LucroPresumido, false)]
    [InlineData("DAS", RegimeTributario.SimplesNacional, true)]
    [InlineData("DCTF", RegimeTributario.LucroPresumido, true)]
    [InlineData("DCTF", RegimeTributario.LucroReal, true)]
    [InlineData("DCTF", RegimeTributario.SimplesNacional, false)]
    [InlineData("DEFIS", RegimeTributario.SimplesNacional, true)]
    [InlineData("DARF-2089", RegimeTributario.LucroPresumido, true)]
    [InlineData("DARF-2089", RegimeTributario.SimplesNacional, false)]
    [InlineData("ECD", RegimeTributario.LucroReal, true)]
    public void AplicaARegime_respeita_o_catalogo(string codigo, RegimeTributario regime, bool esperado)
    {
        var tipo = TipoObrigacao.CatalogoPadrao.Single(t => t.Codigo == codigo);

        tipo.AplicaARegime(regime).Should().Be(esperado);
    }

    [Fact]
    public void DEFIS_da_competencia_anual_2026_vence_em_31_de_marco()
    {
        var defis = TipoObrigacao.CatalogoPadrao.Single(t => t.Codigo == "DEFIS");

        var prazo = new MotorPrazos().Calcular(defis.RegraPrazo, Competencia.Criar(2026, 1), new HashSet<DateOnly>());

        prazo.Should().Be(new DateOnly(2026, 3, 31));
    }

    [Fact]
    public void Criar_com_codigo_vazio_lanca_DomainException()
    {
        var act = () => TipoObrigacao.Criar("", "Nome", Frequencia.Mensal,
            RegraPrazo.DiaFixoDoMesSeguinte(20), [RegimeTributario.SimplesNacional]);

        act.Should().Throw<DomainException>().WithMessage("*código*");
    }

    [Fact]
    public void Criar_sem_regimes_aplicaveis_lanca_DomainException()
    {
        var act = () => TipoObrigacao.Criar("XXX", "Nome", Frequencia.Mensal,
            RegraPrazo.DiaFixoDoMesSeguinte(20), []);

        act.Should().Throw<DomainException>().WithMessage("*regime*");
    }

    [Fact]
    public void Criar_com_regra_invalida_lanca_DomainException()
    {
        var act = () => TipoObrigacao.Criar("XXX", "Nome", Frequencia.Mensal,
            new RegraPrazo(0, 1, true), [RegimeTributario.SimplesNacional]);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Criar_normaliza_codigo_para_maiusculas()
    {
        var tipo = TipoObrigacao.Criar(" pgdas-d ", "Nome", Frequencia.Mensal,
            RegraPrazo.DiaFixoDoMesSeguinte(20), [RegimeTributario.SimplesNacional]);

        tipo.Codigo.Should().Be("PGDAS-D");
    }
}
