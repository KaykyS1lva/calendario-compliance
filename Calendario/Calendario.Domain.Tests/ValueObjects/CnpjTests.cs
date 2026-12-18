using Calendario.Domain.Common;
using Calendario.Domain.ValueObjects;
using FluentAssertions;
using Xunit;

namespace Calendario.Domain.Tests.ValueObjects;

public class CnpjTests
{
    private const string CnpjValido = "11222333000181"; // 11.222.333/0001-81

    [Fact]
    public void Criar_com_cnpj_valido_armazena_apenas_digitos()
    {
        var cnpj = Cnpj.Criar("11.222.333/0001-81");

        cnpj.Numero.Should().Be(CnpjValido);
    }

    [Fact]
    public void Formato_e_digitos_puros_produzem_CNPJ_iguais()
    {
        var formatado = Cnpj.Criar("11.222.333/0001-81");
        var puro = Cnpj.Criar(CnpjValido);

        formatado.Should().Be(puro);
        formatado.GetHashCode().Should().Be(puro.GetHashCode());
    }

    [Theory]
    [InlineData("11222333000182")]  // DV1 errado
    [InlineData("11222333000191")]  // DV2 errado
    [InlineData("11111111111111")]  // todos os dígitos iguais
    [InlineData("1234567890")]      // menos de 14 dígitos
    [InlineData("112223330001811")] // mais de 14 dígitos
    [InlineData("")]                // vazio
    [InlineData("  ")]             // whitespace
    public void Criar_com_cnpj_invalido_lanca_DomainException(string valor)
    {
        var act = () => Cnpj.Criar(valor);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void TryCriar_retorna_false_para_cnpj_invalido()
    {
        var ok = Cnpj.TryCriar("11222333000182", out var cnpj);

        ok.Should().BeFalse();
        cnpj.Should().BeNull();
    }

    [Fact]
    public void TryCriar_retorna_true_para_cnpj_valido()
    {
        var ok = Cnpj.TryCriar(CnpjValido, out var cnpj);

        ok.Should().BeTrue();
        cnpj.Should().NotBeNull();
    }

    [Fact]
    public void ToString_formata_com_mascara()
    {
        var cnpj = Cnpj.Criar(CnpjValido);

        cnpj.ToString().Should().Be("11.222.333/0001-81");
    }
}
