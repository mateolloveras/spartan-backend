using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using SpartanGym.Domain.Repositories;
using SpartanGym.Infrastructure.Persistence;
using SpartanGym.Infrastructure.Persistence.Repositories;

namespace SpartanGym.Tests.Support;

public sealed class PostgresWebApplicationFactory(string connectionString) : JwtWebApplicationFactory
{
    public Gate? EmailGate { get; set; }
    public Gate? DniGate { get; set; }
    public CapturingLoggerProvider? Logs { get; init; }

    public HttpClient CreateVerifiedClient()
    {
        var client = CreateClient();

        using var scope = Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<SpartanGymDbContext>().Database
            .GetDbConnection().Database;

        if (!database.StartsWith(PostgresFixture.DatabasePrefix, StringComparison.Ordinal))
            throw new InvalidOperationException("Los tests solo pueden usar bases spartan_test_*.");

        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("ConnectionStrings:Default", connectionString);

        builder.ConfigureTestServices(services =>
        {
            services.Replace(ServiceDescriptor.Scoped<IUserRepository>(
                provider => new GatedUserRepository(
                    new UserRepository(provider.GetRequiredService<SpartanGymDbContext>()),
                    () => EmailGate,
                    () => DniGate)));

            if (Logs is not null)
                services.AddSingleton<ILoggerProvider>(Logs);
        });
    }
}
