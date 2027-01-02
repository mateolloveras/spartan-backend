using SpartanGym.Domain.Entities;
using SpartanGym.Domain.Repositories;

namespace SpartanGym.Tests.Support;

// Repositorio y unit of work en memoria: lo agregado no se ve hasta guardar
public sealed class FakeUserStore : IUserRepository, IUnitOfWork
{
    private readonly List<UserEntity> _users = [];
    private readonly List<UserEntity> _pending = [];
    private int _lastMemberNumber;

    public IReadOnlyList<UserEntity> Users => _users;

    public int SaveCount { get; private set; }

    // Se ejecuta antes de guardar; puede lanzar para simular un choque de índice único
    public Action<FakeUserStore>? BeforeSave { get; set; }

    public void Clear()
    {
        _users.Clear();
        _pending.Clear();
        _lastMemberNumber = 0;
        SaveCount = 0;
        BeforeSave = null;
    }

    public UserEntity Seed(UserEntity user)
    {
        Assign(user);
        _users.Add(user);
        return user;
    }

    public Task<UserEntity?> GetByKeycloakIdAsync(string keycloakId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_users.SingleOrDefault(u => u.KeycloakId == keycloakId));

    public Task<UserEntity?> GetByKeycloakIdReadOnlyAsync(string keycloakId, CancellationToken cancellationToken = default) =>
        GetByKeycloakIdAsync(keycloakId, cancellationToken);

    public Task<bool> IsEmailTakenAsync(string email, string exceptKeycloakId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_users.Any(u => u.Email == email && u.KeycloakId != exceptKeycloakId));

    public Task<bool> IsDniTakenAsync(string dni, Guid exceptUserId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_users.Any(u => u.Dni == dni && u.Id != exceptUserId));

    public Task AddAsync(UserEntity user, CancellationToken cancellationToken = default)
    {
        _pending.Add(user);
        return Task.CompletedTask;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveCount++;
        BeforeSave?.Invoke(this);

        var saved = _pending.Count;
        foreach (var user in _pending)
            Seed(user);
        _pending.Clear();

        return Task.FromResult(saved);
    }

    // La base asigna el número de socio; acá se imita por reflexión
    private void Assign(UserEntity user) =>
        typeof(UserEntity).GetProperty(nameof(UserEntity.MemberNumber))!.SetValue(user, ++_lastMemberNumber);
}
