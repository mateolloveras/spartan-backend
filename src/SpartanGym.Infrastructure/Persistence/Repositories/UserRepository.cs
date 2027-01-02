using Microsoft.EntityFrameworkCore;
using SpartanGym.Domain.Common;
using SpartanGym.Domain.Entities;
using SpartanGym.Domain.Enums;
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

    public Task<(IReadOnlyList<UserEntity> Items, int TotalCount)> SearchAsync(
        UserSearchCriteria criteria, PageRequest page, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Set<UserEntity>().AsNoTracking();

        if (criteria.Role is { } role)
            query = query.Where(u => u.Role == role);

        if (criteria.Status is { } status)
            query = query.Where(u => u.Status == status);

        foreach (var term in criteria.Terms)
        {
            // Variables capturadas: viajan como parámetros SQL y no quedan en el log de comandos
            var text = term.Text;
            var number = term.MemberNumber;

            // Contains y no LIKE: %, _ y \ se buscan literales, incluso los que genere unaccent.
            // Una palabra de tildes sueltas queda vacía tras unaccent: no debe coincidir con todos
            query = query.Where(u =>
                (EF.Functions.Unaccent(text) != ""
                    && (EF.Functions.Unaccent(u.FirstName).ToLower().Contains(EF.Functions.Unaccent(text).ToLower())
                        || EF.Functions.Unaccent(u.LastName).ToLower().Contains(EF.Functions.Unaccent(text).ToLower())
                        || EF.Functions.Unaccent(u.Email).ToLower().Contains(EF.Functions.Unaccent(text).ToLower())))
                || u.MemberNumber == number);
        }

        return query.ToPageAsync(
            users => users
                .OrderBy(u => EF.Functions.Unaccent(u.LastName).ToLower())
                .ThenBy(u => EF.Functions.Unaccent(u.FirstName).ToLower())
                .ThenBy(u => u.MemberNumber),
            page,
            cancellationToken);
    }

    public Task<UserEntity?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _dbContext.Set<UserEntity>()
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
    }

    public Task<int> CountByStatusAsync(UserStatus status, CancellationToken cancellationToken = default)
    {
        return _dbContext.Set<UserEntity>()
            .CountAsync(u => u.Status == status, cancellationToken);
    }
}
