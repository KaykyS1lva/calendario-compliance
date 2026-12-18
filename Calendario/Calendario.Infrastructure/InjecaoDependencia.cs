using Calendario.Application.Abstacoes;
using Calendario.Infrastructure.MultiTenant;
using Calendario.Infrastructure.Persistencia;
using Calendario.Infrastructure.Repositorios;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Calendario.Infrastructure;

public static class InjecaoDependencia
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, string connectionString, IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<CurrentTenant>();
        services.AddScoped<ICurrentTenant>(sp => sp.GetRequiredService<CurrentTenant>());
        services.AddScoped<ITenantContext>(sp => sp.GetRequiredService<CurrentTenant>());

        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddScoped<IClienteRepository, ClienteRepository>();
        services.AddScoped<IEscritorioRepository, EscritorioRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IPendenciaRepository, PendenciaRepository>();
        services.AddScoped<IFeriados, FeriadosProvider>();
        services.AddScoped<IEntregaRepository, Repositorios.EntregaRepository>();
        services.AddScoped<IAuditoriaRepository, Repositorios.AuditoriaRepository>();
        services.AddScoped<IUsuarioAtual, Identidade.UsuarioAtual>();
        services.AddScoped<IComprovanteStorage, Armazenamento.ComprovanteStorageEmDisco>();
        services.AddScoped<IEmailSender, Email.EmailSenderSmtp>();
        services.Configure<Email.SmtpOptions>(configuration.GetSection("Smtp"));

        // Job do digest diário de alertas (M4)
        services.AddHostedService<Jobs.DigestDiarioJob>();

        // Job mensal de geração de pendências (M3)
        services.AddHostedService<Jobs.GeracaoPendenciasJob>();

        return services;
    }
}
