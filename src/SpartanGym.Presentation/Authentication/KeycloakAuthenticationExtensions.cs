using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace SpartanGym.Presentation.Authentication;

public static class KeycloakAuthenticationExtensions
{
    public const string AuthorityKey = "Keycloak:Authority";
    public const string AudienceKey = "Keycloak:Audience";

    public static IServiceCollection AddKeycloakAuthentication(
        this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        var authority = GetRequired(configuration, AuthorityKey);
        var audience = GetRequired(configuration, AudienceKey);

        if (!Uri.TryCreate(authority, UriKind.Absolute, out var authorityUri))
            throw Invalid(AuthorityKey, "debe ser una URI absoluta");

        if (!environment.IsDevelopment() && authorityUri.Scheme != Uri.UriSchemeHttps)
            throw Invalid(AuthorityKey, "debe usar https fuera de Development");

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.Authority = authority;
                options.Audience = audience;
                options.RequireHttpsMetadata = !environment.IsDevelopment();
                options.MapInboundClaims = false;
                options.IncludeErrorDetails = environment.IsDevelopment();

                options.TokenValidationParameters.ValidateIssuer = true;
                options.TokenValidationParameters.ValidateAudience = true;
                options.TokenValidationParameters.ValidateLifetime = true;
                options.TokenValidationParameters.ValidateIssuerSigningKey = true;
                options.TokenValidationParameters.RoleClaimType = ClaimTypes.Role;
                options.TokenValidationParameters.ClockSkew = TimeSpan.FromSeconds(30);

                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = context =>
                    {
                        if (context.Principal is not null)
                            KeycloakRoleClaimsMapper.Map(context.Principal);

                        return Task.CompletedTask;
                    }
                };
            });

        return services;
    }

    private static string GetRequired(IConfiguration configuration, string key)
    {
        var value = configuration[key];

        return string.IsNullOrWhiteSpace(value) ? throw Invalid(key, "es obligatoria") : value;
    }

    private static InvalidOperationException Invalid(string key, string reason) =>
        new($"La clave de configuración '{key}' {reason}. Definila en appsettings o en la variable de entorno '{key.Replace(":", "__")}'.");
}
