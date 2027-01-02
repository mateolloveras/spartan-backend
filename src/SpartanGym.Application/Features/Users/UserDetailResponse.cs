using SpartanGym.Domain.Entities;
using SpartanGym.Domain.Enums;

namespace SpartanGym.Application.Features.Users;

public record UserDetailResponse(
    Guid Id,
    int MemberNumber,
    string FirstName,
    string LastName,
    string Email,
    string? Dni,
    string? Phone,
    UserRole Role,
    UserStatus Status)
{
    public static UserDetailResponse From(UserEntity user) => new(
        user.Id,
        user.MemberNumber,
        user.FirstName,
        user.LastName,
        user.Email,
        user.Dni,
        user.Phone,
        user.Role,
        user.Status);
}
