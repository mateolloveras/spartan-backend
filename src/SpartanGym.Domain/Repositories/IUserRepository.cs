using SpartanGym.Domain.Entities;

namespace SpartanGym.Domain.Repositories;

public interface IUserRepository
{
    Task<UserEntity?> GetByKeycloakIdAsync(string keycloakId, CancellationToken cancellationToken = default);

    Task<UserEntity?> GetByKeycloakIdReadOnlyAsync(string keycloakId, CancellationToken cancellationToken = default);

    // Excluye por keycloak_id y no por id: otra sincronización del mismo sub puede haber insertado la fila
    Task<bool> IsEmailTakenAsync(string email, string exceptKeycloakId, CancellationToken cancellationToken = default);

    Task<bool> IsDniTakenAsync(string dni, Guid exceptUserId, CancellationToken cancellationToken = default);

    Task AddAsync(UserEntity user, CancellationToken cancellationToken = default);
}
