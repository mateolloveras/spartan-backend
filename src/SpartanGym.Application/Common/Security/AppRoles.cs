namespace SpartanGym.Application.Common.Security;

public static class AppRoles
{
    public const string Client = "client";
    public const string Employee = "employee";
    public const string Admin = "admin";

    public static readonly IReadOnlyList<string> All = [Client, Employee, Admin];
}
