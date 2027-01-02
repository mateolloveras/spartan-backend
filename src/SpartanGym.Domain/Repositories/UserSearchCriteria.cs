using SpartanGym.Domain.Enums;

namespace SpartanGym.Domain.Repositories;

// Una palabra de la búsqueda; MemberNumber solo si la palabra puede ser un número de socio
public sealed record UserSearchTerm(string Text, int? MemberNumber);

public sealed record UserSearchCriteria(
    IReadOnlyList<UserSearchTerm> Terms, UserRole? Role, UserStatus? Status);
