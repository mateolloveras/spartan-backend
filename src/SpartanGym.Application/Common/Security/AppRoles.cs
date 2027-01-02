using SpartanGym.Domain.Enums;

namespace SpartanGym.Application.Common.Security;

public static class AppRoles
{
    public const string Client = "client";
    public const string Employee = "employee";
    public const string Admin = "admin";

    public static readonly IReadOnlyList<string> All = [Client, Employee, Admin];

    // Comparación ordinal: los roles propios de Keycloak se ignoran
    public static IReadOnlyList<UserRole> ToUserRoles(IEnumerable<string> tokenRoles) =>
        tokenRoles
            .Where(All.Contains)
            .Distinct()
            .Select(role => role switch
            {
                Admin => UserRole.Admin,
                Employee => UserRole.Employee,
                _ => UserRole.Client
            })
            .ToList();
}
