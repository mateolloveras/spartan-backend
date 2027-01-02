using MediatR;
using SpartanGym.Application.Abstractions;
using SpartanGym.Application.Common.Security;
using SpartanGym.Domain.Common;
using SpartanGym.Domain.Exceptions;
using SpartanGym.Domain.Repositories;

namespace SpartanGym.Application.Features.Users.Commands.UpdateMyProfile;

public record UpdateMyProfileCommand(string? Dni, string? Phone) : IRequest<UserProfileResponse>
{
    // Recortados al construir, para que validator y handler vean el mismo valor
    public string? Dni { get; } = Dni.TrimToNull();
    public string? Phone { get; } = Phone.TrimToNull();
}

public class UpdateMyProfileCommandHandler : IRequestHandler<UpdateMyProfileCommand, UserProfileResponse>
{
    private readonly ICurrentUser _currentUser;
    private readonly IUserRepository _users;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public UpdateMyProfileCommandHandler(
        ICurrentUser currentUser, IUserRepository users, IUnitOfWork unitOfWork, TimeProvider timeProvider)
    {
        _currentUser = currentUser;
        _users = users;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task<UserProfileResponse> Handle(UpdateMyProfileCommand request, CancellationToken cancellationToken)
    {
        var user = await _users.GetCurrentAsync(_currentUser, cancellationToken);

        // Primero la entidad: un usuario inactivo no debe enterarse de si un DNI existe
        user.UpdateOwnContactData(request.Dni, request.Phone, _timeProvider.GetUtcNow());

        if (user.Dni is not null && await _users.IsDniTakenAsync(user.Dni, user.Id, cancellationToken))
            throw new DomainException(UserErrors.DniTaken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return UserProfileResponse.From(user);
    }
}
