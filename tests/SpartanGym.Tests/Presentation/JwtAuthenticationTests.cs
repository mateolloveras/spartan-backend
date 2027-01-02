using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using SpartanGym.Tests.Support;

namespace SpartanGym.Tests.Presentation;

public class JwtAuthenticationTests : IClassFixture<JwtWebApplicationFactory>
{
    private const string WhoAmI = "/api/auth/whoami";

    private readonly HttpClient _client;

    public JwtAuthenticationTests(JwtWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    private static Task<HttpResponseMessage> GetAsync(HttpClient client, string url, string? token = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return client.SendAsync(request);
    }

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        return JsonDocument.Parse(text).RootElement.Clone();
    }

    private static List<string?> Roles(JsonElement body) =>
        body.GetProperty("roles").EnumerateArray().Select(r => r.GetString()).ToList();

    private static async Task AssertUnauthorizedAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await ReadAsync(response);
        Assert.Equal("No autorizado", body.GetProperty("title").GetString());
        Assert.Equal("Se requiere autenticación válida.", body.GetProperty("detail").GetString());
    }

    [Theory]
    [InlineData("client")]
    [InlineData("employee")]
    [InlineData("admin")]
    public async Task WhoAmI_ConCadaRol_Devuelve200(string role)
    {
        var response = await GetAsync(_client, WhoAmI, TestTokens.WithRoles(role));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadAsync(response);
        Assert.Equal([role], Roles(body));
        Assert.False(body.TryGetProperty("id", out _));
    }

    [Fact]
    public async Task WhoAmI_NoExponeRolesAjenos()
    {
        var token = TestTokens.Create(
            realmAccess: """{ "roles": ["offline_access", "uma_authorization", "client", 7] }""",
            extraClaims: new Dictionary<string, object>
            {
                ["resource_access"] = JsonSerializer.Deserialize<JsonElement>(
                    """{ "spartan-gym-web": { "roles": ["admin"] } }""")
            });

        var response = await GetAsync(_client, WhoAmI, token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(["client"], Roles(await ReadAsync(response)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("\"admin\"")]
    [InlineData("""["admin"]""")]
    [InlineData("""{ "roles": "admin" }""")]
    [InlineData("""{ "otra": [] }""")]
    public async Task WhoAmI_SinRealmAccessOMalformado_Devuelve200ConListaVacia(string? realmAccess)
    {
        var response = await GetAsync(_client, WhoAmI, TestTokens.Create(realmAccess));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(Roles(await ReadAsync(response)));
    }

    [Fact]
    public async Task WhoAmI_SinToken_Devuelve401()
    {
        await AssertUnauthorizedAsync(await GetAsync(_client, WhoAmI));
    }

    [Fact]
    public async Task WhoAmI_TokenMalFormado_Devuelve401()
    {
        await AssertUnauthorizedAsync(await GetAsync(_client, WhoAmI, "no-es-un-jwt"));
    }

    [Fact]
    public async Task WhoAmI_FirmaInvalida_Devuelve401()
    {
        var token = TestTokens.Create(key: TestTokens.CreateKey());

        await AssertUnauthorizedAsync(await GetAsync(_client, WhoAmI, token));
    }

    [Fact]
    public async Task WhoAmI_OtroEmisor_Devuelve401()
    {
        var token = TestTokens.Create(issuer: "https://otro.test/realms/spartan-gym");

        await AssertUnauthorizedAsync(await GetAsync(_client, WhoAmI, token));
    }

    [Fact]
    public async Task WhoAmI_OtraAudiencia_Devuelve401()
    {
        var token = TestTokens.Create(audience: "otra-api");

        await AssertUnauthorizedAsync(await GetAsync(_client, WhoAmI, token));
    }

    [Fact]
    public async Task WhoAmI_VencidoFueraDeTolerancia_Devuelve401()
    {
        var token = TestTokens.Create(expires: DateTime.UtcNow.AddMinutes(-1));

        await AssertUnauthorizedAsync(await GetAsync(_client, WhoAmI, token));
    }

    [Theory]
    [InlineData("client", "client", HttpStatusCode.OK)]
    [InlineData("client", "employee", HttpStatusCode.Forbidden)]
    [InlineData("client", "admin", HttpStatusCode.Forbidden)]
    [InlineData("employee", "client", HttpStatusCode.Forbidden)]
    [InlineData("employee", "employee", HttpStatusCode.OK)]
    [InlineData("employee", "admin", HttpStatusCode.Forbidden)]
    [InlineData("admin", "client", HttpStatusCode.Forbidden)]
    [InlineData("admin", "employee", HttpStatusCode.Forbidden)]
    [InlineData("admin", "admin", HttpStatusCode.OK)]
    public async Task Politica_PermiteSoloSuRol(string role, string policy, HttpStatusCode expected)
    {
        var response = await GetAsync(_client, $"/api/__probe/policy/{policy}", TestTokens.WithRoles(role));

        Assert.Equal(expected, response.StatusCode);
        if (expected == HttpStatusCode.Forbidden)
        {
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            Assert.Equal("Acceso denegado", (await ReadAsync(response)).GetProperty("title").GetString());
        }
    }

    [Fact]
    public async Task EndpointSinAtributos_SinToken_Devuelve401()
    {
        await AssertUnauthorizedAsync(await GetAsync(_client, "/api/__probe/default-protected"));
    }

    [Fact]
    public async Task EndpointSinAtributos_ConToken_Devuelve200()
    {
        var response = await GetAsync(_client, "/api/__probe/default-protected", TestTokens.WithRoles());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task RutaInexistente_SinToken_Devuelve404()
    {
        var response = await GetAsync(_client, "/api/no-existe");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task KeycloakCaido_HealthRespondeYTokenDa401()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("Keycloak:Authority", "http://127.0.0.1:1/realms/spartan-gym");
            builder.UseSetting("ConnectionStrings:Default", "Host=127.0.0.1;Port=1;Database=test");
        });
        var client = factory.CreateClient();

        var health = await GetAsync(client, "/api/health");
        var whoAmI = await GetAsync(client, WhoAmI, TestTokens.WithRoles("admin"));

        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        await AssertUnauthorizedAsync(whoAmI);
    }
}
