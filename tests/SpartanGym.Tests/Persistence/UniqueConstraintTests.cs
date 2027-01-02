using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Npgsql;
using SpartanGym.Domain.Exceptions;
using SpartanGym.Infrastructure.Persistence;
using SpartanGym.Infrastructure.Persistence.Configurations;
using SpartanGym.Tests.Support;

namespace SpartanGym.Tests.Persistence;

public class UniqueConstraintTests
{
    private sealed class ThrowingDbContext(DbContextOptions<ThrowingDbContext> options, Exception exception)
        : SpartanGymDbContext(options)
    {
        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            Task.FromException<int>(exception);
    }

    private static async Task<Exception> SaveAsync(Exception thrown)
    {
        var builder = new DbContextOptionsBuilder<ThrowingDbContext>();
        SpartanGymDbContextOptions.Configure(builder, ProbeDbContext.DummyConnectionString);
        await using var context = new ThrowingDbContext(builder.Options, thrown);

        return (await Record.ExceptionAsync(() => new UnitOfWork(context).SaveChangesAsync()))!;
    }

    private static DbUpdateException Violation(string sqlState, string? constraintName) =>
        new("fallo", new PostgresException("duplicado", "ERROR", "ERROR", sqlState, constraintName: constraintName));

    [Fact]
    public void TodoIndiceUnico_TieneMensaje_SalvoElNumeroDeSocio()
    {
        var builder = new DbContextOptionsBuilder<SpartanGymDbContext>();
        SpartanGymDbContextOptions.Configure(builder, ProbeDbContext.DummyConnectionString);
        using var context = new SpartanGymDbContext(builder.Options);

        var indexes = context.GetService<IDesignTimeModel>().Model.GetEntityTypes()
            .SelectMany(t => t.GetIndexes())
            .Where(i => i.IsUnique)
            .Select(i => i.GetDatabaseName()!)
            .ToList();

        Assert.NotEmpty(indexes);
        foreach (var index in indexes.Where(i => i != UserEntityConfiguration.MemberNumberIndex))
            Assert.NotNull(UniqueConstraintMessages.Find(index));
        Assert.Null(UniqueConstraintMessages.Find(UserEntityConfiguration.MemberNumberIndex));
    }

    [Theory]
    [InlineData("ux_users_keycloak_id")]
    [InlineData("ux_users_email")]
    [InlineData("ux_users_dni")]
    public async Task UnitOfWork_TraduceIndiceConocido(string index)
    {
        var thrown = Violation(PostgresErrorCodes.UniqueViolation, index);

        var result = Assert.IsType<DomainException>(await SaveAsync(thrown));

        Assert.Equal(UniqueConstraintMessages.Find(index), result.Message);
        Assert.Same(thrown, result.InnerException);
    }

    [Theory]
    [InlineData(PostgresErrorCodes.UniqueViolation, "ux_users_member_number")]
    [InlineData(PostgresErrorCodes.UniqueViolation, "otro_indice")]
    [InlineData(PostgresErrorCodes.UniqueViolation, null)]
    [InlineData(PostgresErrorCodes.ForeignKeyViolation, "ux_users_email")]
    public async Task UnitOfWork_DejaPasarElResto(string sqlState, string? constraintName)
    {
        var thrown = Violation(sqlState, constraintName);

        Assert.Same(thrown, await SaveAsync(thrown));
    }

    [Fact]
    public async Task UnitOfWork_DejaPasarOtrasExcepciones()
    {
        var thrown = new DbUpdateException("fallo", new InvalidOperationException());

        Assert.Same(thrown, await SaveAsync(thrown));
    }
}
