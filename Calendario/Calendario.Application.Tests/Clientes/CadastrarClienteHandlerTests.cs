using Calendario.Application.Clientes;
using Calendario.Application.Tests.Fakes;
using Calendario.Domain.Common;
using FluentAssertions;
using FluentValidation;
using Xunit;

namespace Calendario.Application.Tests.Clientes;

public class CadastrarClienteHandlerTests
{
    private readonly ClienteRepositoryFake _repo = new();
    private readonly CadastrarClienteHandler _handler;

    public CadastrarClienteHandlerTests() =>
        _handler = new CadastrarClienteHandler(new TenantFake(), _repo, new UnitOfWorkFake());

    [Fact]
    public async Task Cadastra_cliente_valido()
    {
        var id = await _handler.HandleAsync(
            new CadastrarClienteCommand("Padaria Pão Nosso", "11.222.333/0001-81", "Simples"));

        id.Should().NotBe(Guid.Empty);
        _repo.Dados.Should().ContainSingle();
    }

    [Fact]
    public async Task CNPJ_duplicado_no_escritorio_lanca_DomainException()
    {
        await _handler.HandleAsync(new CadastrarClienteCommand("Padaria", "11.222.333/0001-81", "Simples"));

        var act = () => _handler.HandleAsync(
            new CadastrarClienteCommand("Outra Padaria", "11222333000181", "Simples"));

        (await act.Should().ThrowAsync<DomainException>())
            .WithMessage("*já existe*");
    }

    [Fact]
    public async Task Regime_invalido_lanca_DomainException()
    {
        var act = () => _handler.HandleAsync(
            new CadastrarClienteCommand("Padaria", "11.222.333/0001-81", "NaoSei"));

        await act.Should().ThrowAsync<DomainException>().WithMessage("*Regime*");
    }

    [Fact]
    public async Task Campos_vazios_falham_na_validacao_FluentValidation()
    {
        var act = () => _handler.HandleAsync(new CadastrarClienteCommand("", "", ""));

        await act.Should().ThrowAsync<ValidationException>();
    }
}

public class RegimeParserTests
{
    [Theory]
    [InlineData("Simples", RegimeTributario.SimplesNacional)]
    [InlineData("Simples Nacional", RegimeTributario.SimplesNacional)]
    [InlineData("simples-nacional", RegimeTributario.SimplesNacional)]
    [InlineData("Presumido", RegimeTributario.LucroPresumido)]
    [InlineData("Lucro Presumido", RegimeTributario.LucroPresumido)]
    [InlineData("Real", RegimeTributario.LucroReal)]
    [InlineData("LUCRO REAL", RegimeTributario.LucroReal)]
    public void TryParse_aceita_variacoes_comuns(string texto, RegimeTributario esperado)
    {
        RegimeParser.TryParse(texto, out var regime).Should().BeTrue();
        regime.Should().Be(esperado);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("NaoSei")]
    [InlineData("MEI")]
    public void TryParse_rejeita_textos_invalidos(string? texto)
    {
        RegimeParser.TryParse(texto, out _).Should().BeFalse();
    }
}
