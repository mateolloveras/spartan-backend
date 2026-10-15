using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SpartanGym.Infrastructure.Persistence;

namespace SpartanGym.Tests.Support;

public class ProbeEntity
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}

public class ProbeEntityConfiguration : IEntityTypeConfiguration<ProbeEntity>
{
    public void Configure(EntityTypeBuilder<ProbeEntity> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.FullName).HasMaxLength(100).IsRequired();
    }
}

public class ProbeDbContext : SpartanGymDbContext
{
    public const string DummyConnectionString = "Host=localhost;Database=test";

    public ProbeDbContext(DbContextOptions<ProbeDbContext> options) : base(options)
    {
    }

    protected override Assembly ConfigurationsAssembly => typeof(ProbeEntity).Assembly;

    public static ProbeDbContext Create()
    {
        var builder = new DbContextOptionsBuilder<ProbeDbContext>();
        SpartanGymDbContextOptions.Configure(builder, DummyConnectionString);
        return new ProbeDbContext(builder.Options);
    }
}
