using Calendario.Application.Abstacoes;
using Calendario.Application.Pendencias;
using Calendario.Application.Tests.Fakes;
using Calendario.Domain.Clientes;
using Calendario.Domain.Common;
using Calendario.Domain.Obrigacoes;
using Calendario.Domain.Pendencias;
using Calendario.Domain.Prazos;
using Calendario.Domain.ValueObjects;
using FluentAssertions;
using Xunit;

namespace Calendario.Application.Tests.Pendencias;

public class GerarPendenciasHandlerTests
{
    private readonly ClienteRepositoryFake _clientes = new();
    private readonly PendenciaRepositoryFake _pendencias = new();
    private readonly FeriadosFake _feriados = new();
    private readonly GerarPendenciasHandler _handler;

    public GerarPendenciasHandlerTests() =>
        _handler = new GerarPendenciasHandler(
            new TenantFake(), _clientes, _pendencias, _feriados, new MotorPrazos());

    private ClienteEmpresa AddCliente(string razao, string cnpj, RegimeTributario regime, bool ativo = true)
    {
        var cliente = ClienteEmpresa.Criar(razao, cnpj, regime);
        if (!ativo) cliente.Inativar();
        _clientes.Dados.Add(cliente);
        return cliente;
    }

    [Fact]
    public async Task Gera_para_cada_cliente_ativo_x_obrigacoes_do_seu_regime()
    {
        AddCliente("Padaria", "11222333000181", RegimeTributario.SimplesNacional);
        AddCliente("Industria", "20238525096182", RegimeTributario.LucroPresumido);

        var resultado = await _handler.HandleAsync(Competencia.Criar(2025, 5));

        // Simples: PGDAS-D + DAS + EFD-ICMS-IPI (3 mensais; ECD/DEFIS são anuais)
        // Presumido: DCTF + EFD-ICMS-IPI + DARF-2089 (3 mensais)
        resultado.Geradas.Should().Be(6);
        resultado.ClientesAfetados.Should().Be(2);

        var codigosPadaria = _pendencias.Dados
            .Where(p => p.ClienteId == _clientes.Dados[0].Id)
            .Select(p => p.TipoCodigo).ToList();
        codigosPadaria.Should().BeEquivalentTo(["PGDAS-D", "DAS", "EFD-ICMS-IPI"]);
    }

    [Fact]
    public async Task Cliente_inativo_nao_gera_pendencias_Regra6()
    {
        AddCliente("Padaria", "11222333000181", RegimeTributario.SimplesNacional, ativo: false);

        var resultado = await _handler.HandleAsync(Competencia.Criar(2025, 5));

        resultado.Geradas.Should().Be(0);
        _pendencias.Dados.Should().BeEmpty();
    }

    [Fact]
    public async Task Obrigacoes_anuais_so_geram_na_competencia_de_janeiro()
    {
        AddCliente("Padaria", "11222333000181", RegimeTributario.SimplesNacional);

        var maio = await _handler.HandleAsync(Competencia.Criar(2025, 5));
        maio.Geradas.Should().Be(3, "mensais apenas (PGDAS-D, DAS, EFD-ICMS-IPI)");

        var janeiro = await _handler.HandleAsync(Competencia.Criar(2025, 1));
        janeiro.Geradas.Should().Be(5, "mensais + DEFIS + ECD");
    }

    [Fact]
    public async Task E_idempotente_segunda_execucao_nao_duplica()
    {
        AddCliente("Padaria", "11222333000181", RegimeTributario.SimplesNacional);

        await _handler.HandleAsync(Competencia.Criar(2025, 5));
        var segunda = await _handler.HandleAsync(Competencia.Criar(2025, 5));

        segunda.Geradas.Should().Be(0);
        segunda.JaExistentes.Should().Be(3);
        _pendencias.Dados.Should().HaveCount(3);
    }

    [Fact]
    public async Task Prazo_e_calculado_pelo_motor_com_feriados()
    {
        AddCliente("Padaria", "11222333000181", RegimeTributario.SimplesNacional);
        // 20/06/2025 é sexta; sem feriado, prazo fica em 20/06
        var semFeriado = await _handler.HandleAsync(Competencia.Criar(2025, 5));
        _pendencias.Dados.First(p => p.TipoCodigo == "PGDAS-D").Prazo
            .Should().Be(new DateOnly(2025, 6, 20));

        // Agora com feriado em 20/06: antecipa para 19/06 (quinta)
        _pendencias.Dados.Clear();
        _feriados.Datas.Add(new DateOnly(2025, 6, 20));
        await _handler.HandleAsync(Competencia.Criar(2025, 5));
        _pendencias.Dados.First(p => p.TipoCodigo == "PGDAS-D").Prazo
            .Should().Be(new DateOnly(2025, 6, 19));
    }

    [Fact]
    public async Task DARF2089_do_presumido_vence_no_ultimo_dia_util_do_proprio_mes()
    {
        var industria = AddCliente("Industria", "20238525096182", RegimeTributario.LucroPresumido);

        await _handler.HandleAsync(Competencia.Criar(2025, 5));

        _pendencias.Dados.First(p => p.TipoCodigo == "DARF-2089").Prazo
            .Should().Be(new DateOnly(2025, 5, 30), "31/05/2025 é sábado → antecipa");
    }
}

public class ListarPendenciasHandlerTests
{
    private readonly ClienteRepositoryFake _clientes = new();
    private readonly PendenciaRepositoryFake _pendencias = new();
    private readonly ListarPendenciasHandler _handler;

    public ListarPendenciasHandlerTests() =>
        _handler = new ListarPendenciasHandler(_pendencias, _clientes);

    private (ClienteEmpresa Cliente, ObrigacaoPendente Pendencia) Seed(
        DateOnly prazo, StatusEntrega status = StatusEntrega.Pendente)
    {
        var cliente = ClienteEmpresa.Criar("Padaria", "11222333000181", RegimeTributario.SimplesNacional);
        _clientes.Dados.Add(cliente);

        var tipo = Domain.Obrigacoes.TipoObrigacao.CatalogoPadrao.Single(t => t.Codigo == "PGDAS-D");
        var pendencia = ObrigacaoPendente.Gerar(cliente, tipo, Competencia.Criar(2025, 5), prazo);
        if (status == StatusEntrega.EmAndamento) pendencia.Iniciar();
        _pendencias.Dados.Add(pendencia);

        return (cliente, pendencia);
    }

    [Fact]
    public async Task Atrasada_e_calculada_na_leitura_nao_armazenada()
    {
        Seed(new DateOnly(2025, 1, 10)); // prazo no passado

        var pendencias = await _handler.HandleAsync();

        pendencias.Should().ContainSingle().Which.Atrasada.Should().BeTrue();
    }

    [Fact]
    public async Task Entregue_no_passado_nao_e_atrasada()
    {
        var (_, pendencia) = Seed(new DateOnly(2025, 1, 10));
        pendencia.Iniciar();
        // Entrega real entra na semana 4; aqui simulamos o status final
        typeof(ObrigacaoPendente).GetProperty("Status")!
            .SetValue(pendencia, StatusEntrega.Entregue);

        var pendencias = await _handler.HandleAsync();

        pendencias.Should().ContainSingle().Which.Atrasada.Should().BeFalse();
    }

    [Fact]
    public async Task Filtro_por_competencia_e_cliente_funciona()
    {
        var (cliente, _) = Seed(new DateOnly(2025, 6, 20));

        var resultado = await _handler.HandleAsync(new FiltroPendencias
        {
            Competencia = Competencia.Criar(2025, 6), // competência errada
            ClienteId = cliente.Id
        });

        resultado.Should().BeEmpty();

        var certa = await _handler.HandleAsync(new FiltroPendencias
        {
            Competencia = Competencia.Criar(2025, 5),
            ClienteId = cliente.Id
        });

        certa.Should().ContainSingle();
    }

    [Fact]
    public async Task SomenteAtrasadas_filtra_em_memoria()
    {
        Seed(new DateOnly(2025, 1, 10), StatusEntrega.Pendente); // atrasada
        Seed(new DateOnly(2099, 1, 10), StatusEntrega.Pendente); // futura

        var resultado = await _handler.HandleAsync(new FiltroPendencias { SomenteAtrasadas = true });

        resultado.Should().ContainSingle().Which.Atrasada.Should().BeTrue();
    }
}
