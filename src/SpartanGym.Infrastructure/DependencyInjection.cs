using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SpartanGym.Domain.Repositories;
using SpartanGym.Infrastructure.Persistence;
using SpartanGym.Infrastructure.Persistence.Repositories;

namespace SpartanGym.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(SpartanGymDbContextOptions.ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                "Falta la cadena de conexión 'ConnectionStrings:Default'. Configurala con user-secrets o con la variable de entorno ConnectionStrings__Default (ver docs/setup.md).");

        services.AddDbContext<SpartanGymDbContext>(o => SpartanGymDbContextOptions.Configure(o, connectionString));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IUserRepository, UserRepository>();

        return services;
    }
}
