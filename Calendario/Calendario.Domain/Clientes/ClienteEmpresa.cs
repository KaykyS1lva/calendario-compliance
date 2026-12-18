using Calendario.Domain.Common;
using Calendario.Domain.ValueObjects;

namespace Calendario.Domain.Clientes;

/// <summary>
/// Agregado de cliente (agregado por escritório — EscritorioId entra na
/// persistência e no filtro multi-tenant, semana 2).
/// </summary>
public sealed class ClienteEmpresa
{
    public Guid Id { get; }
    public string RazaoSocial { get; private set; }
    public Cnpj Cnpj { get; }

    /// <summary>Código CNAE principal (opcional no cadastro).</summary>
    public string? Cnae { get; private set; }

    public RegimeTributario Regime { get; private set; }

    /// <summary>Cliente inativo não gera pendências — mas mantém histórico (Regra #6).</summary>
    public bool Ativo { get; private set; }

    private ClienteEmpresa(Guid id, string razaoSocial, Cnpj cnpj, RegimeTributario regime)
        => (Id, RazaoSocial, Cnpj, Regime, Ativo) = (id, razaoSocial, cnpj, regime, true);

    /// <summary>Construtor para materialização do EF Core — não usar no domínio.</summary>
    private ClienteEmpresa() => Cnpj = null!;

    public static ClienteEmpresa Criar(string razaoSocial, string cnpj, RegimeTributario regime)
    {
        if (string.IsNullOrWhiteSpace(razaoSocial))
            throw new DomainException("Razão social é obrigatória.");
        if (!Enum.IsDefined(regime))
            throw new DomainException($"Regime tributário inválido: {regime}.");

        return new ClienteEmpresa(Guid.NewGuid(), razaoSocial.Trim(), Cnpj.Criar(cnpj), regime);
    }

    public void AlterarRazaoSocial(string razaoSocial)
    {
        if (string.IsNullOrWhiteSpace(razaoSocial))
            throw new DomainException("Razão social é obrigatória.");
        RazaoSocial = razaoSocial.Trim();
    }

    public void AlterarCnae(string? cnae) => Cnae = string.IsNullOrWhiteSpace(cnae) ? null : cnae.Trim();

    public void AlterarRegime(RegimeTributario regime)
    {
        if (!Enum.IsDefined(regime))
            throw new DomainException($"Regime tributário inválido: {regime}.");
        Regime = regime;
    }

    public void Inativar() => Ativo = false;
    public void Reativar() => Ativo = true;
}
