using SpartanGym.Domain.Common;
using SpartanGym.Domain.Entities;
using SpartanGym.Domain.Enums;

namespace SpartanGym.Domain.Repositories;

public interface IUserRepository
{
    Task<UserEntity?> GetByKeycloakIdAsync(string keycloakId, CancellationToken cancellationToken = default);

    Task<UserEntity?> GetByKeycloakIdReadOnlyAsync(string keycloakId, CancellationToken cancellationToken = default);

    // Excluye por keycloak_id y no por id: otra sincronización del mismo sub puede haber insertado la fila
    Task<bool> IsEmailTakenAsync(string email, string exceptKeycloakId, CancellationToken cancellationToken = default);

    Task<bool> IsDniTakenAsync(string dni, Guid exceptUserId, CancellationToken cancellationToken = default);

    Task AddAsync(UserEntity user, CancellationToken cancellationToken = default);

    // Sin seguimiento. Orden: apellido, nombre y número de socio, sin mayúsculas ni acentos
    Task<(IReadOnlyList<UserEntity> Items, int TotalCount)> SearchAsync(
        UserSearchCriteria criteria, PageRequest page, CancellationToken cancellationToken = default);

    Task<UserEntity?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default);

    Task<int> CountByStatusAsync(UserStatus status, CancellationToken cancellationToken = default);
}
