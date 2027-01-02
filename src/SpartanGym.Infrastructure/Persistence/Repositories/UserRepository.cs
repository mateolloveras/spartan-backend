using Microsoft.EntityFrameworkCore;
using SpartanGym.Domain.Entities;
using SpartanGym.Domain.Repositories;

namespace SpartanGym.Infrastructure.Persistence.Repositories;

public class UserRepository : IUserRepository
{
    private readonly SpartanGymDbContext _dbContext;

    public UserRepository(SpartanGymDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<UserEntity?> GetByKeycloakIdAsync(string keycloakId, CancellationToken cancellationToken = default)
    {
        return _dbContext.Set<UserEntity>()
            .FirstOrDefaultAsync(u => u.KeycloakId == keycloakId, cancellationToken);
    }

    public Task<UserEntity?> GetByKeycloakIdReadOnlyAsync(string keycloakId, CancellationToken cancellationToken = default)
    {
        return _dbContext.Set<UserEntity>()
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.KeycloakId == keycloakId, cancellationToken);
    }

    public Task<bool> IsEmailTakenAsync(string email, string exceptKeycloakId, CancellationToken cancellationToken = default)
    {
        return _dbContext.Set<UserEntity>()
            .AnyAsync(u => u.Email == email && u.KeycloakId != exceptKeycloakId, cancellationToken);
    }

    public Task<bool> IsDniTakenAsync(string dni, Guid exceptUserId, CancellationToken cancellationToken = default)
    {
        return _dbContext.Set<UserEntity>()
            .AnyAsync(u => u.Dni == dni && u.Id != exceptUserId, cancellationToken);
    }

    public async Task AddAsync(UserEntity user, CancellationToken cancellationToken = default)
    {
        await _dbContext.Set<UserEntity>().AddAsync(user, cancellationToken);
    }
}
