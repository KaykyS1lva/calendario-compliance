using Calendario.Application.Abstacoes;
using Calendario.Application.Alertas;
using Calendario.Application.Clientes;
using Calendario.Application.Clientes.Importacao;
using Calendario.Application.Dashboard;
using Calendario.Application.Escritorios;
using Calendario.Application.Entregas;
using Calendario.Application.Pendencias;
using Calendario.Domain.Prazos;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Calendario.Application;

public static class InjecaoDependencia
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton<MotorPrazos>();
        services.AddScoped<CadastrarClienteHandler>();
        services.AddScoped<ListarClientesHandler>();
        services.AddScoped<ImportarClientesCsvHandler>();
        services.AddScoped<CriarEscritorioHandler>();
        services.AddScoped<GerarPendenciasHandler>();
        services.AddScoped<ListarPendenciasHandler>();
        services.AddScoped<MarcarEntregaHandler>();
        services.AddScoped<ReabrirEntregaHandler>();
        services.AddScoped<ObterDetalhePendenciaHandler>();
        services.AddScoped<ObterResumoDashboardHandler>();
        services.AddScoped<GerarDigestAlertaHandler>();
        services.AddValidatorsFromAssemblyContaining<CadastrarClienteHandler>();
        return services;
    }
}
