using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace SpartanGym.Tests.Support;

public static class TestTokens
{
    public const string Issuer = "https://keycloak.test/realms/spartan-gym";
    public const string Audience = "spartan-gym-api";

    public static readonly RsaSecurityKey SigningKey = CreateKey();

    public static RsaSecurityKey CreateKey() => new(RSA.Create(2048)) { KeyId = Guid.NewGuid().ToString("N") };

    public static string WithRoles(params string[] roles) =>
        Create(realmAccess: JsonSerializer.Serialize(new { roles }));

    // Cada claim null se omite del token
    public static string ForUser(
        string? sub, string? email, string? givenName, string? familyName, params string[] roles)
    {
        var claims = new Dictionary<string, object>();

        if (sub is not null)
            claims["sub"] = sub;
        if (email is not null)
            claims["email"] = email;
        if (givenName is not null)
            claims["given_name"] = givenName;
        if (familyName is not null)
            claims["family_name"] = familyName;

        return Create(
            realmAccess: JsonSerializer.Serialize(new { roles }),
            extraClaims: claims,
            includeSubject: false);
    }

    // realmAccess es JSON crudo; null omite el claim
    public static string Create(
        string? realmAccess = null,
        string issuer = Issuer,
        string audience = Audience,
        DateTime? expires = null,
        SecurityKey? key = null,
        IDictionary<string, object>? extraClaims = null,
        bool includeSubject = true)
    {
        var claims = new Dictionary<string, object>(extraClaims ?? new Dictionary<string, object>());

        if (includeSubject)
            claims.TryAdd("sub", Guid.NewGuid().ToString());

        if (realmAccess is not null)
            claims["realm_access"] = JsonSerializer.Deserialize<JsonElement>(realmAccess);

        var expiration = expires ?? DateTime.UtcNow.AddMinutes(5);

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            IssuedAt = expiration.AddMinutes(-10),
            NotBefore = expiration.AddMinutes(-10),
            Expires = expiration,
            Claims = claims,
            SigningCredentials = new SigningCredentials(key ?? SigningKey, SecurityAlgorithms.RsaSha256)
        });
    }
}
