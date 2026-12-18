using System.Security.Cryptography;
using Calendario.Application.Abstacoes;
using Calendario.Domain.Common;
using Calendario.Domain.Pendencias;

namespace Calendario.Application.Entregas;

public sealed record MarcarEntregaCommand(Guid PendenciaId, string NomeArquivo, long TamanhoBytes, Stream Conteudo);

/// <summary>
/// Marca a entrega de uma pendência com comprovante OBRIGATÓRIO (Regra #4)
/// e grava o evento de auditoria: quem marcou, quando, o que anexou.
/// </summary>
public sealed class MarcarEntregaHandler(
    ICurrentTenant tenant,
    IUsuarioAtual usuario,
    IPendenciaRepository pendencias,
    IEntregaRepository entregas,
    IAuditoriaRepository auditoria,
    IComprovanteStorage storage,
    IUnitOfWork uow)
{
    public const long TamanhoMaximoBytes = 10 * 1024 * 1024; // 10 MB

    public async Task HandleAsync(MarcarEntregaCommand command, CancellationToken ct = default)
    {
        var pendencia = await pendencias.ObterPorIdAsync(command.PendenciaId, ct)
            ?? throw new DomainException("Pendência não encontrada neste escritório.");

        ValidarArquivo(command);

        // Hash ANTES de salvar: prova o conteúdo exato que foi anexado.
        command.Conteudo.Position = 0;
        var hash = Convert.ToHexString(await SHA256.HashDataAsync(command.Conteudo, ct));

        command.Conteudo.Position = 0;
        var caminho = await storage.SalvarAsync(
            tenant.EscritorioId, pendencia.Id, command.NomeArquivo, command.Conteudo, ct);

        var entrega = Entrega.Registrar(pendencia.Id, usuario.Id, usuario.Nome,
            Comprovante.Criar(command.NomeArquivo, command.TamanhoBytes, hash, caminho));

        pendencia.RegistrarEntrega(entrega);
        entregas.Adicionar(entrega);
        auditoria.Adicionar(EventoAuditoria.EntregaRegistrada(pendencia.Id, entrega));

        await uow.SaveChangesAsync(ct);
    }

    private static void ValidarArquivo(MarcarEntregaCommand command)
    {
        if (string.IsNullOrWhiteSpace(command.NomeArquivo))
            throw new DomainException("Comprovante é obrigatório: selecione um arquivo (Regra #4).");
        if (command.TamanhoBytes <= 0)
            throw new DomainException("Comprovante é obrigatório: arquivo vazio não é aceito (Regra #4).");
        if (command.TamanhoBytes > TamanhoMaximoBytes)
            throw new DomainException(
                $"Comprovante excede o limite de {TamanhoMaximoBytes / (1024 * 1024)} MB.");
    }
}
