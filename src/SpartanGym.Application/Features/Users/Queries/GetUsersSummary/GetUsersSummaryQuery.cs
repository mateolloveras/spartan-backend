using MediatR;
using SpartanGym.Domain.Enums;
using SpartanGym.Domain.Repositories;

namespace SpartanGym.Application.Features.Users.Queries.GetUsersSummary;

public record GetUsersSummaryQuery : IRequest<UsersSummaryResponse>;

public record UsersSummaryResponse(int PendingApprovalCount);

public class GetUsersSummaryQueryHandler : IRequestHandler<GetUsersSummaryQuery, UsersSummaryResponse>
{
    private readonly IUserRepository _users;

    public GetUsersSummaryQueryHandler(IUserRepository users)
    {
        _users = users;
    }

    public async Task<UsersSummaryResponse> Handle(GetUsersSummaryQuery request, CancellationToken cancellationToken)
    {
        var pending = await _users.CountByStatusAsync(UserStatus.PendingApproval, cancellationToken);

        return new UsersSummaryResponse(pending);
    }
}
