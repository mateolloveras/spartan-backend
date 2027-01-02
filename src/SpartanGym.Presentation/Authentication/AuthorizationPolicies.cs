using Microsoft.AspNetCore.Authorization;
using SpartanGym.Application.Common.Security;

namespace SpartanGym.Presentation.Authentication;

public static class AuthorizationPolicies
{
    public const string Client = "Client";
    public const string Employee = "Employee";
    public const string Admin = "Admin";
    public const string Staff = "Staff";

    public static IServiceCollection AddAppAuthorization(this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            options.AddPolicy(Client, policy => policy.RequireRole(AppRoles.Client));
            options.AddPolicy(Employee, policy => policy.RequireRole(AppRoles.Employee));
            options.AddPolicy(Admin, policy => policy.RequireRole(AppRoles.Admin));
            options.AddPolicy(Staff, policy => policy.RequireRole(AppRoles.Employee, AppRoles.Admin));

            // Todo endpoint exige autenticación; las rutas inexistentes pasan para seguir dando 404
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAssertion(context =>
                    context.User.Identity?.IsAuthenticated == true
                    || context.Resource is HttpContext http && http.GetEndpoint() is null)
                .Build();
        });

        return services;
    }
}
