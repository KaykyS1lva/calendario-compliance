namespace Calendario.Application.Abstacoes;

/// <summary>Canal de e-mail (M4). Implementação SMTP na infraestrutura.</summary>
public interface IEmailSender
{
    Task EnviarAsync(string para, string assunto, string corpoHtml, CancellationToken ct = default);
}
