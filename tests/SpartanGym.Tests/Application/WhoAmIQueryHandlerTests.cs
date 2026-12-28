using SpartanGym.Application.Features.Auth.Queries.WhoAmI;

namespace SpartanGym.Tests.Application;

public class WhoAmIQueryHandlerTests
{
    private static async Task<IReadOnlyList<string>> HandleAsync(params string[] tokenRoles)
    {
        var response = await new WhoAmIQueryHandler().Handle(new WhoAmIQuery(tokenRoles), CancellationToken.None);
        return response.Roles;
    }

    [Fact]
    public async Task FiltraRolesAjenos()
    {
        var roles = await HandleAsync("offline_access", "admin", "uma_authorization");

        Assert.Equal(["admin"], roles);
    }

    [Fact]
    public async Task SinDuplicadosYEnOrdenFijo()
    {
        var roles = await HandleAsync("admin", "client", "employee", "admin");

        Assert.Equal(["client", "employee", "admin"], roles);
    }

    [Fact]
    public async Task SinRoles_DevuelveListaVacia()
    {
        Assert.Empty(await HandleAsync());
    }

    [Fact]
    public async Task RolConMayuscula_NoCuenta()
    {
        Assert.Empty(await HandleAsync("Admin"));
    }
}
