using SpartanGym.Application.Common.Security;
using SpartanGym.Domain.Entities;
using SpartanGym.Domain.Enums;
using SpartanGym.Domain.Exceptions;

namespace SpartanGym.Tests.Domain;

public class UserEntityTests
{
    private static readonly DateTimeOffset Created = new(2026, 3, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Later = Created.AddDays(1);

    private static UserEntity Register(params UserRole[] roles) =>
        UserEntity.Register("sub-1", "ana@spartan-gym.test", "Ana", "Paz", roles, Created);

    private static void Sync(UserEntity user, params UserRole[] roles) =>
        user.SyncFromToken("ana@spartan-gym.test", "Ana", "Paz", roles, Later);

    // El estado inactivo todavía no tiene operación propia (T-014)
    private static void Deactivate(UserEntity user) =>
        typeof(UserEntity).GetProperty(nameof(UserEntity.Status))!.SetValue(user, UserStatus.Inactive);

    [Theory]
    [InlineData(new[] { "client" }, UserRole.Client)]
    [InlineData(new[] { "employee", "client" }, UserRole.Employee)]
    [InlineData(new[] { "client", "admin", "employee" }, UserRole.Admin)]
    [InlineData(new[] { "offline_access", "employee", "uma_authorization", "employee" }, UserRole.Employee)]
    public void Registrar_ConRoles_QuedaActivoConElPrioritario(string[] tokenRoles, UserRole expected)
    {
        var user = Register(AppRoles.ToUserRoles(tokenRoles).ToArray());

        Assert.Equal(expected, user.Role);
        Assert.Equal(UserStatus.Active, user.Status);
    }

    [Fact]
    public void Registrar_SinRolesDeLaApp_QuedaClientePendiente()
    {
        var user = Register(AppRoles.ToUserRoles(["offline_access", "ADMIN"]).ToArray());

        Assert.Equal(UserRole.Client, user.Role);
        Assert.Equal(UserStatus.PendingApproval, user.Status);
        Assert.Equal(Created, user.CreatedAt);
        Assert.Equal(Created, user.UpdatedAt);
        Assert.NotEqual(Guid.Empty, user.Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Registrar_SinCorreo_Lanza(string? email)
    {
        var ex = Assert.Throws<DomainException>(
            () => UserEntity.Register("sub-1", email, "Ana", "Paz", [UserRole.Client], Created));

        Assert.Equal("Tu cuenta no tiene un correo electrónico. Pedile al administrador que lo complete.", ex.Message);
    }

    [Fact]
    public void Registrar_NormalizaDatosYCompletaNombresVacios()
    {
        var user = UserEntity.Register("sub-1", "  Ana@Spartan-Gym.TEST ", null, "   ", [], Created);

        Assert.Equal("ana@spartan-gym.test", user.Email);
        Assert.Equal("", user.FirstName);
        Assert.Equal("", user.LastName);
    }

    [Fact]
    public void Sincronizar_SinCambios_NoTocaUpdatedAt()
    {
        var user = Register(UserRole.Client);

        user.SyncFromToken(" ANA@spartan-gym.test ", " Ana ", "Paz", [UserRole.Client], Later);

        Assert.Equal(Created, user.UpdatedAt);
    }

    [Fact]
    public void Sincronizar_DatosNuevos_ActualizaYMarcaUpdatedAt()
    {
        var user = Register(UserRole.Client);

        user.SyncFromToken("otra@spartan-gym.test", "Ana María", "Ruiz", [UserRole.Admin], Later);

        Assert.Equal("otra@spartan-gym.test", user.Email);
        Assert.Equal("Ana María", user.FirstName);
        Assert.Equal("Ruiz", user.LastName);
        Assert.Equal(UserRole.Admin, user.Role);
        Assert.Equal(UserStatus.Active, user.Status);
        Assert.Equal(Later, user.UpdatedAt);
        Assert.Equal(Created, user.CreatedAt);
    }

    [Fact]
    public void Sincronizar_ClaimsVacios_ConservaLosGuardados()
    {
        var user = Register(UserRole.Client);

        user.SyncFromToken(null, " ", "", [UserRole.Client], Later);

        Assert.Equal("ana@spartan-gym.test", user.Email);
        Assert.Equal("Ana", user.FirstName);
        Assert.Equal("Paz", user.LastName);
        Assert.Equal(Created, user.UpdatedAt);
    }

    [Fact]
    public void Sincronizar_SinRoles_ConservaRolYEstado()
    {
        var user = Register(UserRole.Employee);

        Sync(user);

        Assert.Equal(UserRole.Employee, user.Role);
        Assert.Equal(UserStatus.Active, user.Status);
        Assert.Equal(Created, user.UpdatedAt);
    }

    [Theory]
    [InlineData(UserRole.Client)]
    [InlineData(UserRole.Employee)]
    public void Sincronizar_PendienteConRol_SeActiva(UserRole role)
    {
        var user = Register();

        Sync(user, role);

        Assert.Equal(role, user.Role);
        Assert.Equal(UserStatus.Active, user.Status);
        Assert.Equal(Later, user.UpdatedAt);
    }

    [Fact]
    public void Sincronizar_PendienteSinRol_SiguePendienteYActualizaDatos()
    {
        var user = Register();

        user.SyncFromToken("otra@spartan-gym.test", "Eva", null, [], Later);

        Assert.Equal(UserStatus.PendingApproval, user.Status);
        Assert.Equal("otra@spartan-gym.test", user.Email);
        Assert.Equal("Eva", user.FirstName);
    }

    [Fact]
    public void Sincronizar_Inactivo_NoSeReactiva()
    {
        var user = Register(UserRole.Client);
        Deactivate(user);

        Sync(user, UserRole.Admin);

        Assert.Equal(UserStatus.Inactive, user.Status);
        Assert.Equal(UserRole.Admin, user.Role);
    }

    [Fact]
    public void EditarContacto_ReemplazaAmbosYSoloMarcaSiCambia()
    {
        var user = Register();

        user.UpdateOwnContactData(" 12345678 ", "11 2222-3333", Later);
        Assert.Equal("12345678", user.Dni);
        Assert.Equal("11 2222-3333", user.Phone);
        Assert.Equal(Later, user.UpdatedAt);

        user.UpdateOwnContactData("12345678", "11 2222-3333", Later.AddDays(1));
        Assert.Equal(Later, user.UpdatedAt);

        user.UpdateOwnContactData(null, "  ", Later.AddDays(2));
        Assert.Null(user.Dni);
        Assert.Null(user.Phone);
    }

    [Fact]
    public void EditarContacto_Inactivo_Lanza()
    {
        var user = Register(UserRole.Client);
        Deactivate(user);

        var ex = Assert.Throws<DomainException>(() => user.UpdateOwnContactData("12345678", null, Later));

        Assert.Equal("Tu cuenta está desactivada y no podés modificar tus datos.", ex.Message);
        Assert.Null(user.Dni);
    }
}
