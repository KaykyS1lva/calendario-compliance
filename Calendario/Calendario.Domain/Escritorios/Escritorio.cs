using Calendario.Domain.Common;
using Calendario.Domain.ValueObjects;

namespace Calendario.Domain.Escritorios;

/// <summary>
/// Escritório contábil — raiz do tenant. Um escritório = um tenant.
/// Todo dado de negócio (clientes, pendências, catálogo editável) pertence a um escritório.
/// </summary>
public sealed class Escritorio
{
    public Guid Id { get; }
    public string Nome { get; private set; }

    /// <summary>Configuração de alertas (M4, usado a partir da semana 5).</summary>
    public ConfigAlerta ConfigAlerta { get; private set; }

    private Escritorio(Guid id, string nome, ConfigAlerta configAlerta)
        => (Id, Nome, ConfigAlerta) = (id, nome, configAlerta);

    /// <summary>Construtor para materialização do EF Core — não usar no domínio.</summary>
    private Escritorio() : this(Guid.Empty, "-", ConfigAlerta.Padrao()) { }

    public static Escritorio Criar(string nome)
    {
        if (string.IsNullOrWhiteSpace(nome))
            throw new DomainException("Nome do escritório é obrigatório.");

        return new Escritorio(Guid.NewGuid(), nome.Trim(), ConfigAlerta.Padrao());
    }

    public void AlterarNome(string nome)
    {
        if (string.IsNullOrWhiteSpace(nome))
            throw new DomainException("Nome do escritório é obrigatório.");
        Nome = nome.Trim();
    }

    public void ConfigurarAlerta(int diasAntecipacao)
    {
        var config = new ConfigAlerta(diasAntecipacao);
        config.ValidarOuFalhar();
        ConfigAlerta = config;
    }
}
