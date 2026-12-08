using Clientes.Application.Abstracoes;
using Clientes.Infrastructure.Persistence;
using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace Clientes.Infrastructure.Mensageria;
public static class DependencyInjection
{
    public static IServiceCollection AddMensageria(this IServiceCollection services, IConfiguration configuration)
    {
        var host = configuration["RabbitMq:Host"] ?? "localhost";
        var usuario = configuration["RabbitMq:Username"]
            ?? throw new InvalidOperationException("RabbitMq:Username nao configurado.");
        var senha = configuration["RabbitMq:Password"]
            ?? throw new InvalidOperationException("RabbitMq:Password nao configurado.");
        services.AddScoped<IPublicadorEventos, PublicadorEventos>();
        services.AddMassTransit(x =>
        {
            x.AddEntityFrameworkOutbox<ClientesDbContext>(o =>
            {
                o.UsePostgres();
                o.UseBusOutbox();
                o.QueryDelay = TimeSpan.FromSeconds(1);
            });
            x.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(host, "/", h =>
                {
                    h.Username(usuario);
                    h.Password(senha);
                });
                cfg.ConfigureEndpoints(context);
            });
        });
        return services;
    }
}
