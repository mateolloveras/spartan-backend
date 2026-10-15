using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SpartanGym.Domain.Repositories;
using SpartanGym.Infrastructure;
using SpartanGym.Infrastructure.Persistence;

namespace SpartanGym.Tests.Persistence;

public class ConnectionStringTests
{
    private static IConfiguration Config(string? value)
    {
        var data = new Dictionary<string, string?>();
        if (value is not null)
            data["ConnectionStrings:Default"] = value;
        return new ConfigurationBuilder().AddInMemoryCollection(data).Build();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AddInfrastructure_SinCadena_Lanza(string? value)
    {
        var ex = Assert.Throws<InvalidOperationException>(
            () => new ServiceCollection().AddLogging().AddInfrastructure(Config(value)));

        Assert.Contains("ConnectionStrings:Default", ex.Message);
    }

    [Fact]
    public void AddInfrastructure_CadenaValida_RegistraServicios()
    {
        var services = new ServiceCollection().AddLogging();

        services.AddInfrastructure(Config("Host=localhost;Database=test"));

        Assert.Contains(services, d => d.ServiceType == typeof(SpartanGymDbContext));
        Assert.Contains(services, d => d.ServiceType == typeof(IUnitOfWork));
    }
}
