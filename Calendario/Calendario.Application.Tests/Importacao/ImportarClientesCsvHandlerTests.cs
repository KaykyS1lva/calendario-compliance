using Calendario.Application.Clientes.Importacao;
using Calendario.Application.Tests.Fakes;
using Calendario.Domain.Clientes;
using Calendario.Domain.Common;
using FluentAssertions;
using Xunit;

namespace Calendario.Application.Tests.Importacao;

public class ImportarClientesCsvHandlerTests
{
    private readonly ClienteRepositoryFake _repo = new();
    private readonly UnitOfWorkFake _uow = new();
    private readonly ImportarClientesCsvHandler _handler;

    public ImportarClientesCsvHandlerTests() =>
        _handler = new ImportarClientesCsvHandler(new TenantFake(), _repo, _uow);

    [Fact]
    public async Task Importa_todas_as_linhas_validas()
    {
        var csv = """
                  RazaoSocial;Cnpj;Regime;CNAE
                  Padaria Pão Nosso;11.222.333/0001-81;Simples;1091-1/00
                  Auto Peças Veloze;20.238.525/0961-82;Presumido;4530-7/04
                  """;

        var resultado = await _handler.HandleAsync(csv);

        resultado.Sucesso.Should().BeTrue();
        resultado.Importados.Should().Be(2);
        _repo.Dados.Should().HaveCount(2);
        _uow.Commits.Should().Be(1);
    }

    [Fact]
    public async Task Linha_com_CNPJ_invalido_e_reportada_e_NAO_aborta_a_importacao()
    {
        var csv = """
                  RazaoSocial;Cnpj;Regime;CNAE
                  Padaria Pão Nosso;11.222.333/0001-81;Simples
                  Empresa Errada;11.111.111/1111-11;Simples
                  Auto Peças Veloze;20.238.525/0961-82;Presumido
                  """;

        var resultado = await _handler.HandleAsync(csv);

        resultado.Importados.Should().Be(2, "as duas linhas válidas devem entrar");
        resultado.Erros.Should().ContainSingle().Which
            .Linha.Should().Be(3)
            ;
        resultado.Erros[0].Motivo.Should().Contain("CNPJ inválido");
    }

    [Fact]
    public async Task Linha_com_regime_invalido_e_reportada()
    {
        var csv = """
                  RazaoSocial;Cnpj;Regime
                  Padaria Pão Nosso;11.222.333/0001-81;Simples
                  Empresa X;20.238.525/0961-82;NaoSei
                  """;

        var resultado = await _handler.HandleAsync(csv);

        resultado.Importados.Should().Be(1);
        resultado.Erros[0].Motivo.Should().Contain("Regime tributário inválido");
    }

    [Fact]
    public async Task CNPJ_duplicado_no_arquivo_e_reportado()
    {
        var csv = """
                  RazaoSocial;Cnpj;Regime
                  Padaria Pão Nosso;11.222.333/0001-81;Simples
                  Padaria Clone;11.222.333/0001-81;Simples
                  """;

        var resultado = await _handler.HandleAsync(csv);

        resultado.Importados.Should().Be(1);
        resultado.Erros[0].Motivo.Should().Contain("duplicado no arquivo");
    }

    [Fact]
    public async Task CNPJ_ja_cadastrado_no_escritorio_e_reportado()
    {
        _repo.Dados.Add(ClienteEmpresa.Criar("Padaria Original", "11222333000181", RegimeTributario.SimplesNacional));

        var csv = """
                  RazaoSocial;Cnpj;Regime
                  Padaria Outra;11.222.333/0001-81;Simples
                  Auto Peças Veloze;20.238.525/0961-82;Presumido
                  """;

        var resultado = await _handler.HandleAsync(csv);

        resultado.Importados.Should().Be(1);
        resultado.Erros[0].Motivo.Should().Contain("já cadastrado");
    }

    [Fact]
    public async Task Linha_sem_razao_social_e_reportada()
    {
        var csv = """
                  RazaoSocial;Cnpj;Regime
                  ;11.222.333/0001-81;Simples
                  """;

        var resultado = await _handler.HandleAsync(csv);

        resultado.Importados.Should().Be(0);
        resultado.Erros[0].Motivo.Should().Contain("Razão social");
    }

    [Fact]
    public async Task Nada_valido_nao_salva()
    {
        var csv = "RazaoSocial;Cnpj;Regime\n;;";

        var resultado = await _handler.HandleAsync(csv);

        resultado.Importados.Should().Be(0);
        _uow.Commits.Should().Be(0, "não há nada para persistir");
    }

    [Fact]
    public async Task Importacao_grava_o_CNAE_quando_presente()
    {
        var csv = """
                  RazaoSocial;Cnpj;Regime;CNAE
                  Padaria Pão Nosso;11.222.333/0001-81;Simples;1091-1/00
                  """;

        await _handler.HandleAsync(csv);

        _repo.Dados[0].Cnae.Should().Be("1091-1/00");
    }
}
