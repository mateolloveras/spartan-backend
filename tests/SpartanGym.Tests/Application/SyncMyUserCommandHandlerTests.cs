using SpartanGym.Application.Features.Users;
using SpartanGym.Application.Features.Users.Commands.SyncMyUser;
using SpartanGym.Domain.Entities;
using SpartanGym.Domain.Enums;
using SpartanGym.Domain.Exceptions;
using SpartanGym.Tests.Support;

namespace SpartanGym.Tests.Application;

public class SyncMyUserCommandHandlerTests
{
    private readonly FakeUserStore _store = new();
    private readonly FakeCurrentUser _current = new();
    private readonly FixedTimeProvider _time = new();

    private Task<UserProfileResponse> SyncAsync() =>
        new SyncMyUserCommandHandler(_current, _store, _store, _time)
            .Handle(new SyncMyUserCommand(), CancellationToken.None);

    private UserEntity Seed(string sub, string email, params UserRole[] roles) =>
        _store.Seed(UserEntity.Register(sub, email, "Ana", "Paz", roles, FixedTimeProvider.Start.AddDays(-1)));

    [Theory]
    [InlineData(new[] { UserRole.Client }, UserRole.Client, UserStatus.Active)]
    [InlineData(new[] { UserRole.Client, UserRole.Admin }, UserRole.Admin, UserStatus.Active)]
    [InlineData(new UserRole[0], UserRole.Client, UserStatus.PendingApproval)]
    public async Task Alta_SegunRoles(UserRole[] roles, UserRole role, UserStatus status)
    {
        _current.Roles = roles;

        var result = await SyncAsync();

        Assert.Equal(new UserProfileResponse(1, "Ana", "Paz", "ana@spartan-gym.test", null, null, role, status), result);
        Assert.Equal(1, _store.SaveCount);
        Assert.Single(_store.Users);
    }

    [Fact]
    public async Task Alta_SinCorreo_NoCreaNada()
    {
        _current.Email = " ";

        await Assert.ThrowsAsync<DomainException>(SyncAsync);

        Assert.Empty(_store.Users);
        Assert.Equal(0, _store.SaveCount);
    }

    [Fact]
    public async Task Alta_CorreoDeOtroUsuario_NoCreaNiModifica()
    {
        var other = Seed("otro", "ana@spartan-gym.test", UserRole.Admin);
        _current.Email = "ANA@Spartan-Gym.test";

        var ex = await Assert.ThrowsAsync<DomainException>(SyncAsync);

        Assert.Equal(UserErrors.EmailTaken, ex.Message);
        Assert.Same(other, Assert.Single(_store.Users));
        Assert.Equal(UserRole.Admin, other.Role);
        Assert.Equal(0, _store.SaveCount);
    }

    [Fact]
    public async Task Alta_SinNombres_CreaConVacio()
    {
        _current.FirstName = null;
        _current.LastName = null;

        var result = await SyncAsync();

        Assert.Equal("", result.FirstName);
        Assert.Equal("", result.LastName);
    }

    [Fact]
    public async Task Existente_SinCambios_MismaFicha()
    {
        var first = await SyncAsync();
        _time.Now = _time.Now.AddHours(1);

        var second = await SyncAsync();

        Assert.Equal(first, second);
        Assert.Equal(FixedTimeProvider.Start, _store.Users[0].UpdatedAt);
    }

    [Fact]
    public async Task Existente_CambiaNombreCorreoYRol()
    {
        Seed("sub-1", "vieja@spartan-gym.test", UserRole.Client);
        _current.FirstName = "Eva";
        _current.Roles = [UserRole.Employee];

        var result = await SyncAsync();

        Assert.Equal("Eva", result.FirstName);
        Assert.Equal("ana@spartan-gym.test", result.Email);
        Assert.Equal(UserRole.Employee, result.Role);
        Assert.Equal(1, _store.SaveCount);
    }

    [Fact]
    public async Task Existente_CorreoAjeno_NoActualizaNada()
    {
        var user = Seed("sub-1", "vieja@spartan-gym.test", UserRole.Client);
        Seed("otro", "ana@spartan-gym.test", UserRole.Client);
        _current.FirstName = "Eva";
        _current.Roles = [UserRole.Admin];

        var ex = await Assert.ThrowsAsync<DomainException>(SyncAsync);

        Assert.Equal(UserErrors.EmailTaken, ex.Message);
        Assert.Equal("Ana", user.FirstName);
        Assert.Equal(UserRole.Client, user.Role);
        Assert.Equal("vieja@spartan-gym.test", user.Email);
        Assert.Equal(0, _store.SaveCount);
    }

    [Fact]
    public async Task Existente_ClaimsAusentesYSinRol_ConservaTodo()
    {
        Seed("sub-1", "ana@spartan-gym.test", UserRole.Employee);
        _current.Email = null;
        _current.FirstName = null;
        _current.LastName = null;
        _current.Roles = [];

        var result = await SyncAsync();

        Assert.Equal("ana@spartan-gym.test", result.Email);
        Assert.Equal("Ana", result.FirstName);
        Assert.Equal("Paz", result.LastName);
        Assert.Equal(UserRole.Employee, result.Role);
        Assert.Equal(UserStatus.Active, result.Status);
    }

    [Fact]
    public async Task Pendiente_ConRol_SeActiva_YSinRolSigueIgual()
    {
        Seed("sub-1", "ana@spartan-gym.test");
        _current.Roles = [];
        Assert.Equal(UserStatus.PendingApproval, (await SyncAsync()).Status);

        _current.Roles = [UserRole.Client];
        Assert.Equal(UserStatus.Active, (await SyncAsync()).Status);
    }

    [Fact]
    public async Task Inactivo_ActualizaDatosSinReactivar()
    {
        var user = Seed("sub-1", "ana@spartan-gym.test", UserRole.Client);
        typeof(UserEntity).GetProperty(nameof(UserEntity.Status))!.SetValue(user, UserStatus.Inactive);
        _current.FirstName = "Eva";
        _current.Roles = [UserRole.Admin];

        var result = await SyncAsync();

        Assert.Equal(UserStatus.Inactive, result.Status);
        Assert.Equal("Eva", result.FirstName);
        Assert.Equal(UserRole.Admin, result.Role);
    }

    [Fact]
    public async Task Carrera_MismoSub_DevuelveLaFilaGanadoraSinVolverAGuardar()
    {
        _store.BeforeSave = store =>
        {
            Seed("sub-1", "ana@spartan-gym.test", UserRole.Client);
            throw new DomainException(UserErrors.ProfileAlreadyExists);
        };

        var result = await SyncAsync();

        Assert.Equal(1, result.MemberNumber);
        Assert.Equal(1, _store.SaveCount);
    }

    [Fact]
    public async Task Carrera_OtroSubConElMismoCorreo_PropagaElError()
    {
        _store.BeforeSave = _ => throw new DomainException(UserErrors.EmailTaken);

        var ex = await Assert.ThrowsAsync<DomainException>(SyncAsync);

        Assert.Equal(UserErrors.EmailTaken, ex.Message);
        Assert.Equal(1, _store.SaveCount);
    }
}
