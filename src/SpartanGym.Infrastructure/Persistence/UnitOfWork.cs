using Microsoft.EntityFrameworkCore;
using Npgsql;
using SpartanGym.Domain.Exceptions;
using SpartanGym.Domain.Repositories;

namespace SpartanGym.Infrastructure.Persistence;

public sealed class UnitOfWork(SpartanGymDbContext context) : IUnitOfWork
{
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } postgres
            && UniqueConstraintMessages.Find(postgres.ConstraintName) is { } message)
        {
            throw new DomainException(message, ex);
        }
    }
}
