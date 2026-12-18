using Calendario.Domain.Common;
using Calendario.Domain.Escritorios;
using Calendario.Domain.ValueObjects;
using FluentAssertions;
using Xunit;

namespace Calendario.Domain.Tests.Escritorios;

public class EscritorioTests
{
    [Fact]
    public void Criar_produz_escritorio_com_config_padrao()
    {
        var escritorio = Escritorio.Criar("Contabilidade Exemplo LTDA");

        escritorio.Id.Should().NotBe(Guid.Empty);
        escritorio.Nome.Should().Be("Contabilidade Exemplo LTDA");
        escritorio.ConfigAlerta.DiasAntecipacao.Should().Be(ConfigAlerta.Padrão);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Criar_com_nome_vazio_lanca_DomainException(string nome)
    {
        var act = () => Escritorio.Criar(nome);

        act.Should().Throw<DomainException>().WithMessage("*escritório*");
    }

    [Fact]
    public void ConfigurarAlerta_valida_o_intervalo()
    {
        var escritorio = Escritorio.Criar("Exemplo");

        escritorio.ConfigurarAlerta(10);
        escritorio.ConfigAlerta.DiasAntecipacao.Should().Be(10);

        var act = () => escritorio.ConfigurarAlerta(31);
        act.Should().Throw<DomainException>().WithMessage("*1 e 30*");
    }
}
