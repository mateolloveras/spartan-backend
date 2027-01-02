using MediatR;
using SpartanGym.Application.Abstractions;
using SpartanGym.Domain.Exceptions;
using SpartanGym.Domain.Repositories;

namespace SpartanGym.Application.Features.Users.Queries.GetMyProfile;

public record GetMyProfileQuery : IRequest<UserProfileResponse>;

public class GetMyProfileQueryHandler : IRequestHandler<GetMyProfileQuery, UserProfileResponse>
{
    private readonly ICurrentUser _currentUser;
    private readonly IUserRepository _users;

    public GetMyProfileQueryHandler(ICurrentUser currentUser, IUserRepository users)
    {
        _currentUser = currentUser;
        _users = users;
    }

    public async Task<UserProfileResponse> Handle(GetMyProfileQuery request, CancellationToken cancellationToken)
    {
        var user = await _users.GetByKeycloakIdReadOnlyAsync(_currentUser.Subject, cancellationToken)
            ?? throw new NotFoundException(UserErrors.ProfileNotFound);

        return UserProfileResponse.From(user);
    }
}
