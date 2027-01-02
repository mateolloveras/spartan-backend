using System.Net;
using System.Text.Json;
using SpartanGym.Domain.Entities;
using SpartanGym.Domain.Enums;
using SpartanGym.Tests.Support;

namespace SpartanGym.Tests.Presentation;

public class UserListingEndpointsTests : IDisposable
{
    private static readonly string[] ItemKeys =
        ["id", "member_number", "first_name", "last_name", "email", "role", "status"];

    private static readonly string[] DetailKeys =
        ["id", "member_number", "first_name", "last_name", "email", "dni", "phone", "role", "status"];

    private readonly UsersWebApplicationFactory _factory = new();
    private readonly HttpClient _client;
    private readonly UserEntity _user;

    public UserListingEndpointsTests()
    {
        _client = _factory.CreateClient();
        _user = Seed("ana");
    }

    public void Dispose() => _factory.Dispose();

    private UserEntity Seed(string key, params UserRole[] roles) =>
        _factory.Store.Seed(UserEntity.Register(
            $"sub-{key}", $"{key}@spartan-gym.test", "Ana", "Paz", roles, FixedTimeProvider.Start));

    private static string Token(params string[] roles) =>
        TestTokens.ForUser("sub-admin", "admin@spartan-gym.test", "Admin", "Uno", roles);

    private Task<HttpResponseMessage> GetAsync(string url, string? token) =>
        _client.SendAsync(HttpMethod.Get, url, token);

    private Task<HttpResponseMessage> AdminGetAsync(string url) => GetAsync(url, Token("admin"));

    private static IEnumerable<string> Keys(JsonElement element) => element.EnumerateObject().Select(p => p.Name);

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string detail)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(detail, (await response.ReadJsonAsync()).GetProperty("detail").GetString());
    }

    private string[] Urls() => [UserApi.Users, $"{UserApi.Users}/{_user.Id}", UserApi.Summary];

    [Theory]
    [InlineData(HttpStatusCode.OK, "admin")]
    [InlineData(HttpStatusCode.OK, "client", "admin")]
    [InlineData(HttpStatusCode.Forbidden, "employee")]
    [InlineData(HttpStatusCode.Forbidden, "client")]
    [InlineData(HttpStatusCode.Forbidden, "offline_access")]
    [InlineData(HttpStatusCode.Forbidden)]
    public async Task Permisos(HttpStatusCode expected, params string[] roles)
    {
        foreach (var url in Urls())
        {
            var response = await GetAsync(url, Token(roles));

            Assert.Equal(expected, response.StatusCode);
            if (expected == HttpStatusCode.Forbidden)
                await AssertProblemAsync(response, expected, "No tiene permisos para realizar esta operación.");
        }
    }

    [Fact]
    public async Task SinToken_401()
    {
        foreach (var url in Urls())
        {
            await AssertProblemAsync(
                await GetAsync(url, null), HttpStatusCode.Unauthorized, "Se requiere autenticación válida.");
        }
    }

    [Fact]
    public async Task NoAdmin_RecibeProhibidoAntesDeValidarOBuscar()
    {
        var token = Token("employee");

        foreach (var url in new[] { $"{UserApi.Users}?page=0", $"{UserApi.Users}/{Guid.NewGuid()}" })
            Assert.Equal(HttpStatusCode.Forbidden, (await GetAsync(url, token)).StatusCode);

        Assert.Equal(0, _factory.Store.SearchCount);
    }

    [Fact]
    public async Task Listado_EnvoltorioEItemExactos()
    {
        var response = await AdminGetAsync(UserApi.Users);
        var body = await response.ReadJsonAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(["items", "page", "page_size", "total_count"], Keys(body));
        Assert.Equal(1, body.GetProperty("page").GetInt32());
        Assert.Equal(20, body.GetProperty("page_size").GetInt32());
        Assert.Equal(1, body.GetProperty("total_count").GetInt32());

        var item = Assert.Single(body.GetProperty("items").EnumerateArray());
        Assert.Equal(ItemKeys, Keys(item));
        Assert.Equal(_user.Id, item.GetProperty("id").GetGuid());
        Assert.Equal(1, item.GetProperty("member_number").GetInt32());
        Assert.Equal("client", item.GetProperty("role").GetString());
        Assert.Equal("pending_approval", item.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Ficha_NueveClavesConNulos()
    {
        var response = await AdminGetAsync($"{UserApi.Users}/{_user.Id}");
        var body = await response.ReadJsonAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(DetailKeys, Keys(body));
        Assert.Equal(JsonValueKind.Null, body.GetProperty("dni").ValueKind);
        Assert.Equal(JsonValueKind.Null, body.GetProperty("phone").ValueKind);
    }

    [Fact]
    public async Task Ficha_Inexistente_404()
    {
        await AssertProblemAsync(
            await AdminGetAsync($"{UserApi.Users}/{Guid.NewGuid()}"),
            HttpStatusCode.NotFound,
            "El usuario solicitado no existe.");
    }

    [Fact]
    public async Task Ficha_IdNoUuid_404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await AdminGetAsync($"{UserApi.Users}/abc")).StatusCode);
    }

    [Fact]
    public async Task SummaryYMe_NoSeInterpretanComoId()
    {
        var summary = await (await AdminGetAsync(UserApi.Summary)).ReadJsonAsync();

        Assert.Equal(["pending_approval_count"], Keys(summary));
        Assert.Equal(1, summary.GetProperty("pending_approval_count").GetInt32());

        var me = await (await GetAsync(
            UserApi.Me, TestTokens.ForUser("sub-ana", "ana@spartan-gym.test", "Ana", "Paz", "client")))
            .ReadJsonAsync();

        Assert.Equal(ItemKeys.Length + 1, Keys(me).Count());
        Assert.DoesNotContain("id", Keys(me));
        Assert.DoesNotContain("keycloak_id", Keys(me));
    }

    [Theory]
    [InlineData("page=0", "page", "La página debe ser un número entero mayor o igual a 1.")]
    [InlineData("page=-1", "page", "La página debe ser un número entero mayor o igual a 1.")]
    [InlineData("page=abc", "page", "La página debe ser un número entero mayor o igual a 1.")]
    [InlineData("page=2147483648", "page", "La página debe ser un número entero mayor o igual a 1.")]
    [InlineData("page_size=0", "page_size", "El tamaño de página debe estar entre 1 y 100.")]
    [InlineData("page_size=101", "page_size", "El tamaño de página debe estar entre 1 y 100.")]
    [InlineData("page_size=abc", "page_size", "El tamaño de página debe estar entre 1 y 100.")]
    [InlineData("role=Client", "role", "El rol debe ser client, employee o admin.")]
    [InlineData("role=1", "role", "El rol debe ser client, employee o admin.")]
    [InlineData("role=all", "role", "El rol debe ser client, employee o admin.")]
    [InlineData("status=pending", "status", "El estado debe ser active, inactive o pending_approval.")]
    public async Task ParametroInvalido_400(string query, string key, string message)
    {
        var response = await AdminGetAsync($"{UserApi.Users}?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.ReadJsonAsync();
        Assert.Equal("Uno o más campos no son válidos.", body.GetProperty("detail").GetString());
        var errors = body.GetProperty("errors");
        Assert.Equal([key], Keys(errors));
        Assert.Equal(message, Assert.Single(errors.GetProperty(key).EnumerateArray()).GetString());
        Assert.Equal(0, _factory.Store.SearchCount);
    }

    [Fact]
    public async Task VariosParametrosInvalidos_UnErrorPorClave()
    {
        var search = new string('a', 101);

        var response = await AdminGetAsync($"{UserApi.Users}?page=0&page_size=0&search={search}&role=x&status=x");

        var errors = (await response.ReadJsonAsync()).GetProperty("errors");
        Assert.Equal(
            ["page", "page_size", "role", "search", "status"],
            Keys(errors).Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("role=")]
    [InlineData("status=")]
    [InlineData("search=%20")]
    [InlineData("page=")]
    [InlineData("page_size=")]
    [InlineData("page_size=1")]
    [InlineData("page_size=100")]
    [InlineData("sort_by=email&sort_dir=desc&otro=1")]
    public async Task ParametroVacioODesconocido_200(string query)
    {
        var response = await AdminGetAsync($"{UserApi.Users}?{query}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(_factory.Store.LastCriteria!.Terms);
        Assert.Null(_factory.Store.LastCriteria.Role);
        Assert.Null(_factory.Store.LastCriteria.Status);
    }

    [Theory]
    [InlineData("page=1&page=abc")]
    [InlineData("page=abc&page=1")]
    [InlineData("page_size=5&page_size=500")]
    [InlineData("search=a&search=b")]
    [InlineData("role=admin&role=x")]
    [InlineData("status=active&status=inactive")]
    public async Task ParametroRepetido_NuncaDa500(string query)
    {
        var response = await AdminGetAsync($"{UserApi.Users}?{query}");

        Assert.Contains(response.StatusCode, new[] { HttpStatusCode.OK, HttpStatusCode.BadRequest });
    }

    [Fact]
    public async Task PaginaMaxima_200Vacia()
    {
        var response = await AdminGetAsync($"{UserApi.Users}?page=2147483647&page_size=100");
        var body = await response.ReadJsonAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(body.GetProperty("items").EnumerateArray());
        Assert.Equal(2147483647, body.GetProperty("page").GetInt32());
        Assert.Equal(1, body.GetProperty("total_count").GetInt32());
    }
}
