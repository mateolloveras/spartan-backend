using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Hosting;
using SpartanGym.Tests.Support;

namespace SpartanGym.Tests.Presentation;

public class CorsTests : IClassFixture<JwtWebApplicationFactory>
{
    private const string Origin = "http://localhost:4200";
    private const string AllowOrigin = "Access-Control-Allow-Origin";

    private readonly JwtWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public CorsTests(JwtWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private static Task<HttpResponseMessage> SendAsync(
        HttpClient client, string url, string origin, string? token = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add("Origin", origin);
        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return client.SendAsync(request);
    }

    private static void AssertAllowed(HttpResponseMessage response, string origin) =>
        Assert.Equal(origin, Assert.Single(response.Headers.GetValues(AllowOrigin)));

    [Theory]
    [InlineData("/api/auth/whoami", "admin", HttpStatusCode.OK)]
    [InlineData("/api/auth/whoami", null, HttpStatusCode.Unauthorized)]
    [InlineData("/api/__probe/policy/admin", "client", HttpStatusCode.Forbidden)]
    public async Task OrigenConfigurado_RecibeHeader(string url, string? role, HttpStatusCode expected)
    {
        var token = role is null ? null : TestTokens.WithRoles(role);

        var response = await SendAsync(_client, url, Origin, token);

        Assert.Equal(expected, response.StatusCode);
        AssertAllowed(response, Origin);
    }

    [Fact]
    public async Task Preflight_ConAuthorization_PermiteElOrigen()
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/auth/whoami");
        request.Headers.Add("Origin", Origin);
        request.Headers.Add("Access-Control-Request-Method", "GET");
        request.Headers.Add("Access-Control-Request-Headers", "authorization");

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        AssertAllowed(response, Origin);
        Assert.Contains("authorization", string.Join(",", response.Headers.GetValues("Access-Control-Allow-Headers")));
    }

    [Fact]
    public async Task OrigenNoConfigurado_NoRecibeHeader()
    {
        var response = await SendAsync(_client, "/api/health", "http://otro.test");

        Assert.False(response.Headers.Contains(AllowOrigin));
    }

    [Fact]
    public async Task OrigenesSalenDeConfiguracion()
    {
        using var factory = _factory.WithWebHostBuilder(
            b => b.UseSetting("Cors:AllowedOrigins:0", "https://front.test/"));
        var client = factory.CreateClient();

        var configured = await SendAsync(client, "/api/health", "https://front.test");
        var previous = await SendAsync(client, "/api/health", Origin);

        AssertAllowed(configured, "https://front.test");
        Assert.False(previous.Headers.Contains(AllowOrigin));
    }
}
