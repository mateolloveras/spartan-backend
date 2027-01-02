using System.Globalization;
using System.Text.RegularExpressions;
using SpartanGym.Domain.Repositories;

namespace SpartanGym.Application.Features.Users;

public static partial class UserSearchParser
{
    public static IReadOnlyList<UserSearchTerm> Parse(string? search) =>
        search is null
            ? []
            : search
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
                .Select(ToTerm)
                .ToList();

    private static UserSearchTerm ToTerm(string word)
    {
        var match = MemberNumberPattern().Match(word);
        int? memberNumber =
            match.Success
            && int.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
                ? number
                : null;

        // PostgreSQL rechaza el byte nulo: se reemplaza por un carácter que no coincide con nada
        return new UserSearchTerm(word.Replace('\0', '\uFFFD'), memberNumber);
    }

    // [0-9] y no \d: \d acepta dígitos Unicode
    [GeneratedRegex(@"^(?:ml-?)?([0-9]+)\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex MemberNumberPattern();
}
