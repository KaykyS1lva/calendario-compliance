using Calendario.Domain.Clientes;
using Calendario.Domain.Common;
using FluentAssertions;
using Xunit;

namespace Calendario.Domain.Tests.Clientes;

public class ClienteEmpresaTests
{
    private const string CnpjValido = "11222333000181";

    [Fact]
    public void Criar_produz_cliente_ativo_com_id()
    {
        var cliente = ClienteEmpresa.Criar("Padaria Pão Nosso LTDA", CnpjValido, RegimeTributario.SimplesNacional);

        cliente.Id.Should().NotBe(Guid.Empty);
        cliente.RazaoSocial.Should().Be("Padaria Pão Nosso LTDA");
        cliente.Cnpj.Numero.Should().Be(CnpjValido);
        cliente.Regime.Should().Be(RegimeTributario.SimplesNacional);
        cliente.Ativo.Should().BeTrue("cliente novo nasce ativo");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Criar_com_razao_social_vazia_lanca_DomainException(string razaoSocial)
    {
        var act = () => ClienteEmpresa.Criar(razaoSocial, CnpjValido, RegimeTributario.SimplesNacional);

        act.Should().Throw<DomainException>().WithMessage("*razão social*");
    }

    [Fact]
    public void Criar_com_cnpj_invalido_lanca_DomainException()
    {
        var act = () => ClienteEmpresa.Criar("Empresa LTDA", "11222333000182", RegimeTributario.LucroPresumido);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void AlterarRegime_atualiza_o_regime()
    {
        var cliente = ClienteEmpresa.Criar("Empresa LTDA", CnpjValido, RegimeTributario.SimplesNacional);

        cliente.AlterarRegime(RegimeTributario.LucroPresumido);

        cliente.Regime.Should().Be(RegimeTributario.LucroPresumido);
    }

    [Fact]
    public void Inativar_e_reativar_alternam_o_flag()
    {
        var cliente = ClienteEmpresa.Criar("Empresa LTDA", CnpjValido, RegimeTributario.SimplesNacional);

        cliente.Inativar();
        cliente.Ativo.Should().BeFalse("inativo não gera pendências (Regra #6)");

        cliente.Reativar();
        cliente.Ativo.Should().BeTrue();
    }
}
