using Calendario.Domain.Clientes;
using Calendario.Domain.Common;
using Calendario.Domain.Obrigacoes;
using Calendario.Domain.Pendencias;
using Calendario.Domain.ValueObjects;
using FluentAssertions;
using Xunit;

namespace Calendario.Domain.Tests.Pendencias;

public class EntregaTests
{
    private static readonly ClienteEmpresa Cliente =
        ClienteEmpresa.Criar("Padaria Pão Nosso", "11222333000181", RegimeTributario.SimplesNacional);

    private static ObrigacaoPendente NovaPendencia(StatusEntrega status = StatusEntrega.Pendente)
    {
        var tipo = TipoObrigacao.CatalogoPadrao.Single(t => t.Codigo == "PGDAS-D");
        var pendencia = ObrigacaoPendente.Gerar(Cliente, tipo, Competencia.Criar(2025, 5), new DateOnly(2025, 6, 20));
        if (status == StatusEntrega.EmAndamento) pendencia.Iniciar();
        return pendencia;
    }

    private static Comprovante ComprovanteValido() =>
        Comprovante.Criar("recibo-darf.pdf", 1024,
            new string('a', 64), "esc1/pend1/abc.pdf");

    [Fact]
    public void Comprovante_valida_hash_sha256()
    {
        var act = () => Comprovante.Criar("recibo.pdf", 1024, "hash-invalido", "caminho");
        act.Should().Throw<DomainException>().WithMessage("*SHA-256*");
    }

    [Theory]
    [InlineData("", 1024)]
    [InlineData("recibo.pdf", 0)]
    public void Comprovante_rejeita_nome_vazio_e_arquivo_vazio(string nome, long tamanho)
    {
        var act = () => Comprovante.Criar(nome, tamanho, new string('a', 64), "caminho");
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Entrega_Registrar_exige_responsavel_e_comprovante()
    {
        var act = () => Entrega.Registrar(Guid.NewGuid(), Guid.Empty, "Maria", ComprovanteValido());
        act.Should().Throw<DomainException>().WithMessage("*Responsável*");

        var act2 = () => Entrega.Registrar(Guid.NewGuid(), Guid.NewGuid(), "Maria", null!);
        act2.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void RegistrarEntrega_move_para_Entregue_e_aponta_a_entrega_Regra4()
    {
        var pendencia = NovaPendencia();
        var entrega = Entrega.Registrar(Guid.NewGuid(), Guid.NewGuid(), "Maria Auxiliar", ComprovanteValido());

        pendencia.RegistrarEntrega(entrega);

        pendencia.Status.Should().Be(StatusEntrega.Entregue);
        pendencia.EntregaId.Should().Be(entrega.Id);
    }

    [Fact]
    public void RegistrarEntrega_em_pendencia_ja_entregue_lanca_DomainException()
    {
        var pendencia = NovaPendencia();
        var entrega = Entrega.Registrar(Guid.NewGuid(), Guid.NewGuid(), "Maria", ComprovanteValido());
        pendencia.RegistrarEntrega(entrega);

        var act = () => pendencia.RegistrarEntrega(entrega);

        act.Should().Throw<DomainException>().WithMessage("*já foi entregue*");
    }

    [Fact]
    public void Reabrir_volta_para_Pendente_e_limpa_entrega_atual()
    {
        var pendencia = NovaPendencia();
        pendencia.RegistrarEntrega(Entrega.Registrar(Guid.NewGuid(), Guid.NewGuid(), "Maria", ComprovanteValido()));

        pendencia.Reabrir();

        pendencia.Status.Should().Be(StatusEntrega.Pendente);
        pendencia.EntregaId.Should().BeNull();
    }

    [Fact]
    public void Reabrir_pendencia_nao_entregue_lanca_DomainException()
    {
        var pendencia = NovaPendencia();

        var act = () => pendencia.Reabrir();

        act.Should().Throw<DomainException>().WithMessage("*Entregue*");
    }

    [Fact]
    public void Entrega_reaberta_continua_atrasada_se_prazo_passou()
    {
        var pendencia = NovaPendencia();
        pendencia.RegistrarEntrega(Entrega.Registrar(Guid.NewGuid(), Guid.NewGuid(), "Maria", ComprovanteValido()));
        pendencia.EstaAtrasada(new DateOnly(2025, 6, 21)).Should().BeFalse("entregue não é atrasada");

        pendencia.Reabrir();

        pendencia.EstaAtrasada(new DateOnly(2025, 6, 21)).Should().BeTrue("voltou a ficar pendente e o prazo passou");
    }

    [Fact]
    public void EventoAuditoria_de_reabertura_exige_motivo()
    {
        var act = () => EventoAuditoria.EntregaReaberta(
            Guid.NewGuid(), Guid.NewGuid(), "Dono", "  ");

        act.Should().Throw<DomainException>().WithMessage("*motivo*");
    }

    [Fact]
    public void EventoAuditoria_de_entrega_registra_comprovante_e_responsavel()
    {
        var entrega = Entrega.Registrar(Guid.NewGuid(), Guid.NewGuid(), "Maria", ComprovanteValido());

        var evento = EventoAuditoria.EntregaRegistrada(Guid.NewGuid(), entrega);

        evento.Tipo.Should().Be("Entrega registrada");
        evento.ResponsavelNome.Should().Be("Maria");
        evento.Detalhes.Should().Contain("recibo-darf.pdf").And.Contain("sha256");
    }
}
