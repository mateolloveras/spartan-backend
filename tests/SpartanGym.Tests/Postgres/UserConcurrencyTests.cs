using System.Net;
using Microsoft.EntityFrameworkCore;
using SpartanGym.Application.Features.Users;
using SpartanGym.Domain.Entities;
using SpartanGym.Tests.Support;

namespace SpartanGym.Tests.Postgres;

[Collection(PostgresCollection.Name)]
public class UserConcurrencyTests(PostgresFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => PostgresEnvironment.Enabled ? fixture.ResetAsync() : Task.CompletedTask;

    public Task DisposeAsync() => Task.CompletedTask;

    private static string Token(string sub, string email) =>
        TestTokens.ForUser(sub, email, "Ana", "Paz", "client");

    private async Task<List<UserEntity>> UsersAsync()
    {
        await using var context = fixture.CreateContext();
        return await context.Set<UserEntity>().AsNoTracking().ToListAsync();
    }

    private static async Task<(List<int> Numbers, List<string> Conflicts)> ReadAsync(HttpResponseMessage[] responses)
    {
        var numbers = new List<int>();
        var conflicts = new List<string>();

        foreach (var response in responses)
        {
            var body = await response.ReadJsonAsync();
            if (response.StatusCode == HttpStatusCode.OK)
                numbers.Add(body.GetProperty("member_number").GetInt32());
            else
            {
                Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
                conflicts.Add(body.GetProperty("detail").GetString()!);
            }
        }

        return (numbers, conflicts);
    }

    [PostgresFact]
    public async Task MismoSubNuevo_ConBarrera_Todas200ConElMismoNumero()
    {
        using var factory = new PostgresWebApplicationFactory(fixture.ConnectionString);
        var client = factory.CreateVerifiedClient();
        var gate = factory.EmailGate = new Gate(10);
        var token = Token("sub-a", "a@spartan-gym.test");

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 10).Select(_ => client.SendAsync(HttpMethod.Post, UserApi.Sync, token)));

        var (numbers, conflicts) = await ReadAsync(responses);
        Assert.Equal(10, gate.Arrived);
        Assert.Empty(conflicts);
        Assert.Equal(10, numbers.Count);
        Assert.Equal(Assert.Single(await UsersAsync()).MemberNumber, Assert.Single(numbers.Distinct()));
    }

    [PostgresFact]
    public async Task MismoSubNuevo_SinBarrera_Todas200()
    {
        using var factory = new PostgresWebApplicationFactory(fixture.ConnectionString);
        var client = factory.CreateVerifiedClient();
        var token = Token("sub-a", "a@spartan-gym.test");

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 10).Select(_ => client.SendAsync(HttpMethod.Post, UserApi.Sync, token)));

        var (numbers, conflicts) = await ReadAsync(responses);
        Assert.Empty(conflicts);
        Assert.Single(numbers.Distinct());
        Assert.Single(await UsersAsync());
    }

    [PostgresFact]
    public async Task DistintoSubMismoCorreo_Uno200YElOtro409()
    {
        using var factory = new PostgresWebApplicationFactory(fixture.ConnectionString);
        var client = factory.CreateVerifiedClient();
        factory.EmailGate = new Gate(2);

        var responses = await Task.WhenAll(
            client.SendAsync(HttpMethod.Post, UserApi.Sync, Token("sub-a", "a@spartan-gym.test")),
            client.SendAsync(HttpMethod.Post, UserApi.Sync, Token("sub-b", "A@spartan-gym.test")));

        var (numbers, conflicts) = await ReadAsync(responses);
        Assert.Single(numbers);
        Assert.Equal(UserErrors.EmailTaken, Assert.Single(conflicts));
        Assert.Single(await UsersAsync());
    }

    [PostgresFact]
    public async Task MismoDniSimultaneo_Uno200YElOtro409()
    {
        using var factory = new PostgresWebApplicationFactory(fixture.ConnectionString);
        var client = factory.CreateVerifiedClient();
        var first = Token("sub-a", "a@spartan-gym.test");
        var second = Token("sub-b", "b@spartan-gym.test");
        await client.SendAsync(HttpMethod.Post, UserApi.Sync, first);
        await client.SendAsync(HttpMethod.Post, UserApi.Sync, second);
        factory.DniGate = new Gate(2);

        var responses = await Task.WhenAll(
            client.SendAsync(HttpMethod.Put, UserApi.Me, first, new { dni = "12345678" }),
            client.SendAsync(HttpMethod.Put, UserApi.Me, second, new { dni = "12345678" }));

        var (numbers, conflicts) = await ReadAsync(responses);
        Assert.Single(numbers);
        Assert.Equal(UserErrors.DniTaken, Assert.Single(conflicts));
        Assert.Single(await UsersAsync(), u => u.Dni == "12345678");
    }

    [PostgresFact]
    public async Task AltasParalelas_NumerosDistintos()
    {
        using var factory = new PostgresWebApplicationFactory(fixture.ConnectionString);
        var client = factory.CreateVerifiedClient();

        var responses = await Task.WhenAll(Enumerable.Range(0, 20).Select(i =>
            client.SendAsync(HttpMethod.Post, UserApi.Sync, Token($"sub-{i}", $"u{i}@spartan-gym.test"))));

        var (numbers, conflicts) = await ReadAsync(responses);
        Assert.Empty(conflicts);
        Assert.Equal(20, numbers.Distinct().Count());
        Assert.All(numbers, n => Assert.True(n > 0));
    }
}
