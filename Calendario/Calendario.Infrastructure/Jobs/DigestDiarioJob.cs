using Calendario.Application.Abstacoes;
using Calendario.Application.Alertas;
using Calendario.Domain.Escritorios;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Calendario.Infrastructure.Jobs;

/// <summary>
/// Digest diário (M4): 07:00, para cada escritório, envia o resumo
/// ("Hoje vencem 3. Nos próximos X dias, 12. Atrasadas: 1.") para os donos.
/// </summary>
public sealed class DigestDiarioJob(IServiceScopeFactory scopeFactory, ILogger<DigestDiarioJob> logger)
    : BackgroundService
{
    private static readonly TimeSpan HorarioDiario = new(7, 0, 0);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var agora = DateTime.Now;
            var proxima = agora.Date + HorarioDiario;
            if (proxima <= agora)
                proxima = proxima.AddDays(1);

            try
            {
                await Task.Delay(proxima - agora, stoppingToken);
                await EnviarDigestsAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                // O digest é canal de aviso: falha não pode derrubar o host.
                logger.LogError(ex, "Falha ao enviar o digest diário.");
            }
        }
    }

    private async Task EnviarDigestsAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<Persistencia.AppDbContext>();
        var tenant = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        var gerar = scope.ServiceProvider.GetRequiredService<GerarDigestAlertaHandler>();
        var email = scope.ServiceProvider.GetRequiredService<IEmailSender>();

        var escritorios = await db.Escritorios.AsNoTracking().ToListAsync(ct);

        foreach (var escritorio in escritorios)
        {
            tenant.Definir(escritorio.Id);
            await EnviarParaEscritorioAsync(escritorio, db, gerar, email, ct);
            tenant.Limpar();
        }
    }

    private static async Task EnviarParaEscritorioAsync(Escritorio escritorio,
        Persistencia.AppDbContext db, GerarDigestAlertaHandler gerar, IEmailSender email, CancellationToken ct)
    {
        var digest = await gerar.HandleAsync(ct);
        if (digest is null)
            return;

        // Destinatários: os donos do escritório.
        var donos = await (from u in db.Users
                           join ur in db.UserRoles on u.Id equals ur.UserId
                           join r in db.Roles on ur.RoleId equals r.Id
                           where r.Name == "Dono" && u.EscritorioId == escritorio.Id
                           select u.Email!)
            .ToListAsync(ct);

        if (donos.Count == 0)
            return;

        var (assunto, corpo) = DigestEmailRenderer.Render(digest);
        foreach (var para in donos)
            await email.EnviarAsync(para, assunto, corpo, ct);
    }
}
