using SpartanGym.Domain.Common;
using SpartanGym.Domain.Entities;
using SpartanGym.Domain.Enums;
using SpartanGym.Domain.Repositories;

namespace SpartanGym.Tests.Support;

// Barrera: nadie avanza hasta que llegan todos los participantes
public sealed class Gate(int participants)
{
    private readonly TaskCompletionSource _open = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _arrived;

    public int Arrived => _arrived;

    public Task ArriveAsync()
    {
        if (Interlocked.Increment(ref _arrived) >= participants)
            _open.TrySetResult();

        return _open.Task.WaitAsync(TimeSpan.FromSeconds(10));
    }
}

// Frena después de las consultas de unicidad para que el choque lo detecte el índice
public sealed class GatedUserRepository(IUserRepository inner, Func<Gate?> emailGate, Func<Gate?> dniGate)
    : IUserRepository
{
    public Task<UserEntity?> GetByKeycloakIdAsync(string keycloakId, CancellationToken cancellationToken = default) =>
        inner.GetByKeycloakIdAsync(keycloakId, cancellationToken);

    public Task<UserEntity?> GetByKeycloakIdReadOnlyAsync(string keycloakId, CancellationToken cancellationToken = default) =>
        inner.GetByKeycloakIdReadOnlyAsync(keycloakId, cancellationToken);

    public async Task<bool> IsEmailTakenAsync(string email, string exceptKeycloakId, CancellationToken cancellationToken = default)
    {
        var taken = await inner.IsEmailTakenAsync(email, exceptKeycloakId, cancellationToken);
        if (emailGate() is { } gate)
            await gate.ArriveAsync();

        return taken;
    }

    public async Task<bool> IsDniTakenAsync(string dni, Guid exceptUserId, CancellationToken cancellationToken = default)
    {
        var taken = await inner.IsDniTakenAsync(dni, exceptUserId, cancellationToken);
        if (dniGate() is { } gate)
            await gate.ArriveAsync();

        return taken;
    }

    public Task AddAsync(UserEntity user, CancellationToken cancellationToken = default) =>
        inner.AddAsync(user, cancellationToken);

    public Task<(IReadOnlyList<UserEntity> Items, int TotalCount)> SearchAsync(
        UserSearchCriteria criteria, PageRequest page, CancellationToken cancellationToken = default) =>
        inner.SearchAsync(criteria, page, cancellationToken);

    public Task<UserEntity?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default) =>
        inner.GetByIdReadOnlyAsync(id, cancellationToken);

    public Task<int> CountByStatusAsync(UserStatus status, CancellationToken cancellationToken = default) =>
        inner.CountByStatusAsync(status, cancellationToken);
}
