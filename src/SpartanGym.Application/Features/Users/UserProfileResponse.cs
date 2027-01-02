using SpartanGym.Domain.Entities;
using SpartanGym.Domain.Enums;

namespace SpartanGym.Application.Features.Users;

public record UserProfileResponse(
    int MemberNumber,
    string FirstName,
    string LastName,
    string Email,
    string? Dni,
    string? Phone,
    UserRole Role,
    UserStatus Status)
{
    public static UserProfileResponse From(UserEntity user) => new(
        user.MemberNumber,
        user.FirstName,
        user.LastName,
        user.Email,
        user.Dni,
        user.Phone,
        user.Role,
        user.Status);
}
