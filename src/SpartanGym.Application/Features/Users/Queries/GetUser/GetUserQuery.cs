using MediatR;
using SpartanGym.Domain.Exceptions;
using SpartanGym.Domain.Repositories;

namespace SpartanGym.Application.Features.Users.Queries.GetUser;

public record GetUserQuery(Guid Id) : IRequest<UserDetailResponse>;

public class GetUserQueryHandler : IRequestHandler<GetUserQuery, UserDetailResponse>
{
    private readonly IUserRepository _users;

    public GetUserQueryHandler(IUserRepository users)
    {
        _users = users;
    }

    public async Task<UserDetailResponse> Handle(GetUserQuery request, CancellationToken cancellationToken)
    {
        var user = await _users.GetByIdReadOnlyAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(UserErrors.UserNotFound);

        return UserDetailResponse.From(user);
    }
}
