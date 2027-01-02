using SpartanGym.Application.Abstractions;
using SpartanGym.Presentation.Authentication;
using SpartanGym.Presentation.Documentation;
using SpartanGym.Presentation.Middleware;
using SpartanGym.Presentation.Serialization;

namespace SpartanGym.Presentation;

public static class DependencyInjection
{
    public const string CorsPolicy = "Angular";

    public static IServiceCollection AddPresentation(
        this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddControllers()
            .AddJsonOptions(o => JsonConventions.Apply(o.JsonSerializerOptions));

        services.ConfigureHttpJsonOptions(o => JsonConventions.Apply(o.SerializerOptions));

        services.AddExceptionHandler<DomainExceptionHandler>();
        services.AddProblemDetails(o => o.CustomizeProblemDetails = ProblemDetailsDefaults.Customize);
        services.AddOpenApi(o => o.AddDocumentTransformer<BearerSecuritySchemeTransformer>());

        var allowedOrigins = (configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
            .Where(origin => !string.IsNullOrWhiteSpace(origin))
            .Select(origin => origin.TrimEnd('/'))
            .ToArray();

        services.AddCors(o => o.AddPolicy(CorsPolicy, policy => policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()));

        services.AddKeycloakAuthentication(configuration, environment);
        services.AddAppAuthorization();

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpCurrentUser>();

        return services;
    }
}
