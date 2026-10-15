using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SpartanGym.Domain.Repositories;
using SpartanGym.Infrastructure;
using SpartanGym.Infrastructure.Persistence;
using SpartanGym.Tests.Support;

namespace SpartanGym.Tests.Persistence;

public class UnitOfWorkTests
{
    private static IConfiguration Config() => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Default"] = ProbeDbContext.DummyConnectionString })
        .Build();

    private static ServiceProvider BuildProvider() =>
        new ServiceCollection().AddLogging().AddInfrastructure(Config()).BuildServiceProvider();

    [Fact]
    public void IUnitOfWork_ResuelveAUnitOfWork()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();

        Assert.IsType<UnitOfWork>(scope.ServiceProvider.GetRequiredService<IUnitOfWork>());
    }

    [Theory]
    [InlineData(typeof(IUnitOfWork))]
    [InlineData(typeof(SpartanGymDbContext))]
    public void Servicios_SonScoped(Type serviceType)
    {
        var services = new ServiceCollection().AddLogging().AddInfrastructure(Config());

        Assert.Equal(ServiceLifetime.Scoped, services.Single(d => d.ServiceType == serviceType).Lifetime);
    }

    [Fact]
    public void EnUnScope_MismoDbContextEnDosResoluciones()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();

        Assert.Same(
            scope.ServiceProvider.GetRequiredService<SpartanGymDbContext>(),
            scope.ServiceProvider.GetRequiredService<SpartanGymDbContext>());
    }

    [Fact]
    public async Task SaveChangesAsync_SinCambios_Devuelve0()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();

        var result = await scope.ServiceProvider.GetRequiredService<IUnitOfWork>()
            .SaveChangesAsync(CancellationToken.None);

        Assert.Equal(0, result);
    }

    [Fact]
    public void Factory_ResuelveIUnitOfWork()
    {
        using var factory = new SpartanWebApplicationFactory();
        using var scope = factory.Services.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IUnitOfWork>());
    }
}
