using MediatR;
using SpartanGym.Application.Common.Security;

namespace SpartanGym.Application.Features.Auth.Queries.WhoAmI;

public record WhoAmIQuery(IReadOnlyList<string> TokenRoles) : IRequest<WhoAmIResponse>;

public record WhoAmIResponse(IReadOnlyList<string> Roles);

public class WhoAmIQueryHandler : IRequestHandler<WhoAmIQuery, WhoAmIResponse>
{
    public Task<WhoAmIResponse> Handle(WhoAmIQuery request, CancellationToken cancellationToken)
    {
        // Se parte de la lista de la app: sin duplicados y en orden fijo
        var roles = AppRoles.All
            .Where(role => request.TokenRoles.Contains(role, StringComparer.Ordinal))
            .ToList();

        return Task.FromResult(new WhoAmIResponse(roles));
    }
}
