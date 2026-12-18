using System.Text;
using Calendario.Application.Entregas;
using Calendario.Application.Tests.Fakes;
using Calendario.Domain.Clientes;
using Calendario.Domain.Common;
using Calendario.Domain.Obrigacoes;
using Calendario.Domain.Pendencias;
using Calendario.Domain.ValueObjects;
using FluentAssertions;
using Xunit;

namespace Calendario.Application.Tests.Entregas;

public class MarcarEntregaHandlerTests
{
    private readonly PendenciaRepositoryFake _pendencias = new();
    private readonly EntregaRepositoryFake _entregas = new();
    private readonly AuditoriaRepositoryFake _auditoria = new();
    private readonly ComprovanteStorageFake _storage = new();
    private readonly UsuarioAtualFake _usuario = new() { Nome = "Maria Auxiliar" };
    private readonly MarcarEntregaHandler _handler;

    public MarcarEntregaHandlerTests() =>
        _handler = new MarcarEntregaHandler(new TenantFake(), _usuario, _pendencias,
            _entregas, _auditoria, _storage, new UnitOfWorkFake());

    private ObrigacaoPendente SeedPendencia()
    {
        var cliente = ClienteEmpresa.Criar("Padaria", "11222333000181", RegimeTributario.SimplesNacional);
        var tipo = TipoObrigacao.CatalogoPadrao.Single(t => t.Codigo == "PGDAS-D");
        var pendencia = ObrigacaoPendente.Gerar(cliente, tipo, Competencia.Criar(2025, 5), new DateOnly(2025, 6, 20));
        _pendencias.Dados.Add(pendencia);
        return pendencia;
    }

    private static MarcarEntregaCommand Comando(Guid pendenciaId, string conteudo = "DARF PAGO 123") =>
        new(pendenciaId, "recibo-darf.pdf", conteudo.Length, new MemoryStream(Encoding.UTF8.GetBytes(conteudo)));

    [Fact]
    public async Task Marca_entrega_com_comprovante_e_grava_auditoria()
    {
        var pendencia = SeedPendencia();

        await _handler.HandleAsync(Comando(pendencia.Id));

        pendencia.Status.Should().Be(StatusEntrega.Entregue);
        pendencia.EntregaId.Should().NotBeNull();

        var entrega = _entregas.Dados.Should().ContainSingle().Subject;
        entrega.ResponsavelNome.Should().Be("Maria Auxiliar");
        entrega.Comprovante.NomeArquivo.Should().Be("recibo-darf.pdf");
        entrega.Comprovante.HashSha256.Should().HaveLength(64);

        _auditoria.Dados.Should().ContainSingle()
            .Which.Tipo.Should().Be("Entrega registrada");
        _storage.Salvos.Should().ContainSingle();
    }

    [Fact]
    public async Task Hash_sha256_prova_o_conteudo_anexado()
    {
        var pendencia = SeedPendencia();

        await _handler.HandleAsync(Comando(pendencia.Id, "CONTEUDO EXATO"));

        var esperado = Convert.ToHexString(
            System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes("CONTEUDO EXATO")));
        _entregas.Dados[0].Comprovante.HashSha256.Should().Be(esperado.ToLowerInvariant());
    }

    [Fact]
    public async Task Pendencia_inexistente_lanca_DomainException()
    {
        var act = () => _handler.HandleAsync(Comando(Guid.NewGuid()));

        await act.Should().ThrowAsync<DomainException>().WithMessage("*não encontrada*");
    }

    [Fact]
    public async Task Sem_comprovante_nao_existe_entrega_Regra4()
    {
        var pendencia = SeedPendencia();

        var act = () => _handler.HandleAsync(new MarcarEntregaCommand(pendencia.Id, "", 0, new MemoryStream()));

        await act.Should().ThrowAsync<DomainException>().WithMessage("*Comprovante*");
        pendencia.Status.Should().Be(StatusEntrega.Pendente, "nada mudou");
        _entregas.Dados.Should().BeEmpty();
        _auditoria.Dados.Should().BeEmpty("sem entrega não há evento");
    }

    [Fact]
    public async Task Arquivo_acima_do_limite_e_rejeitado()
    {
        var pendencia = SeedPendencia();

        var act = () => _handler.HandleAsync(new MarcarEntregaCommand(
            pendencia.Id, "grande.pdf", MarcarEntregaHandler.TamanhoMaximoBytes + 1, new MemoryStream()));

        await act.Should().ThrowAsync<DomainException>().WithMessage("*limite*");
    }

    [Fact]
    public async Task Pendencia_ja_entregue_nao_aceita_segunda_entrega()
    {
        var pendencia = SeedPendencia();
        await _handler.HandleAsync(Comando(pendencia.Id));

        var act = () => _handler.HandleAsync(Comando(pendencia.Id));

        await act.Should().ThrowAsync<DomainException>().WithMessage("*já foi entregue*");
        _entregas.Dados.Should().HaveCount(1);
    }
}

public class ReabrirEntregaHandlerTests
{
    private readonly PendenciaRepositoryFake _pendencias = new();
    private readonly AuditoriaRepositoryFake _auditoria = new();
    private readonly UsuarioAtualFake _usuario = new();
    private readonly ReabrirEntregaHandler _handler;

    public ReabrirEntregaHandlerTests() =>
        _handler = new ReabrirEntregaHandler(_usuario, _pendencias, _auditoria, new UnitOfWorkFake());

    private ObrigacaoPendente SeedEntregue()
    {
        var cliente = ClienteEmpresa.Criar("Padaria", "11222333000181", RegimeTributario.SimplesNacional);
        var tipo = TipoObrigacao.CatalogoPadrao.Single(t => t.Codigo == "PGDAS-D");
        var pendencia = ObrigacaoPendente.Gerar(cliente, tipo, Competencia.Criar(2025, 5), new DateOnly(2025, 6, 20));
        pendencia.RegistrarEntrega(Entrega.Registrar(pendencia.Id, Guid.NewGuid(), "Maria",
            Comprovante.Criar("r.pdf", 10, new string('a', 64), "c")));
        _pendencias.Dados.Add(pendencia);
        return pendencia;
    }

    [Fact]
    public async Task Dono_reabre_com_motivo_e_gera_evento_de_auditoria_Regra5()
    {
        var pendencia = SeedEntregue();
        _usuario.EhDono = true;

        await _handler.HandleAsync(new ReabrirEntregaCommand(pendencia.Id, "comprovante errado"));

        pendencia.Status.Should().Be(StatusEntrega.Pendente);
        pendencia.EntregaId.Should().BeNull();
        _auditoria.Dados.Should().ContainSingle()
            .Which.Detalhes.Should().Contain("comprovante errado");
    }

    [Fact]
    public async Task Nao_dono_nao_pode_reabrir_Regra5()
    {
        var pendencia = SeedEntregue();
        _usuario.EhDono = false;

        var act = () => _handler.HandleAsync(new ReabrirEntregaCommand(pendencia.Id, "motivo"));

        await act.Should().ThrowAsync<DomainException>().WithMessage("*dono*");
        pendencia.Status.Should().Be(StatusEntrega.Entregue, "nada mudou");
    }

    [Fact]
    public async Task Reabertura_sem_motivo_falha()
    {
        var pendencia = SeedEntregue();
        _usuario.EhDono = true;

        var act = () => _handler.HandleAsync(new ReabrirEntregaCommand(pendencia.Id, " "));

        await act.Should().ThrowAsync<DomainException>().WithMessage("*motivo*");
    }
}
