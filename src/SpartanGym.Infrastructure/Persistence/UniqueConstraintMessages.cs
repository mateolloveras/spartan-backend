using SpartanGym.Application.Features.Users;
using SpartanGym.Infrastructure.Persistence.Configurations;

namespace SpartanGym.Infrastructure.Persistence;

// Cada índice único nuevo necesita su entrada acá para responder 409 en vez de 500
public static class UniqueConstraintMessages
{
    private static readonly Dictionary<string, string> Messages = new(StringComparer.Ordinal)
    {
        [UserEntityConfiguration.KeycloakIdIndex] = UserErrors.ProfileAlreadyExists,
        [UserEntityConfiguration.EmailIndex] = UserErrors.EmailTaken,
        [UserEntityConfiguration.DniIndex] = UserErrors.DniTaken
    };

    public static string? Find(string? constraintName) =>
        constraintName is null ? null : Messages.GetValueOrDefault(constraintName);
}
