using SpartanGym.Application.Features.Users;
using SpartanGym.Application.Features.Users.Commands.UpdateMyProfile;
using SpartanGym.Application.Features.Users.Queries.GetMyProfile;
using SpartanGym.Domain.Entities;
using SpartanGym.Domain.Enums;
using SpartanGym.Domain.Exceptions;
using SpartanGym.Tests.Support;

namespace SpartanGym.Tests.Application;

public class MyProfileHandlersTests
{
    private readonly FakeUserStore _store = new();
    private readonly FakeCurrentUser _current = new();
    private readonly FixedTimeProvider _time = new();

    private Task<UserProfileResponse> GetAsync() =>
        new GetMyProfileQueryHandler(_current, _store).Handle(new GetMyProfileQuery(), CancellationToken.None);

    private Task<UserProfileResponse> UpdateAsync(string? dni, string? phone) =>
        new UpdateMyProfileCommandHandler(_current, _store, _store, _time)
            .Handle(new UpdateMyProfileCommand(dni, phone), CancellationToken.None);

    private UserEntity Seed(string sub, string? dni = null)
    {
        var user = UserEntity.Register(sub, $"{sub}@spartan-gym.test", "Ana", "Paz", [UserRole.Client], _time.Now);
        user.UpdateOwnContactData(dni, null, _time.Now);
        return _store.Seed(user);
    }

    [Fact]
    public async Task SinSincronizar_404EnAmbas()
    {
        var get = await Assert.ThrowsAsync<NotFoundException>(GetAsync);
        var update = await Assert.ThrowsAsync<NotFoundException>(() => UpdateAsync("12345678", null));

        Assert.Equal(UserErrors.ProfileNotFound, get.Message);
        Assert.Equal(UserErrors.ProfileNotFound, update.Message);
        Assert.Equal(0, _store.SaveCount);
    }

    [Fact]
    public async Task Ver_NoGuardaNada()
    {
        Seed("sub-1", "12345678");
        _current.FirstName = "Otro";

        var result = await GetAsync();

        Assert.Equal("Ana", result.FirstName);
        Assert.Equal("12345678", result.Dni);
        Assert.Equal(0, _store.SaveCount);
    }

    [Fact]
    public async Task Editar_DniPropio_NoEsConflicto()
    {
        Seed("sub-1", "12345678");

        var result = await UpdateAsync("12345678", "123456");

        Assert.Equal("12345678", result.Dni);
        Assert.Equal("123456", result.Phone);
        Assert.Equal(1, _store.SaveCount);
    }

    [Fact]
    public async Task Editar_DniAjeno_409SinGuardar()
    {
        Seed("sub-1");
        Seed("otro", "12345678");

        var ex = await Assert.ThrowsAsync<DomainException>(() => UpdateAsync("12345678", null));

        Assert.Equal(UserErrors.DniTaken, ex.Message);
        Assert.Equal(0, _store.SaveCount);
    }

    [Fact]
    public async Task Editar_Inactivo_NoRevelaSiElDniExiste()
    {
        var user = Seed("sub-1");
        Seed("otro", "12345678");
        typeof(UserEntity).GetProperty(nameof(UserEntity.Status))!.SetValue(user, UserStatus.Inactive);

        var ex = await Assert.ThrowsAsync<DomainException>(() => UpdateAsync("12345678", null));

        Assert.Equal("Tu cuenta está desactivada y no podés modificar tus datos.", ex.Message);
        Assert.Equal(0, _store.SaveCount);
    }
}
