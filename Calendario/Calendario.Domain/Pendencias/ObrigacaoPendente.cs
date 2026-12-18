using Calendario.Domain.Clientes;
using Calendario.Domain.Common;
using Calendario.Domain.Obrigacoes;
using Calendario.Domain.ValueObjects;

namespace Calendario.Domain.Pendencias;

/// <summary>
/// A "linha da planilha" materializada: cliente × competência × obrigação.
/// Gerada pelo job mensal (não criada à mão). O prazo é calculado pelo
/// MotorPrazos NO MOMENTO DA GERAÇÃO e congelado aqui — histórico,
/// performance e auditoria (mesmo que a regra mude depois, o prazo da
/// época fica preservado).
/// </summary>
public sealed class ObrigacaoPendente
{
    public Guid Id { get; }
    public Guid ClienteId { get; }
    public string TipoCodigo { get; }
    public Competencia Competencia { get; }

    /// <summary>Prazo calculado na geração. Congelado (auditável).</summary>
    public DateOnly Prazo { get; private set; }

    public StatusEntrega Status { get; private set; }

    /// <summary>Entrega atual (a que tornou a pendência 'Entregue'). Nula se não entregue.</summary>
    public Guid? EntregaId { get; private set; }

    private ObrigacaoPendente(Guid id, Guid clienteId, string tipoCodigo,
        Competencia competencia, DateOnly prazo, StatusEntrega status)
        => (Id, ClienteId, TipoCodigo, Competencia, Prazo, Status)
            = (id, clienteId, tipoCodigo, competencia, prazo, status);

    /// <summary>Construtor para materialização do EF Core — não usar no domínio.</summary>
    private ObrigacaoPendente() => Competencia = null!;

    /// <summary>
    /// Gera uma pendência. Invariantes (Regras #1, #3 e #6):
    /// cliente ativo, tipo aplicável ao regime do cliente.
    /// </summary>
    public static ObrigacaoPendente Gerar(
        ClienteEmpresa cliente, TipoObrigacao tipo, Competencia competencia, DateOnly prazo)
    {
        ArgumentNullException.ThrowIfNull(cliente);
        ArgumentNullException.ThrowIfNull(tipo);

        if (!cliente.Ativo)
            throw new DomainException(
                $"Cliente '{cliente.RazaoSocial}' está inativo — não gera pendências (Regra #6).");

        if (!tipo.AplicaARegime(cliente.Regime))
            throw new DomainException(
                $"Obrigação '{tipo.Codigo}' não se aplica ao regime {cliente.Regime} de '{cliente.RazaoSocial}'.");

        return new ObrigacaoPendente(Guid.NewGuid(), cliente.Id, tipo.Codigo, competencia,
            prazo, StatusEntrega.Pendente);
    }

    /// <summary>
    /// ATRASADA É DERIVADO, NÃO ARMAZENADO (Regra #3):
    /// Prazo &lt; hoje &amp;&amp; Status != Entregue. Status manual mentindo é bug clássico.
    /// </summary>
    public bool EstaAtrasada(DateOnly hoje) =>
        Prazo < hoje && Status != StatusEntrega.Entregue;

    /// <summary>Pendente → Em andamento (o estagiário começou a trabalhar nela).</summary>
    public void Iniciar()
    {
        if (Status != StatusEntrega.Pendente)
            throw new DomainException($"Só pendências 'Pendente' podem iniciar. Status atual: {Status}.");
        Status = StatusEntrega.EmAndamento;
    }

    /// <summary>
    /// Marca a entrega (Regra #4: exige comprovante — a Entrega sempre carrega um;
    /// não existe caminho para 'Entregue' sem passar por aqui).
    /// </summary>
    public void RegistrarEntrega(Entrega entrega)
    {
        ArgumentNullException.ThrowIfNull(entrega);

        if (Status == StatusEntrega.Entregue)
            throw new DomainException(
                $"Pendência '{TipoCodigo}' ({Competencia}) já foi entregue. Reabra antes de entregar novamente.");

        Status = StatusEntrega.Entregue;
        EntregaId = entrega.Id;
    }

    /// <summary>
    /// Reabre a entrega (Regra #5: autorização de dono é verificada na aplicação;
    /// o evento de auditoria com motivo é obrigatório e gravado junto).
    /// A entrega anterior permanece no histórico para auditoria.
    /// </summary>
    public void Reabrir()
    {
        if (Status != StatusEntrega.Entregue)
            throw new DomainException($"Só pendências 'Entregue' podem ser reabertas. Status atual: {Status}.");

        Status = StatusEntrega.Pendente;
        EntregaId = null;
    }
}
