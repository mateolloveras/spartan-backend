using System.Net;
using System.Text;
using System.Text.Json;
using System.Net.Http.Headers;
using SpartanGym.Domain.Entities;
using SpartanGym.Domain.Enums;
using SpartanGym.Tests.Support;

namespace SpartanGym.Tests.Presentation;

public class UsersEndpointsTests : IDisposable
{
    private static readonly string[] ProfileKeys =
        ["member_number", "first_name", "last_name", "email", "dni", "phone", "role", "status"];

    private readonly UsersWebApplicationFactory _factory = new();
    private readonly HttpClient _client;

    public UsersEndpointsTests()
    {
        _client = _factory.CreateClient();
    }

    public void Dispose() => _factory.Dispose();

    private static string Token(string? sub = "sub-1", string? email = "ana@spartan-gym.test", params string[] roles) =>
        TestTokens.ForUser(sub, email, "Ana", "Paz", roles);

    public static TheoryData<string, string> Operations => new()
    {
        { "POST", UserApi.Sync },
        { "GET", UserApi.Me },
        { "PUT", UserApi.Me }
    };

    private Task<HttpResponseMessage> CallAsync(string method, string url, string? token) =>
        _client.SendAsync(new HttpMethod(method), url, token, method == "PUT" ? new { dni = "12345678" } : null);

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string detail)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(detail, (await response.ReadJsonAsync()).GetProperty("detail").GetString());
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task SinToken_401(string method, string url)
    {
        await AssertProblemAsync(
            await CallAsync(method, url, null), HttpStatusCode.Unauthorized, "Se requiere autenticación válida.");
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task TokenSinSub_401(string method, string url)
    {
        await AssertProblemAsync(
            await CallAsync(method, url, Token(sub: null, roles: "client")),
            HttpStatusCode.Unauthorized,
            "El token no identifica a un usuario.");
        Assert.Empty(_factory.Store.Users);
    }

    [Fact]
    public async Task TokenSinRol_PuedeUsarLasTres()
    {
        var token = Token();

        foreach (var (method, url) in new[] { ("POST", UserApi.Sync), ("GET", UserApi.Me), ("PUT", UserApi.Me) })
            Assert.Equal(HttpStatusCode.OK, (await CallAsync(method, url, token)).StatusCode);
    }

    [Fact]
    public async Task LasTresDevuelvenLaFichaExacta()
    {
        var token = Token(roles: ["offline_access", "client", "admin"]);

        foreach (var method in new[] { "POST", "GET", "PUT" })
        {
            var response = await CallAsync(method, method == "POST" ? UserApi.Sync : UserApi.Me, token);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.ReadJsonAsync();
            Assert.Equal(ProfileKeys, body.EnumerateObject().Select(p => p.Name));
            Assert.Equal(1, body.GetProperty("member_number").GetInt32());
            Assert.Equal("Ana", body.GetProperty("first_name").GetString());
            Assert.Equal("Paz", body.GetProperty("last_name").GetString());
            Assert.Equal("ana@spartan-gym.test", body.GetProperty("email").GetString());
            Assert.Equal(JsonValueKind.Null, body.GetProperty("phone").ValueKind);
            Assert.Equal(method == "PUT" ? JsonValueKind.String : JsonValueKind.Null, body.GetProperty("dni").ValueKind);
            Assert.Equal("admin", body.GetProperty("role").GetString());
            Assert.Equal("active", body.GetProperty("status").GetString());
        }
    }

    [Fact]
    public async Task SinRol_EstadoPendingApproval()
    {
        var response = await _client.SendAsync(HttpMethod.Post, UserApi.Sync, Token());

        var body = await response.ReadJsonAsync();
        Assert.Equal("client", body.GetProperty("role").GetString());
        Assert.Equal("pending_approval", body.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Put_Invalido_400ConErrorsPorCampo_AntesQue404()
    {
        var response = await _client.SendAsync(HttpMethod.Put, UserApi.Me, Token(), new { dni = "12", phone = "abc" });

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "Uno o más campos no son válidos.");
        var errors = (await response.ReadJsonAsync()).GetProperty("errors");
        Assert.Equal("El DNI debe tener 7 u 8 dígitos.", errors.GetProperty("dni")[0].GetString());
        Assert.Equal(
            "El teléfono solo puede tener números, espacios, +, - y paréntesis.",
            errors.GetProperty("phone")[0].GetString());
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("PUT")]
    public async Task SinSincronizar_404(string method)
    {
        await AssertProblemAsync(
            await CallAsync(method, UserApi.Me, Token()),
            HttpStatusCode.NotFound,
            "Todavía no registramos tu perfil. Volvé a iniciar sesión.");
    }

    [Fact]
    public async Task Sync_CorreoAjeno_409()
    {
        await _client.SendAsync(HttpMethod.Post, UserApi.Sync, Token("otro"));

        var response = await _client.SendAsync(HttpMethod.Post, UserApi.Sync, Token());

        await AssertProblemAsync(
            response,
            HttpStatusCode.Conflict,
            "Ese correo ya está registrado en otra cuenta. Pedile ayuda al administrador.");
    }

    [Fact]
    public async Task Sync_SinCorreo_409()
    {
        var response = await _client.SendAsync(HttpMethod.Post, UserApi.Sync, Token(email: null));

        await AssertProblemAsync(
            response,
            HttpStatusCode.Conflict,
            "Tu cuenta no tiene un correo electrónico. Pedile al administrador que lo complete.");
    }

    [Fact]
    public async Task Put_UsuarioInactivo_409()
    {
        var user = _factory.Store.Seed(UserEntity.Register(
            "sub-1", "ana@spartan-gym.test", "Ana", "Paz", [UserRole.Client], FixedTimeProvider.Start));
        typeof(UserEntity).GetProperty(nameof(UserEntity.Status))!.SetValue(user, UserStatus.Inactive);

        var response = await CallAsync("PUT", UserApi.Me, Token());

        await AssertProblemAsync(
            response, HttpStatusCode.Conflict, "Tu cuenta está desactivada y no podés modificar tus datos.");
    }

    [Fact]
    public async Task Put_IgnoraOtrosCampos_YVacioBorraAmbos()
    {
        var token = Token(roles: "client");
        await _client.SendAsync(HttpMethod.Post, UserApi.Sync, token);

        var updated = await _client.SendAsync(HttpMethod.Put, UserApi.Me, token, new
        {
            dni = " 12345678 ",
            phone = "123456",
            role = "admin",
            status = "inactive",
            email = "otra@spartan-gym.test",
            member_number = 99
        });
        var body = await updated.ReadJsonAsync();
        Assert.Equal("12345678", body.GetProperty("dni").GetString());
        Assert.Equal("123456", body.GetProperty("phone").GetString());
        Assert.Equal("client", body.GetProperty("role").GetString());
        Assert.Equal("active", body.GetProperty("status").GetString());
        Assert.Equal("ana@spartan-gym.test", body.GetProperty("email").GetString());
        Assert.Equal(1, body.GetProperty("member_number").GetInt32());

        var cleared = await (await _client.SendAsync(HttpMethod.Put, UserApi.Me, token, new { })).ReadJsonAsync();
        Assert.Equal(JsonValueKind.Null, cleared.GetProperty("dni").ValueKind);
        Assert.Equal(JsonValueKind.Null, cleared.GetProperty("phone").ValueKind);
    }

    [Theory]
    [InlineData("""{ "dni": 12345678 }""", "application/json", HttpStatusCode.BadRequest)]
    [InlineData("{", "application/json", HttpStatusCode.BadRequest)]
    [InlineData("", "application/json", HttpStatusCode.BadRequest)]
    [InlineData("dni=1", "text/plain", HttpStatusCode.UnsupportedMediaType)]
    public async Task Put_BodyNoLegible(string content, string mediaType, HttpStatusCode expected)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, UserApi.Me)
        {
            Content = new StringContent(content, Encoding.UTF8, mediaType)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token());

        var response = await _client.SendAsync(request);

        Assert.Equal(expected, response.StatusCode);
    }
}
