using Calendario.Application.Clientes.Importacao;
using FluentAssertions;
using Xunit;

namespace Calendario.Application.Tests.Importacao;

public class CsvClientesParserTests
{
    [Fact]
    public void Ler_com_cabecalho_mapeia_as_colunas()
    {
        var csv = """
                  RazaoSocial;Cnpj;Regime;CNAE
                  Padaria Pão Nosso;11.222.333/0001-81;Simples;1091-1/00
                  """;

        var linhas = CsvClientesParser.Ler(csv);

        linhas.Should().HaveCount(1);
        linhas[0].RazaoSocial.Should().Be("Padaria Pão Nosso");
        linhas[0].Cnpj.Should().Be("11.222.333/0001-81");
        linhas[0].Regime.Should().Be("Simples");
        linhas[0].Cnae.Should().Be("1091-1/00");
        linhas[0].Numero.Should().Be(2, "linha 1 é o cabeçalho");
    }

    [Fact]
    public void Ler_sem_cabecalho_assume_ordem_padrao_e_importa_a_primeira_linha()
    {
        var csv = "Padaria Pão Nosso;11.222.333/0001-81;Simples;1091-1/00";

        var linhas = CsvClientesParser.Ler(csv);

        linhas.Should().HaveCount(1);
        linhas[0].RazaoSocial.Should().Be("Padaria Pão Nosso");
    }

    [Fact]
    public void Ler_aceita_colunas_em_qualquer_ordem()
    {
        var csv = """
                  Cnpj;RazaoSocial;Regime
                  11.222.333/0001-81;Padaria Pão Nosso;Simples
                  """;

        var linhas = CsvClientesParser.Ler(csv);

        linhas[0].RazaoSocial.Should().Be("Padaria Pão Nosso");
        linhas[0].Cnpj.Should().Be("11.222.333/0001-81");
        linhas[0].Cnae.Should().BeNull("coluna ausente é opcional");
    }

    [Fact]
    public void Ler_ignora_linhas_vazias()
    {
        var csv = "RazaoSocial;Cnpj;Regime;CNAE\r\n\r\nPadaria Pão Nosso;11.222.333/0001-81;Simples\r\n\r\n";

        var linhas = CsvClientesParser.Ler(csv);

        linhas.Should().HaveCount(1);
    }

    [Fact]
    public void Ler_aceita_quebra_de_linha_unix()
    {
        var csv = "RazaoSocial;Cnpj;Regime\nPadaria Pão Nosso;11.222.333/0001-81;Simples";

        var linhas = CsvClientesParser.Ler(csv);

        linhas.Should().HaveCount(1);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   \r\n  ")]
    public void Ler_com_conteudo_vazio_lanca_excecao(string conteudo)
    {
        var act = () => CsvClientesParser.Ler(conteudo);

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Ler_aceita_campos_com_aspas()
    {
        var csv = "\"RazaoSocial\";\"Cnpj\";\"Regime\"\n\"Padaria Pão Nosso\";11.222.333/0001-81;Simples";

        var linhas = CsvClientesParser.Ler(csv);

        linhas[0].RazaoSocial.Should().Be("Padaria Pão Nosso");
    }
}
