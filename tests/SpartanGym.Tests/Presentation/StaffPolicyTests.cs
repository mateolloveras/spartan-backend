using System.Net;
using SpartanGym.Tests.Support;

namespace SpartanGym.Tests.Presentation;

public class StaffPolicyTests : IClassFixture<JwtWebApplicationFactory>
{
    private readonly HttpClient _client;

    public StaffPolicyTests(JwtWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Theory]
    [InlineData("employee", HttpStatusCode.OK)]
    [InlineData("admin", HttpStatusCode.OK)]
    [InlineData("client", HttpStatusCode.Forbidden)]
    [InlineData(null, HttpStatusCode.Forbidden)]
    public async Task Staff_PermiteEmpleadoYAdmin(string? role, HttpStatusCode expected)
    {
        var token = role is null ? TestTokens.WithRoles() : TestTokens.WithRoles(role);

        var response = await _client.SendAsync(HttpMethod.Get, "/api/__probe/policy/staff", token);

        Assert.Equal(expected, response.StatusCode);
    }
}
