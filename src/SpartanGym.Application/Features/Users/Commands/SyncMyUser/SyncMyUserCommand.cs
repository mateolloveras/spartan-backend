using MediatR;
using SpartanGym.Application.Abstractions;
using SpartanGym.Domain.Entities;
using SpartanGym.Domain.Exceptions;
using SpartanGym.Domain.Repositories;

namespace SpartanGym.Application.Features.Users.Commands.SyncMyUser;

public record SyncMyUserCommand : IRequest<UserProfileResponse>;

public class SyncMyUserCommandHandler : IRequestHandler<SyncMyUserCommand, UserProfileResponse>
{
    private readonly ICurrentUser _currentUser;
    private readonly IUserRepository _users;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public SyncMyUserCommandHandler(
        ICurrentUser currentUser, IUserRepository users, IUnitOfWork unitOfWork, TimeProvider timeProvider)
    {
        _currentUser = currentUser;
        _users = users;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task<UserProfileResponse> Handle(SyncMyUserCommand request, CancellationToken cancellationToken)
    {
        var subject = _currentUser.Subject;
        var user = await _users.GetByKeycloakIdAsync(subject, cancellationToken);

        return user is null
            ? await RegisterAsync(subject, cancellationToken)
            : await UpdateAsync(user, cancellationToken);
    }

    private async Task<UserProfileResponse> RegisterAsync(string subject, CancellationToken cancellationToken)
    {
        var user = UserEntity.Register(
            subject,
            _currentUser.Email,
            _currentUser.FirstName,
            _currentUser.LastName,
            _currentUser.Roles,
            _timeProvider.GetUtcNow());

        await EnsureEmailIsFreeAsync(user.Email, subject, cancellationToken);
        await _users.AddAsync(user, cancellationToken);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DomainException)
        {
            // Otra sincronización del mismo sub ganó la carrera: se devuelve su fila sin volver a guardar
            var existing = await _users.GetByKeycloakIdReadOnlyAsync(subject, cancellationToken);
            if (existing is null)
                throw;

            return UserProfileResponse.From(existing);
        }

        return UserProfileResponse.From(user);
    }

    private async Task<UserProfileResponse> UpdateAsync(UserEntity user, CancellationToken cancellationToken)
    {
        // Se comprueba antes de modificar: con un correo ajeno no se actualiza ningún dato
        var email = UserEntity.NormalizeEmail(_currentUser.Email);
        if (email is not null && email != user.Email)
            await EnsureEmailIsFreeAsync(email, user.KeycloakId, cancellationToken);

        user.SyncFromToken(
            email,
            _currentUser.FirstName,
            _currentUser.LastName,
            _currentUser.Roles,
            _timeProvider.GetUtcNow());

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return UserProfileResponse.From(user);
    }

    private async Task EnsureEmailIsFreeAsync(string email, string subject, CancellationToken cancellationToken)
    {
        if (await _users.IsEmailTakenAsync(email, subject, cancellationToken))
            throw new DomainException(UserErrors.EmailTaken);
    }
}
