using Calendario.Domain.Pendencias;

namespace Calendario.Application.Abstacoes;

/// <summary>Usuário autenticado atual (para auditoria e autorização).</summary>
public interface IUsuarioAtual
{
    Guid Id { get; }
    string Nome { get; }

    /// <summary>E-mail do usuário (destinatário do digest de teste).</summary>
    string Email { get; }

    /// <summary>Regra #5: reabertura de entrega é exclusiva do dono.</summary>
    bool EhDono { get; }
}

/// <summary>File storage dos comprovantes (upload do DARF/recibo).</summary>
public interface IComprovanteStorage
{
    /// <summary>Salva o arquivo e retorna o caminho relativo de armazenamento.</summary>
    Task<string> SalvarAsync(Guid escritorioId, Guid pendenciaId, string nomeArquivo, Stream conteudo, CancellationToken ct = default);

    /// <summary>Abre o comprovante para download.</summary>
    Task<(Stream Conteudo, string NomeArquivo)> AbrirAsync(string caminho, CancellationToken ct = default);
}

public interface IEntregaRepository
{
    Task<Entrega?> ObterPorIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>Entregas registradas a partir de uma data (dashboard: 'entregues no mês').</summary>
    Task<int> ContarEntreguesDesdeAsync(DateTime desde, CancellationToken ct = default);

    void Adicionar(Entrega entrega);
}

public interface IAuditoriaRepository
{
    void Adicionar(EventoAuditoria evento);
    Task<IReadOnlyList<EventoAuditoria>> ListarPorPendenciaAsync(Guid pendenciaId, CancellationToken ct = default);
}
