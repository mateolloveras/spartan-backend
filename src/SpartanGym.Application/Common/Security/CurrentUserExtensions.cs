using SpartanGym.Application.Abstractions;
using SpartanGym.Application.Features.Users;
using SpartanGym.Domain.Entities;
using SpartanGym.Domain.Exceptions;
using SpartanGym.Domain.Repositories;

namespace SpartanGym.Application.Common.Security;

public static class CurrentUserExtensions
{
    // Devuelve el usuario solicitante con seguimiento, para que los módulos puedan modificarlo
    public static async Task<UserEntity> GetCurrentAsync(
        this IUserRepository users, ICurrentUser currentUser, CancellationToken cancellationToken)
    {
        return await users.GetByKeycloakIdAsync(currentUser.Subject, cancellationToken)
            ?? throw new NotFoundException(UserErrors.ProfileNotFound);
    }
}
