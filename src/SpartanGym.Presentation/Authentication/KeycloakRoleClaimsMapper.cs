using System.Security.Claims;
using System.Text.Json;

namespace SpartanGym.Presentation.Authentication;

public static class KeycloakRoleClaimsMapper
{
    private const string RealmAccessClaim = "realm_access";
    private const string RolesProperty = "roles";

    public static void Map(ClaimsPrincipal principal)
    {
        if (principal.Identity is not ClaimsIdentity identity)
            return;

        var realmAccess = identity.FindFirst(RealmAccessClaim)?.Value;
        if (realmAccess is null)
            return;

        foreach (var role in ReadRoles(realmAccess))
            identity.AddClaim(new Claim(ClaimTypes.Role, role));
    }

    private static List<string> ReadRoles(string realmAccess)
    {
        try
        {
            using var document = JsonDocument.Parse(realmAccess);
            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty(RolesProperty, out var roles)
                || roles.ValueKind != JsonValueKind.Array)
                return [];

            return roles.EnumerateArray()
                .Where(r => r.ValueKind == JsonValueKind.String)
                .Select(r => r.GetString()!)
                .ToList();
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
