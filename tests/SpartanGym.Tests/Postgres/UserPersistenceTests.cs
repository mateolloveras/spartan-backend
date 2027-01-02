using System.Net;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SpartanGym.Application.Features.Users;
using SpartanGym.Domain.Entities;
using SpartanGym.Domain.Enums;
using SpartanGym.Domain.Exceptions;
using SpartanGym.Infrastructure.Persistence;
using SpartanGym.Infrastructure.Persistence.Repositories;
using SpartanGym.Tests.Support;

namespace SpartanGym.Tests.Postgres;

[Collection(PostgresCollection.Name)]
public class UserPersistenceTests(PostgresFixture fixture) : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 3, 1, 12, 30, 15, TimeSpan.Zero);

    public Task InitializeAsync() => PostgresEnvironment.Enabled ? fixture.ResetAsync() : Task.CompletedTask;

    public Task DisposeAsync() => Task.CompletedTask;

    private static UserEntity NewUser(string key, string? dni = null, params UserRole[] roles)
    {
        var user = UserEntity.Register($"sub-{key}", $"{key}@spartan-gym.test", "Ana", "Paz", roles, Now);
        user.UpdateOwnContactData(dni, null, Now);
        return user;
    }

    private async Task SaveAsync(UserEntity user)
    {
        await using var context = fixture.CreateContext();
        await new UserRepository(context).AddAsync(user);
        await new UnitOfWork(context).SaveChangesAsync();
    }

    private async Task<T> ScalarAsync<T>(string sql)
    {
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return (T)(await command.ExecuteScalarAsync())!;
    }

    [PostgresFact]
    public async Task Migracion_SeAplicaSobreBaseVacia()
    {
        await using var context = fixture.CreateContext();

        var applied = await context.Database.GetAppliedMigrationsAsync();

        Assert.Collection(
            applied,
            migration => Assert.EndsWith("_InitialCreate", migration),
            migration => Assert.EndsWith("_AddUserListing", migration));
        Assert.Empty(await context.Database.GetPendingMigrationsAsync());
        Assert.StartsWith(PostgresFixture.DatabasePrefix, await ScalarAsync<string>("SELECT current_database()"));
    }

    [PostgresFact]
    public async Task ViolacionReal_KeycloakId_SeTraduce()
    {
        await SaveAsync(NewUser("a"));
        var duplicate = UserEntity.Register("sub-a", "b@spartan-gym.test", "Ana", "Paz", [], Now);

        var ex = await Assert.ThrowsAsync<DomainException>(() => SaveAsync(duplicate));

        Assert.Equal(UserErrors.ProfileAlreadyExists, ex.Message);
    }

    [PostgresFact]
    public async Task ViolacionReal_Correo_SeTraduce()
    {
        await SaveAsync(NewUser("a"));
        var duplicate = UserEntity.Register("sub-b", "A@spartan-gym.test", "Ana", "Paz", [], Now);

        var ex = await Assert.ThrowsAsync<DomainException>(() => SaveAsync(duplicate));

        Assert.Equal(UserErrors.EmailTaken, ex.Message);
    }

    [PostgresFact]
    public async Task ViolacionReal_Dni_SeTraduce()
    {
        await SaveAsync(NewUser("a", "12345678"));

        var ex = await Assert.ThrowsAsync<DomainException>(() => SaveAsync(NewUser("b", "12345678")));

        Assert.Equal(UserErrors.DniTaken, ex.Message);
    }

    [PostgresFact]
    public async Task IndiceDeNumeroDeSocio_RechazaRepetidos()
    {
        var user = NewUser("a");
        await SaveAsync(user);
        await using var context = fixture.CreateContext();

        // La columna es identity: solo se puede forzar un repetido saltándose la generación
        var ex = await Assert.ThrowsAsync<PostgresException>(() => context.Database.ExecuteSqlAsync($"""
            INSERT INTO users (id, keycloak_id, member_number, first_name, last_name, email, role, status, created_at, updated_at)
            OVERRIDING SYSTEM VALUE
            VALUES ({Guid.NewGuid()}, 'sub-x', {user.MemberNumber}, '', '', 'x@spartan-gym.test', 'client', 'active', now(), now())
            """));

        Assert.Equal("ux_users_member_number", ex.ConstraintName);
    }

    [PostgresFact]
    public async Task CorreoYDniPropios_NoCuentanComoOcupados()
    {
        var user = NewUser("a", "12345678");
        await SaveAsync(user);
        await using var context = fixture.CreateContext();
        var users = new UserRepository(context);

        Assert.False(await users.IsEmailTakenAsync(user.Email, "sub-a"));
        Assert.True(await users.IsEmailTakenAsync(user.Email, "sub-b"));
        Assert.False(await users.IsDniTakenAsync("12345678", user.Id));
        Assert.True(await users.IsDniTakenAsync("12345678", Guid.NewGuid()));
    }

    [PostgresFact]
    public async Task VariosSinDni_SonValidos()
    {
        await SaveAsync(NewUser("a"));
        await SaveAsync(NewUser("b"));

        Assert.Equal(2, await ScalarAsync<long>("SELECT count(*) FROM users WHERE dni IS NULL"));
    }

    [PostgresFact]
    public async Task IdaYVuelta_EnumsFechasYNulos()
    {
        var user = NewUser("a");
        await SaveAsync(user);

        Assert.Equal(
            "client/pending_approval",
            await ScalarAsync<string>("SELECT role || '/' || status FROM users"));

        await using var context = fixture.CreateContext();
        var stored = (await new UserRepository(context).GetByKeycloakIdReadOnlyAsync("sub-a"))!;

        Assert.Equal(user.Id, stored.Id);
        Assert.Equal(user.MemberNumber, stored.MemberNumber);
        Assert.True(stored.MemberNumber > 0);
        Assert.Equal(UserRole.Client, stored.Role);
        Assert.Equal(UserStatus.PendingApproval, stored.Status);
        Assert.Equal(Now, stored.CreatedAt);
        Assert.Equal(Now, stored.UpdatedAt);
        Assert.Null(stored.Dni);
        Assert.Null(stored.Phone);
    }

    [PostgresFact]
    public async Task SincronizacionRepetida_NoEscribeNiConsumeNumero()
    {
        using var factory = new PostgresWebApplicationFactory(fixture.ConnectionString);
        var client = factory.CreateVerifiedClient();
        var token = TestTokens.ForUser("sub-a", "a@spartan-gym.test", "Ana", "Paz", "client");
        const string snapshot = "SELECT xmin::text || '|' || updated_at::text FROM users WHERE keycloak_id = 'sub-a'";

        var first = await (await client.SendAsync(HttpMethod.Post, UserApi.Sync, token)).ReadJsonAsync();
        var before = await ScalarAsync<string>(snapshot);
        var repeated = await client.SendAsync(HttpMethod.Post, UserApi.Sync, token);

        Assert.Equal(HttpStatusCode.OK, repeated.StatusCode);
        Assert.Equal(first.GetRawText(), (await repeated.ReadJsonAsync()).GetRawText());
        Assert.Equal(before, await ScalarAsync<string>(snapshot));

        var next = await (await client.SendAsync(
            HttpMethod.Post, UserApi.Sync, TestTokens.ForUser("sub-b", "b@spartan-gym.test", "Eva", "Paz", "client")))
            .ReadJsonAsync();
        Assert.Equal(first.GetProperty("member_number").GetInt32() + 1, next.GetProperty("member_number").GetInt32());
    }
}
