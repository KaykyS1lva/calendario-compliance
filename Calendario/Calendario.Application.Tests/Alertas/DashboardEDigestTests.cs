using Calendario.Application.Alertas;
using Calendario.Application.Dashboard;
using Calendario.Application.Pendencias;
using Calendario.Application.Tests.Fakes;
using Calendario.Domain.Clientes;
using Calendario.Domain.Common;
using Calendario.Domain.Escritorios;
using Calendario.Domain.Obrigacoes;
using Calendario.Domain.Pendencias;
using Calendario.Domain.ValueObjects;
using FluentAssertions;
using Xunit;

namespace Calendario.Application.Tests.Alertas;

public class DashboardEDigestTests
{
    private readonly ClienteRepositoryFake _clientes = new();
    private readonly PendenciaRepositoryFake _pendencias = new();
    private readonly EntregaRepositoryFake _entregas = new();
    private readonly EscritorioRepositoryFake _escritorios = new();
    private readonly TenantFake _tenant = new();

    private readonly ListarPendenciasHandler _listar;

    public DashboardEDigestTests()
    {
        _listar = new ListarPendenciasHandler(_pendencias, _clientes);

        var escritorio = Escritorio.Criar("Contabilidade Exemplo");
        escritorio.ConfigurarAlerta(5);
        _escritorios.Dados.Add(escritorio);
        _tenant.EscritorioId = escritorio.Id;
    }

    private PendenciaDto Seed(DateOnly prazo, StatusEntrega status = StatusEntrega.Pendente)
    {
        var cliente = ClienteEmpresa.Criar("Padaria", "11222333000181", RegimeTributario.SimplesNacional);
        _clientes.Dados.Add(cliente);

        var tipo = TipoObrigacao.CatalogoPadrao.Single(t => t.Codigo == "PGDAS-D");
        var pendencia = ObrigacaoPendente.Gerar(cliente, tipo, Competencia.Criar(2025, 5), prazo);
        if (status == StatusEntrega.EmAndamento) pendencia.Iniciar();
        if (status == StatusEntrega.Entregue)
            typeof(ObrigacaoPendente).GetProperty("Status")!.SetValue(pendencia, StatusEntrega.Entregue);
        _pendencias.Dados.Add(pendencia);

        return new PendenciaDto(pendencia.Id, cliente.RazaoSocial, pendencia.TipoCodigo,
            pendencia.Competencia, pendencia.Prazo, pendencia.Status, pendencia.EstaAtrasada(DateOnly.FromDateTime(DateTime.UtcNow)));
    }

    private DateOnly Hoje => DateOnly.FromDateTime(DateTime.UtcNow);

    [Fact]
    public async Task Dashboard_conta_os_quatro_numeros_corretamente()
    {
        var hoje = Hoje;
        Seed(hoje);                          // vence hoje
        Seed(hoje.AddDays(3));               // próximos 7 dias
        Seed(hoje.AddDays(20));              // longe
        Seed(hoje.AddDays(-5));              // atrasada
        Seed(hoje, StatusEntrega.Entregue); // entregue (não conta nos pendentes)
        _entregas.Dados.Add(Entrega.Registrar(Guid.NewGuid(), Guid.NewGuid(), "Maria",
            Comprovante.Criar("r.pdf", 10, new string('a', 64), "c"))); // entregue no mês

        var dashboard = new ObterResumoDashboardHandler(_listar, _entregas);
        var resumo = await dashboard.HandleAsync();

        resumo.VencemHoje.Should().Be(1);
        resumo.VencemProximos7Dias.Should().Be(1);
        resumo.Atrasadas.Should().Be(1);
        resumo.EntreguesNoMes.Should().Be(1);
        resumo.ListaHoje.Should().ContainSingle();
        resumo.ListaAtrasadas.Should().ContainSingle();
    }

    [Fact]
    public async Task Digest_respeita_a_janela_de_antecipacao_do_escritorio()
    {
        var hoje = Hoje;
        Seed(hoje);              // vence hoje
        Seed(hoje.AddDays(3));   // dentro da janela (5 dias)
        Seed(hoje.AddDays(9));   // FORA da janela
        Seed(hoje.AddDays(-1));  // atrasada

        var handler = new GerarDigestAlertaHandler(_tenant, _escritorios, _listar);
        var digest = await handler.HandleAsync();

        digest.Should().NotBeNull();
        digest!.DiasAntecipacao.Should().Be(5);
        digest.VencemHoje.Should().ContainSingle();
        digest.VencemNosProximosDias.Should().ContainSingle()
            .Which.TipoCodigo.Should().Be("PGDAS-D");
        digest.Atrasadas.Should().ContainSingle();
        digest.TemConteudo.Should().BeTrue();
    }

    [Fact]
    public async Task Digest_sem_pendencias_indica_sem_conteudo()
    {
        var handler = new GerarDigestAlertaHandler(_tenant, _escritorios, _listar);

        var digest = await handler.HandleAsync();

        digest!.TemConteudo.Should().BeFalse();
        digest.VencemHoje.Should().BeEmpty();
        digest.VencemNosProximosDias.Should().BeEmpty();
        digest.Atrasadas.Should().BeEmpty();
    }

    [Fact]
    public async Task Digest_de_escritorio_inexistente_retorna_null()
    {
        var handler = new GerarDigestAlertaHandler(new TenantFake(), _escritorios, _listar);

        var digest = await handler.HandleAsync();

        digest.Should().BeNull();
    }

    [Fact]
    public void Email_do_digest_traz_as_contagens_e_os_dados()
    {
        var hoje = Hoje;
        var digest = new DigestAlertaDto(
            "Contabilidade Exemplo", 5,
            [Seed(hoje)],
            [Seed(hoje.AddDays(3))],
            [Seed(hoje.AddDays(-1))]);

        var (assunto, corpo) = DigestEmailRenderer.Render(digest);

        assunto.Should().Contain("1 vencem hoje").And.Contain("1 atrasada");
        corpo.Should().Contain("Contabilidade Exemplo")
            .And.Contain("Padaria")
            .And.Contain("PGDAS-D")
            .And.Contain(hoje.ToString("dd/MM/yyyy"))
            .And.Contain("Próximos 5 dias");
    }

    [Fact]
    public void Email_do_digest_vazio_nao_lista_secoes()
    {
        var digest = new DigestAlertaDto("Exemplo", 5, [], [], []);

        var (assunto, corpo) = DigestEmailRenderer.Render(digest);

        assunto.Should().Contain("nenhuma pendência");
        corpo.Should().NotContain("<h3");
    }
}
