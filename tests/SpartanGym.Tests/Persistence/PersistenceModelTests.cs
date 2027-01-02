using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using SpartanGym.Domain.Entities;
using SpartanGym.Infrastructure.Persistence;
using SpartanGym.Tests.Support;

namespace SpartanGym.Tests.Persistence;

public class PersistenceModelTests
{
    private static IEntityType ProbeType()
    {
        using var context = ProbeDbContext.Create();
        return context.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(ProbeEntity))!;
    }

    [Fact]
    public void ConvencionSnakeCase_AplicaATablaYColumnas()
    {
        var type = ProbeType();
        var table = StoreObjectIdentifier.Table(type.GetTableName()!, type.GetSchema());

        Assert.Equal("probe_entity", type.GetTableName());
        Assert.Equal("id", type.FindProperty(nameof(ProbeEntity.Id))!.GetColumnName(table));
        Assert.Equal("full_name", type.FindProperty(nameof(ProbeEntity.FullName))!.GetColumnName(table));
        Assert.Equal("created_at", type.FindProperty(nameof(ProbeEntity.CreatedAt))!.GetColumnName(table));
    }

    [Fact]
    public void ConfiguracionesDelAssembly_SeDescubren()
    {
        var property = ProbeType().FindProperty(nameof(ProbeEntity.FullName))!;

        Assert.Equal(100, property.GetMaxLength());
        Assert.False(property.IsNullable);
    }

    private static SpartanGymDbContext RealContext()
    {
        var builder = new DbContextOptionsBuilder<SpartanGymDbContext>();
        SpartanGymDbContextOptions.Configure(builder, ProbeDbContext.DummyConnectionString);
        return new SpartanGymDbContext(builder.Options);
    }

    private static IEntityType UserType(SpartanGymDbContext context) =>
        context.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(UserEntity))!;

    [Fact]
    public void ContextoReal_SoloTieneUsuarios()
    {
        using var context = RealContext();

        var type = Assert.Single(context.GetService<IDesignTimeModel>().Model.GetEntityTypes());
        Assert.Equal(typeof(UserEntity), type.ClrType);
        Assert.Equal("users", type.GetTableName());
        Assert.Equal("pk_users", type.FindPrimaryKey()!.GetName());
    }

    [Theory]
    [InlineData(nameof(UserEntity.Id), "id", "uuid", false)]
    [InlineData(nameof(UserEntity.KeycloakId), "keycloak_id", "character varying(255)", false)]
    [InlineData(nameof(UserEntity.MemberNumber), "member_number", "integer", false)]
    [InlineData(nameof(UserEntity.FirstName), "first_name", "character varying(255)", false)]
    [InlineData(nameof(UserEntity.LastName), "last_name", "character varying(255)", false)]
    [InlineData(nameof(UserEntity.Email), "email", "character varying(255)", false)]
    [InlineData(nameof(UserEntity.Dni), "dni", "character varying(8)", true)]
    [InlineData(nameof(UserEntity.Phone), "phone", "character varying(30)", true)]
    [InlineData(nameof(UserEntity.Role), "role", "character varying(20)", false)]
    [InlineData(nameof(UserEntity.Status), "status", "character varying(20)", false)]
    [InlineData(nameof(UserEntity.CreatedAt), "created_at", "timestamp with time zone", false)]
    [InlineData(nameof(UserEntity.UpdatedAt), "updated_at", "timestamp with time zone", false)]
    public void Usuario_Columnas(string propertyName, string column, string columnType, bool nullable)
    {
        using var context = RealContext();
        var property = UserType(context).FindProperty(propertyName)!;

        Assert.Equal(column, property.GetColumnName(StoreObjectIdentifier.Table("users", null)));
        Assert.Equal(columnType, property.GetColumnType());
        Assert.Equal(nullable, property.IsNullable);
    }

    [Fact]
    public void Usuario_NumeroDeSocioEsIdentity()
    {
        using var context = RealContext();

        Assert.Equal(
            NpgsqlValueGenerationStrategy.IdentityAlwaysColumn,
            UserType(context).FindProperty(nameof(UserEntity.MemberNumber))!.GetValueGenerationStrategy());
    }

    [Fact]
    public void Usuario_IndicesUnicos()
    {
        using var context = RealContext();

        var indexes = UserType(context).GetIndexes()
            .Where(i => i.IsUnique)
            .Select(i => (Name: i.GetDatabaseName(), Column: i.Properties.Single().Name, i.IsUnique, Filter: i.GetFilter()))
            .OrderBy(i => i.Name, StringComparer.Ordinal)
            .ToList();

        Assert.Equal(
            [
                ("ux_users_dni", nameof(UserEntity.Dni), true, null),
                ("ux_users_email", nameof(UserEntity.Email), true, null),
                ("ux_users_keycloak_id", nameof(UserEntity.KeycloakId), true, null),
                ("ux_users_member_number", nameof(UserEntity.MemberNumber), true, (string?)null)
            ],
            indexes!);
    }

    [Fact]
    public void Usuario_IndicePorEstadoYRol()
    {
        using var context = RealContext();

        var index = Assert.Single(UserType(context).GetIndexes(), i => !i.IsUnique);

        Assert.Equal("ix_users_status_role", index.GetDatabaseName());
        Assert.Equal([nameof(UserEntity.Status), nameof(UserEntity.Role)], index.Properties.Select(p => p.Name));
    }

    [Fact]
    public void Modelo_DeclaraLaExtensionUnaccent()
    {
        using var context = RealContext();

        var extensions = context.GetService<IDesignTimeModel>().Model.GetPostgresExtensions();

        Assert.Equal("unaccent", Assert.Single(extensions).Name);
    }

    [Fact]
    public void Migraciones_SinCambiosDeModeloPendientes()
    {
        using var context = RealContext();

        Assert.False(context.Database.HasPendingModelChanges());
    }
}
