using SpartanGym.Domain.Common;
using SpartanGym.Domain.Enums;
using SpartanGym.Domain.Exceptions;

namespace SpartanGym.Domain.Entities;

public class UserEntity : BaseEntity
{
    public const int KeycloakIdMaxLength = 255;
    public const int NameMaxLength = 255;
    public const int EmailMaxLength = 255;
    public const int DniMaxLength = 8;
    public const int PhoneMaxLength = 30;

    public string KeycloakId { get; private set; } = string.Empty;

    // Lo asigna la base al insertar
    public int MemberNumber { get; private set; }

    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string? Dni { get; private set; }
    public string? Phone { get; private set; }
    public UserRole Role { get; private set; }
    public UserStatus Status { get; private set; }

    private UserEntity() { } // EF

    public static UserEntity Register(
        string keycloakId,
        string? email,
        string? firstName,
        string? lastName,
        IReadOnlyCollection<UserRole> tokenRoles,
        DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(keycloakId))
            throw new ValidationException("El identificador de la cuenta es requerido.");

        var normalizedEmail = NormalizeEmail(email)
            ?? throw new DomainException(
                "Tu cuenta no tiene un correo electrónico. Pedile al administrador que lo complete.");

        var hasRole = tokenRoles.Count > 0;

        return new UserEntity
        {
            Id = Guid.CreateVersion7(now),
            KeycloakId = keycloakId,
            Email = normalizedEmail,
            FirstName = firstName.TrimToNull() ?? string.Empty,
            LastName = lastName.TrimToNull() ?? string.Empty,
            Role = hasRole ? tokenRoles.Max() : UserRole.Client,
            Status = hasRole ? UserStatus.Active : UserStatus.PendingApproval,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    // Los datos ausentes del token nunca pisan los guardados, y un usuario inactivo no se reactiva
    public void SyncFromToken(
        string? email,
        string? firstName,
        string? lastName,
        IReadOnlyCollection<UserRole> tokenRoles,
        DateTimeOffset now)
    {
        var newEmail = NormalizeEmail(email) ?? Email;
        var newFirstName = firstName.TrimToNull() ?? FirstName;
        var newLastName = lastName.TrimToNull() ?? LastName;
        var newRole = Role;
        var newStatus = Status;

        if (tokenRoles.Count > 0)
        {
            newRole = tokenRoles.Max();

            if (Status == UserStatus.PendingApproval)
                newStatus = UserStatus.Active;
        }

        if (newEmail == Email && newFirstName == FirstName && newLastName == LastName
            && newRole == Role && newStatus == Status)
            return;

        Email = newEmail;
        FirstName = newFirstName;
        LastName = newLastName;
        Role = newRole;
        Status = newStatus;
        UpdatedAt = now;
    }

    public void UpdateOwnContactData(string? dni, string? phone, DateTimeOffset now)
    {
        if (Status == UserStatus.Inactive)
            throw new DomainException("Tu cuenta está desactivada y no podés modificar tus datos.");

        var newDni = dni.TrimToNull();
        var newPhone = phone.TrimToNull();

        if (newDni == Dni && newPhone == Phone)
            return;

        Dni = newDni;
        Phone = newPhone;
        UpdatedAt = now;
    }

    public static string? NormalizeEmail(string? email) => email.TrimToNull()?.ToLowerInvariant();
}
