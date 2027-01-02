using System.Net;
using System.Text.Json;
using Npgsql;
using SpartanGym.Tests.Support;

namespace SpartanGym.Tests.Postgres;

// Filtros, búsqueda, orden y paginación solo se pueden probar contra PostgreSQL
[Collection(PostgresCollection.Name)]
public class UserListingTests(PostgresFixture fixture) : IAsyncLifetime
{
    private static readonly string AdminToken = TestTokens.WithRoles("admin");

    private PostgresWebApplicationFactory? _factory;
    private HttpClient? _client;
    private readonly CapturingLoggerProvider _logs = new();

    private HttpClient Client => _client!;

    public async Task InitializeAsync()
    {
        if (!PostgresEnvironment.Enabled)
            return;

        await fixture.ResetAsync();
        _factory = new PostgresWebApplicationFactory(fixture.ConnectionString) { Logs = _logs };
        _client = _factory.CreateVerifiedClient();
    }

    public Task DisposeAsync()
    {
        _factory?.Dispose();
        return Task.CompletedTask;
    }

    // Sin dígitos ni las letras m y l, para que el correo no coincida por accidente con una búsqueda
    private static string DefaultEmail(int memberNumber) =>
        string.Concat(memberNumber.ToString().Select(digit => (char)('a' + (digit - '0')))) + "@spartan-gym.test";

    private async Task<Guid> SeedAsync(
        int memberNumber,
        string firstName = "Ana",
        string lastName = "Paz",
        string? email = null,
        string role = "client",
        string status = "active",
        string? dni = null,
        string? phone = null)
    {
        var id = Guid.NewGuid();

        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO users (id, keycloak_id, member_number, first_name, last_name, email, dni, phone, role, status, created_at, updated_at)
            OVERRIDING SYSTEM VALUE
            VALUES (@id, @sub, @number, @first, @last, @email, @dni, @phone, @role, @status, now(), now())
            """,
            connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("sub", $"sub-{memberNumber}");
        command.Parameters.AddWithValue("number", memberNumber);
        command.Parameters.AddWithValue("first", firstName);
        command.Parameters.AddWithValue("last", lastName);
        command.Parameters.AddWithValue("email", email ?? DefaultEmail(memberNumber));
        command.Parameters.AddWithValue("dni", (object?)dni ?? DBNull.Value);
        command.Parameters.AddWithValue("phone", (object?)phone ?? DBNull.Value);
        command.Parameters.AddWithValue("role", role);
        command.Parameters.AddWithValue("status", status);
        await command.ExecuteNonQueryAsync();

        return id;
    }

    private async Task<List<string>> ColumnAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();

        var values = new List<string>();
        while (await reader.ReadAsync())
            values.Add(reader.GetString(0));

        return values;
    }

    private async Task<JsonElement> GetAsync(string url)
    {
        var response = await Client.SendAsync(HttpMethod.Get, url, AdminToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.ReadJsonAsync();
    }

    private async Task<(List<int> Numbers, int Total)> ListAsync(string query = "")
    {
        var body = await GetAsync($"{UserApi.Users}?{query}");

        return (
            body.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("member_number").GetInt32()).ToList(),
            body.GetProperty("total_count").GetInt32());
    }

    // Números de socio que coinciden, sin importar el orden
    private async Task AssertSearchAsync(string search, params int[] expected)
    {
        var (numbers, total) = await ListAsync($"search={Uri.EscapeDataString(search)}");

        Assert.True(
            expected.Order().SequenceEqual(numbers.Order()),
            $"'{search}': esperado [{string.Join(',', expected)}], obtenido [{string.Join(',', numbers)}]");
        Assert.Equal(expected.Length, total);
    }

    [PostgresFact]
    public async Task Paginacion_ConHomonimos_NoRepiteNiOmite()
    {
        // Se insertan al revés para que el orden esperado no salga del orden físico
        var ids = new List<Guid>();
        for (var number = 25; number >= 1; number--)
            ids.Add(await SeedAsync(number));

        var seen = new List<Guid>();
        for (var page = 1; page <= 4; page++)
        {
            var body = await GetAsync($"{UserApi.Users}?page={page}&page_size=10");
            var items = body.GetProperty("items").EnumerateArray().ToList();

            Assert.Equal(page switch { 1 or 2 => 10, 3 => 5, _ => 0 }, items.Count);
            Assert.Equal(25, body.GetProperty("total_count").GetInt32());
            Assert.Equal(
                Enumerable.Range((page - 1) * 10 + 1, items.Count),
                items.Select(i => i.GetProperty("member_number").GetInt32()));
            seen.AddRange(items.Select(i => i.GetProperty("id").GetGuid()));
        }

        Assert.Equal(ids.Order(), seen.Order());

        var (numbers, total) = await ListAsync("page=2147483647&page_size=100");
        Assert.Empty(numbers);
        Assert.Equal(25, total);
    }

    [PostgresFact]
    public async Task Filtros_RolEstadoYBusquedaSeCombinan()
    {
        await SeedAsync(1, "Juan", role: "client", status: "active");
        await SeedAsync(2, "Juan", role: "employee", status: "active");
        await SeedAsync(3, "Juan", role: "admin", status: "inactive");
        await SeedAsync(4, "Eva", role: "client", status: "pending_approval");
        await SeedAsync(5, "Juan", role: "client", status: "inactive");

        async Task AssertAsync(string query, params int[] expected)
        {
            var (numbers, total) = await ListAsync(query);

            Assert.Equal(expected, numbers.Order());
            Assert.Equal(expected.Length, total);
        }

        await AssertAsync("", 1, 2, 3, 4, 5);
        await AssertAsync("role=client", 1, 4, 5);
        await AssertAsync("role=employee", 2);
        await AssertAsync("role=admin", 3);
        await AssertAsync("status=active", 1, 2);
        await AssertAsync("status=inactive", 3, 5);
        await AssertAsync("status=pending_approval", 4);
        await AssertAsync("search=juan&role=client&status=active", 1);
        await AssertAsync("search=eva&role=employee");

        var (numbers, filteredTotal) = await ListAsync("role=client&page_size=1");
        Assert.Single(numbers);
        Assert.Equal(3, filteredTotal);
    }

    [PostgresFact]
    public async Task Busqueda_SinAcentosNiMayusculas()
    {
        await SeedAsync(1, "José", "Gómez", "jgomez@spartan-gym.test", dni: "30111222", phone: "1144445555");
        await SeedAsync(2, "Jose", "Ruiz", "contacto@otrodominio.test");
        await SeedAsync(3, "Lucía", "Peña");
        await SeedAsync(4, "Marta", "Pena");
        await SeedAsync(5, "Juan", "Pérez");
        await SeedAsync(6, "Juan", "Soto");

        await AssertSearchAsync("jose", 1, 2);
        await AssertSearchAsync("JOSÉ", 1, 2);
        await AssertSearchAsync("José", 1, 2);
        await AssertSearchAsync("pena", 3, 4);
        await AssertSearchAsync("PEÑA", 3, 4);
        await AssertSearchAsync("lucia", 3);
        await AssertSearchAsync("juan perez", 5);
        await AssertSearchAsync("  perez    JUAN  ", 5);
        await AssertSearchAsync("otrodom", 2);
        await AssertSearchAsync("GOMEZ@SPARTAN", 1);
        await AssertSearchAsync("juan ruiz");
        await AssertSearchAsync("30111222");
        await AssertSearchAsync("1144445555");
        await AssertSearchAsync("client");
        await AssertSearchAsync("active");
        // Una tilde suelta no es texto: no coincide con nadie
        await AssertSearchAsync("\u0301");
        await AssertSearchAsync("juan \u0301");
    }

    [PostgresFact]
    public async Task Busqueda_PorNumeroDeSocio()
    {
        await SeedAsync(482);
        await SeedAsync(4820);
        await SeedAsync(7, email: "lote482@spartan-gym.test");

        // El 7 aparece solo cuando la palabra completa está en su correo
        await AssertSearchAsync("482", 482, 7);
        await AssertSearchAsync("00482", 482);
        await AssertSearchAsync("ML-482", 482);
        await AssertSearchAsync("ML-00482", 482);
        await AssertSearchAsync("ml00482", 482);
        await AssertSearchAsync("ML-48");
        await AssertSearchAsync("ML - 482");
        await AssertSearchAsync("ML-4820", 4820);
        await AssertSearchAsync("123456789012345678901234567890");
    }

    [PostgresFact]
    public async Task Busqueda_LosSimbolosSonLiterales()
    {
        await SeedAsync(1, "Ana", "Cien%");
        await SeedAsync(2, "Bajo_Guion", "Paz");
        await SeedAsync(3, "Ana", @"Barra\Invertida");
        await SeedAsync(4, "Ana", "O'Brien");
        await SeedAsync(5, "Ana", "Paz");

        await AssertSearchAsync("%", 1);
        await AssertSearchAsync("_", 2);
        await AssertSearchAsync(@"\", 3);
        await AssertSearchAsync("'", 4);
        await AssertSearchAsync("o'brien", 4);
        // unaccent convierte los de ancho completo: tampoco deben actuar como comodines
        await AssertSearchAsync("％", 1);
        await AssertSearchAsync("＿", 2);
        await AssertSearchAsync("\0");
        await AssertSearchAsync("' OR 1=1 --");
    }

    [PostgresFact]
    public async Task Orden_ApellidoNombreYNumero_SinAcentosNiMayusculas()
    {
        await SeedAsync(1, "Ana", "Zárate");
        await SeedAsync(2, "Beto", "Zarate");
        await SeedAsync(3, "Carla", "alvarez");
        await SeedAsync(4, "Bruno", "Álvarez");
        await SeedAsync(5, "ana", "Alvarez");
        await SeedAsync(6, "Eva", "Otero");
        await SeedAsync(7, "Eva", "Ñandú");
        await SeedAsync(8, "Zoe", "");
        await SeedAsync(10, "Eva", "benitez");
        await SeedAsync(9, "Éva", "Benítez");
        await SeedAsync(11, "Eva", "Núñez");
        await SeedAsync(13, "eva", "Vega");
        await SeedAsync(12, "Eva", "Vega");

        var (numbers, _) = await ListAsync();

        Assert.Equal([8, 5, 4, 3, 9, 10, 7, 11, 6, 12, 13, 1, 2], numbers);
    }

    [PostgresFact]
    public async Task FichaYResumen()
    {
        var withData = await SeedAsync(1, dni: "30111222", phone: "+54 11 4444-5555", role: "employee");
        var withoutData = await SeedAsync(2, status: "pending_approval");

        var summary = await GetAsync(UserApi.Summary);
        Assert.Equal(1, summary.GetProperty("pending_approval_count").GetInt32());

        await SeedAsync(3, status: "pending_approval");
        await SeedAsync(4, status: "inactive");

        summary = await GetAsync(UserApi.Summary);
        var (_, total) = await ListAsync("status=pending_approval");
        Assert.Equal(2, summary.GetProperty("pending_approval_count").GetInt32());
        Assert.Equal(2, total);

        var full = await GetAsync($"{UserApi.Users}/{withData}");
        Assert.Equal(withData, full.GetProperty("id").GetGuid());
        Assert.Equal("30111222", full.GetProperty("dni").GetString());
        Assert.Equal("+54 11 4444-5555", full.GetProperty("phone").GetString());
        Assert.Equal("employee", full.GetProperty("role").GetString());

        var empty = await GetAsync($"{UserApi.Users}/{withoutData}");
        Assert.Equal(JsonValueKind.Null, empty.GetProperty("dni").ValueKind);
        Assert.Equal(JsonValueKind.Null, empty.GetProperty("phone").ValueKind);
    }

    [PostgresFact]
    public async Task SinPendientes_ResumenEnCero()
    {
        var summary = await GetAsync(UserApi.Summary);

        Assert.Equal(0, summary.GetProperty("pending_approval_count").GetInt32());
    }

    [PostgresFact]
    public async Task LasTresConsultas_NoEscriben()
    {
        var id = await SeedAsync(1, status: "pending_approval");
        await SeedAsync(2);
        const string snapshot = "SELECT id::text || '|' || xmin::text || '|' || updated_at::text FROM users ORDER BY id";
        var before = await ColumnAsync(snapshot);

        await ListAsync("search=ana");
        await GetAsync($"{UserApi.Users}/{id}");
        await GetAsync(UserApi.Summary);

        Assert.Equal(before, await ColumnAsync(snapshot));
    }

    [PostgresFact]
    public async Task ElTextoBuscado_NoQuedaEnElLogDeComandos()
    {
        // Con una coincidencia corren las dos consultas: el total y los ítems
        await SeedAsync(1, email: "marcadorprivado@spartan-gym.test");

        await AssertSearchAsync("marcadorprivado@spartan-gym.test", 1);

        Assert.Contains(_logs.Entries, e => e.StartsWith("Microsoft.EntityFrameworkCore.Database.Command", StringComparison.Ordinal));
        Assert.Contains(_logs.Entries, e => e.Contains("unaccent(@", StringComparison.Ordinal));
        Assert.DoesNotContain(_logs.Entries, e => e.Contains("marcadorprivado", StringComparison.OrdinalIgnoreCase));
    }

    [PostgresFact]
    public async Task Migracion_CreaIndiceYExtension()
    {
        Assert.Single(await ColumnAsync(
            "SELECT indexname::text FROM pg_indexes WHERE tablename = 'users' AND indexname = 'ix_users_status_role'"));
        Assert.Single(await ColumnAsync("SELECT extname::text FROM pg_extension WHERE extname = 'unaccent'"));
    }
}
