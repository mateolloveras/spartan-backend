using SpartanGym.Application.Abstractions;
using SpartanGym.Domain.Enums;

namespace SpartanGym.Tests.Support;

public sealed class FakeCurrentUser : ICurrentUser
{
    public string Subject { get; set; } = "sub-1";
    public string? Email { get; set; } = "ana@spartan-gym.test";
    public string? FirstName { get; set; } = "Ana";
    public string? LastName { get; set; } = "Paz";
    public IReadOnlyCollection<UserRole> Roles { get; set; } = [UserRole.Client];
}
