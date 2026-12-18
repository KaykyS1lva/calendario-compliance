using Calendario.Domain.Common;
using Calendario.Domain.ValueObjects;
using FluentAssertions;
using Xunit;

namespace Calendario.Domain.Tests.ValueObjects;

public class CompetenciaTests
{
    [Fact]
    public void Criar_com_ano_e_mes_validos()
    {
        var competencia = Competencia.Criar(2025, 3);

        competencia.Ano.Should().Be(2025);
        competencia.Mes.Should().Be(3);
    }

    [Theory]
    [InlineData(2025, 0)]
    [InlineData(2025, 13)]
    public void Criar_com_mes_invalido_lanca_DomainException(int ano, int mes)
    {
        var act = () => Competencia.Criar(ano, mes);

        act.Should().Throw<DomainException>().WithMessage("*mês*");
    }

    [Fact]
    public void Criar_com_ano_abaixo_do_minimo_lanca_DomainException()
    {
        var act = () => Competencia.Criar(1999, 1);

        act.Should().Throw<DomainException>().WithMessage("*ano*");
    }

    [Fact]
    public void De_extrai_competencia_de_uma_data()
    {
        var competencia = Competencia.De(new DateOnly(2025, 11, 20));

        competencia.Should().Be(Competencia.Criar(2025, 11));
    }

    [Theory]
    [InlineData(2025, 12, 1, 2026, 1)]   // virada de ano
    [InlineData(2025, 1, -1, 2024, 12)]   // retrocede para o ano anterior
    [InlineData(2025, 1, 13, 2026, 2)]     // mais de um ano
    [InlineData(2025, 6, 0, 2025, 6)]     // offset zero
    public void AdicionarMeses_preserva_invariantes(int ano, int mes, int offset, int anoEsperado, int mesEsperado)
    {
        var resultado = Competencia.Criar(ano, mes).AdicionarMeses(offset);

        resultado.Should().Be(Competencia.Criar(anoEsperado, mesEsperado));
    }

    [Fact]
    public void ToString_formato_ano_mes()
    {
        Competencia.Criar(2025, 3).ToString().Should().Be("2025-03");
    }
}
