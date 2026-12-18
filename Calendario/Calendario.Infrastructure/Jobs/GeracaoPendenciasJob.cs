using Calendario.Application.Abstacoes;
using Calendario.Application.Pendencias;
using Calendario.Domain.Escritorios;
using Calendario.Domain.ValueObjects;
using Calendario.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Calendario.Infrastructure.Jobs;

/// <summary>
/// Job mensal de materialização de pendências (M3). Roda no startup e
/// diariamente (06:00), gerando as pendências da competência atual e da
/// seguinte para TODOS os escritórios — idempotente, pode rodar à vontade.
/// </summary>
public sealed class GeracaoPendenciasJob(IServiceScopeFactory scopeFactory, ILogger<GeracaoPendenciasJob> logger)
    : BackgroundService
{
    private static readonly TimeSpan HorarioDiario = new(6, 0, 0);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await GerarParaTodosOsEscritoriosAsync(stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            var agora = DateTime.Now;
            var proxima = agora.Date + HorarioDiario;
            if (proxima <= agora)
                proxima = proxima.AddDays(1);

            try
            {
                await Task.Delay(proxima - agora, stoppingToken);
                await GerarParaTodosOsEscritoriosAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task GerarParaTodosOsEscritoriosAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var tenant = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        var gerar = scope.ServiceProvider.GetRequiredService<GerarPendenciasHandler>();
        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var escritorios = await db.Escritorios.AsNoTracking().ToListAsync(ct);
        var hoje = DateOnly.FromDateTime(DateTime.UtcNow);

        // Competência atual e seguinte (o contador prepara o mês que vem).
        var atual = Competencia.De(hoje);
        var seguinte = atual.AdicionarMeses(1);

        foreach (var escritorio in escritorios)
        {
            tenant.Definir(escritorio.Id);

            var rAtual = await gerar.HandleAsync(atual, ct);
            var rSeguinte = await gerar.HandleAsync(seguinte, ct);
            await uow.SaveChangesAsync(ct);

            logger.LogInformation(
                "Pendências geradas para {Escritorio}: {Geradas} novas ({JaExistentes} já existentes) em {Competencia1} e {Competencia2}",
                escritorio.Nome, rAtual.Geradas + rSeguinte.Geradas,
                rAtual.JaExistentes + rSeguinte.JaExistentes, atual, seguinte);

            tenant.Limpar();
        }
    }
}
