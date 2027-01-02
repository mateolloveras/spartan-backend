using SpartanGym.Domain.Enums;

namespace SpartanGym.Application.Abstractions;

public interface ICurrentUser
{
    // Lanza UnauthorizedException si el token no trae sub
    string Subject { get; }

    string? Email { get; }

    string? FirstName { get; }

    string? LastName { get; }

    IReadOnlyCollection<UserRole> Roles { get; }
}
