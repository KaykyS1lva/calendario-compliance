using Calendario.Application.Abstacoes;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Calendario.Infrastructure.Email;

/// <summary>Configuração SMTP (appsettings: seção "Smtp").</summary>
public sealed class SmtpOptions
{
    public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    public string Usuario { get; set; } = "";
    public string Senha { get; set; } = "";
    public string Remetente { get; set; } = "calendario@localhost";
}

/// <summary>
/// Envio de e-mail via SMTP. Sem SMTP configurado, registra aviso e NÃO
/// falha — o resto do sistema continua funcionando (e-mail é canal de
/// aviso, não caminho crítico).
/// </summary>
public sealed class EmailSenderSmtp(IOptions<SmtpOptions> options, ILogger<EmailSenderSmtp> logger) : IEmailSender
{
    public async Task EnviarAsync(string para, string assunto, string corpoHtml, CancellationToken ct = default)
    {
        var config = options.Value;
        if (string.IsNullOrWhiteSpace(config.Host))
        {
            logger.LogWarning(
                "SMTP não configurado (seção 'Smtp' no appsettings). E-mail '{Assunto}' para {Para} NÃO foi enviado.",
                assunto, para);
            return;
        }

#pragma warning disable SYSLIB0014 // SmtpClient é obsoleto, mas suficiente para o MVP
        using var cliente = new System.Net.Mail.SmtpClient(config.Host, config.Port);
        if (!string.IsNullOrWhiteSpace(config.Usuario))
        {
            cliente.Credentials = new System.Net.NetworkCredential(config.Usuario, config.Senha);
            cliente.EnableSsl = true;
        }

        var mensagem = new System.Net.Mail.MailMessage(config.Remetente, para, assunto, corpoHtml)
        {
            IsBodyHtml = true
        };

        await cliente.SendMailAsync(mensagem, ct);
#pragma warning restore SYSLIB0014
        logger.LogInformation("E-mail '{Assunto}' enviado para {Para}.", assunto, para);
    }
}
