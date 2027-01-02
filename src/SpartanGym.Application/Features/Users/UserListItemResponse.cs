using SpartanGym.Domain.Entities;
using SpartanGym.Domain.Enums;

namespace SpartanGym.Application.Features.Users;

// Lleva id por pedido del ticket: el admin actúa sobre cada usuario
public record UserListItemResponse(
    Guid Id,
    int MemberNumber,
    string FirstName,
    string LastName,
    string Email,
    UserRole Role,
    UserStatus Status)
{
    public static UserListItemResponse From(UserEntity user) => new(
        user.Id,
        user.MemberNumber,
        user.FirstName,
        user.LastName,
        user.Email,
        user.Role,
        user.Status);
}
