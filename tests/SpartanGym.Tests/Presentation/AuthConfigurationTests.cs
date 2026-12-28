using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SpartanGym.Presentation.Authentication;
using SpartanGym.Tests.Support;

namespace SpartanGym.Tests.Presentation;

public class AuthConfigurationTests
{
    private const string HttpsAuthority = "https://keycloak.test/realms/spartan-gym";

    private sealed class FakeEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Production;
        public string ApplicationName { get; set; } = "Tests";
        public string ContentRootPath { get; set; } = string.Empty;
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
    }

    private static IServiceCollection Register(string? authority, string? audience, string environment)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [KeycloakAuthenticationExtensions.AuthorityKey] = authority,
                [KeycloakAuthenticationExtensions.AudienceKey] = audience
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        return services.AddKeycloakAuthentication(
            configuration, new FakeEnvironment { EnvironmentName = environment });
    }

    [Theory]
    [InlineData(null, "spartan-gym-api", "Keycloak:Authority", "Keycloak__Authority")]
    [InlineData("  ", "spartan-gym-api", "Keycloak:Authority", "Keycloak__Authority")]
    [InlineData("realms/spartan-gym", "spartan-gym-api", "Keycloak:Authority", "Keycloak__Authority")]
    [InlineData(HttpsAuthority, null, "Keycloak:Audience", "Keycloak__Audience")]
    [InlineData(HttpsAuthority, "", "Keycloak:Audience", "Keycloak__Audience")]
    public void ConfiguracionInvalida_LanzaNombrandoLaClave(
        string? authority, string? audience, string key, string variable)
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => Register(authority, audience, Environments.Development));

        Assert.Contains(key, exception.Message);
        Assert.Contains(variable, exception.Message);
    }

    [Fact]
    public void AuthorityHttpFueraDeDevelopment_Lanza()
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => Register("http://keycloak.test/realms/spartan-gym", "spartan-gym-api", Environments.Production));

        Assert.Contains("Keycloak:Authority", exception.Message);
    }

    [Theory]
    [InlineData("Development", false)]
    [InlineData("Production", true)]
    public void RequireHttpsMetadata_SoloSeRelajaEnDevelopment(string environment, bool expected)
    {
        using var provider = Register(HttpsAuthority, "spartan-gym-api", environment).BuildServiceProvider();

        var options = provider.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>()
            .Get(JwtBearerDefaults.AuthenticationScheme);

        Assert.Equal(expected, options.RequireHttpsMetadata);
    }

    [Fact]
    public async Task OpenApi_DeclaraElEsquemaBearer()
    {
        using var factory = new JwtWebApplicationFactory();

        var text = await factory.CreateClient().GetStringAsync("/api/openapi/v1.json");

        var scheme = JsonDocument.Parse(text).RootElement
            .GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");
        Assert.Equal("http", scheme.GetProperty("type").GetString());
        Assert.Equal("bearer", scheme.GetProperty("scheme").GetString());
        Assert.Equal("JWT", scheme.GetProperty("bearerFormat").GetString());
    }
}
