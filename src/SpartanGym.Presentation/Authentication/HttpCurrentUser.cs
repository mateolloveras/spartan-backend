using System.Security.Claims;
using SpartanGym.Application.Abstractions;
using SpartanGym.Application.Common.Security;
using SpartanGym.Domain.Enums;
using SpartanGym.Domain.Exceptions;

namespace SpartanGym.Presentation.Authentication;

// Los nombres de claim son los del token: MapInboundClaims está desactivado
public sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public string Subject
    {
        get
        {
            var subject = Find("sub");

            return string.IsNullOrWhiteSpace(subject)
                ? throw new UnauthorizedException("El token no identifica a un usuario.")
                : subject;
        }
    }

    public string? Email => Find("email");

    public string? FirstName => Find("given_name");

    public string? LastName => Find("family_name");

    public IReadOnlyCollection<UserRole> Roles =>
        AppRoles.ToUserRoles(accessor.HttpContext?.User.FindAll(ClaimTypes.Role).Select(c => c.Value) ?? []);

    private string? Find(string claimType) => accessor.HttpContext?.User.FindFirst(claimType)?.Value;
}
