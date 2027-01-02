using SpartanGym.Domain.Common;
using SpartanGym.Domain.Entities;
using SpartanGym.Domain.Enums;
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

    public UserSearchCriteria? LastCriteria { get; private set; }

    public PageRequest? LastPage { get; private set; }

    public int SearchCount { get; private set; }

    // Se ejecuta antes de guardar; puede lanzar para simular un choque de índice único
    public Action<FakeUserStore>? BeforeSave { get; set; }

    public void Clear()
    {
        _users.Clear();
        _pending.Clear();
        _lastMemberNumber = 0;
        SaveCount = 0;
        SearchCount = 0;
        LastCriteria = null;
        LastPage = null;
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

    // No emula filtros ni orden: eso solo se prueba contra PostgreSQL
    public Task<(IReadOnlyList<UserEntity> Items, int TotalCount)> SearchAsync(
        UserSearchCriteria criteria, PageRequest page, CancellationToken cancellationToken = default)
    {
        SearchCount++;
        LastCriteria = criteria;
        LastPage = page;

        IReadOnlyList<UserEntity> items = page.Offset >= _users.Count
            ? []
            : _users.Skip((int)page.Offset).Take(page.Size).ToList();

        return Task.FromResult((items, _users.Count));
    }

    public Task<UserEntity?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_users.SingleOrDefault(u => u.Id == id));

    public Task<int> CountByStatusAsync(UserStatus status, CancellationToken cancellationToken = default) =>
        Task.FromResult(_users.Count(u => u.Status == status));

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
