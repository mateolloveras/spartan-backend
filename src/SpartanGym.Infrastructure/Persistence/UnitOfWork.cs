using SpartanGym.Domain.Repositories;

namespace SpartanGym.Infrastructure.Persistence;

public sealed class UnitOfWork(SpartanGymDbContext context) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return context.SaveChangesAsync(cancellationToken);
    }
}
