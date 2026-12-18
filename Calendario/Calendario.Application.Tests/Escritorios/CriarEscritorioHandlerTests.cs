using Calendario.Application.Escritorios;
using Calendario.Application.Tests.Fakes;
using Calendario.Domain.Common;
using FluentAssertions;
using Xunit;

namespace Calendario.Application.Tests.Escritorios;

public class CriarEscritorioHandlerTests
{
    [Fact]
    public async Task Cria_escritorio_com_config_padrao()
    {
        var repos = new EscritorioRepositoryFake();
        var handler = new CriarEscritorioHandler(repos, new UnitOfWorkFake());

        var id = await handler.HandleAsync("Contabilidade Exemplo LTDA");

        id.Should().NotBe(Guid.Empty);
        repos.Dados.Should().ContainSingle()
            .Which.ConfigAlerta.DiasAntecipacao.Should().Be(5);
    }

    [Fact]
    public async Task Nome_vazio_lanca_DomainException()
    {
        var handler = new CriarEscritorioHandler(new EscritorioRepositoryFake(), new UnitOfWorkFake());

        var act = () => handler.HandleAsync("  ");

        await act.Should().ThrowAsync<DomainException>();
    }
}
