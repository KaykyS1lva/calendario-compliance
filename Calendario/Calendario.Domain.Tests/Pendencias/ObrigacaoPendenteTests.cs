using Calendario.Domain.Clientes;
using Calendario.Domain.Common;
using Calendario.Domain.Obrigacoes;
using Calendario.Domain.Pendencias;
using Calendario.Domain.ValueObjects;
using FluentAssertions;
using Xunit;

namespace Calendario.Domain.Tests.Pendencias;

public class ObrigacaoPendenteTests
{
    private static readonly ClienteEmpresa ClienteSimples =
        ClienteEmpresa.Criar("Padaria Pão Nosso", "11222333000181", RegimeTributario.SimplesNacional);

    private static readonly TipoObrigacao Pgdas = TipoObrigacao.CatalogoPadrao.Single(t => t.Codigo == "PGDAS-D");

    [Fact]
    public void Gerar_produz_pendencia_com_status_Pendente_e_prazo_congelado()
    {
        var competencia = Competencia.Criar(2025, 5);
        var prazo = new DateOnly(2025, 6, 20);

        var pendencia = ObrigacaoPendente.Gerar(ClienteSimples, Pgdas, competencia, prazo);

        pendencia.Id.Should().NotBe(Guid.Empty);
        pendencia.ClienteId.Should().Be(ClienteSimples.Id);
        pendencia.TipoCodigo.Should().Be("PGDAS-D");
        pendencia.Competencia.Should().Be(competencia);
        pendencia.Prazo.Should().Be(prazo);
        pendencia.Status.Should().Be(StatusEntrega.Pendente);
    }

    [Fact]
    public void Gerar_para_cliente_inativo_lanca_DomainException_Regra6()
    {
        var cliente = ClienteEmpresa.Criar("Padaria", "11222333000181", RegimeTributario.SimplesNacional);
        cliente.Inativar();

        var act = () => ObrigacaoPendente.Gerar(cliente, Pgdas, Competencia.Criar(2025, 5), new DateOnly(2025, 6, 20));

        act.Should().Throw<DomainException>().WithMessage("*inativo*");
    }

    [Fact]
    public void Gerar_para_regime_nao_aplicavel_lanca_DomainException()
    {
        var presumido = ClienteEmpresa.Criar("Empresa", "20238525096182", RegimeTributario.LucroPresumido);

        // PGDAS-D só se aplica ao Simples
        var act = () => ObrigacaoPendente.Gerar(presumido, Pgdas, Competencia.Criar(2025, 5), new DateOnly(2025, 6, 20));

        act.Should().Throw<DomainException>().WithMessage("*não se aplica*");
    }

    [Fact]
    public void Atrasada_e_derivada_do_prazo_e_do_status_Regra3()
    {
        var pendencia = ObrigacaoPendente.Gerar(
            ClienteSimples, Pgdas, Competencia.Criar(2025, 5), new DateOnly(2025, 6, 20));

        // Antes do prazo: não atrasada
        pendencia.EstaAtrasada(new DateOnly(2025, 6, 19)).Should().BeFalse();
        // No dia do prazo: ainda pode entregar
        pendencia.EstaAtrasada(new DateOnly(2025, 6, 20)).Should().BeFalse();
        // Depois do prazo, pendente: atrasada
        pendencia.EstaAtrasada(new DateOnly(2025, 6, 21)).Should().BeTrue();
    }

    [Fact]
    public void Iniciar_move_de_Pendente_para_EmAndamento()
    {
        var pendencia = ObrigacaoPendente.Gerar(
            ClienteSimples, Pgdas, Competencia.Criar(2025, 5), new DateOnly(2025, 6, 20));

        pendencia.Iniciar();

        pendencia.Status.Should().Be(StatusEntrega.EmAndamento);
    }
}
