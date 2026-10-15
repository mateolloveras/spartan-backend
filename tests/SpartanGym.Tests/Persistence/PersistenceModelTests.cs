using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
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

    [Fact]
    public void ContextoReal_NoTieneEntidades()
    {
        var builder = new DbContextOptionsBuilder<SpartanGymDbContext>();
        SpartanGymDbContextOptions.Configure(builder, ProbeDbContext.DummyConnectionString);
        using var context = new SpartanGymDbContext(builder.Options);

        Assert.Empty(context.GetService<IDesignTimeModel>().Model.GetEntityTypes());
    }
}
