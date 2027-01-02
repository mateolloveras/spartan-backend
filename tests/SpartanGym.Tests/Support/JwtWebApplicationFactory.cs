using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace SpartanGym.Tests.Support;

// Usa la validación JWT real; solo reemplaza los metadatos que daría Keycloak
public class JwtWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        // Ningún test debe alcanzar spartan_db por user-secrets
        builder.UseSetting("ConnectionStrings:Default", "Host=127.0.0.1;Port=1;Database=test");
        builder.UseSetting("Keycloak:Authority", TestTokens.Issuer);
        builder.UseSetting("Keycloak:Audience", TestTokens.Audience);

        builder.ConfigureTestServices(services =>
        {
            var testAssembly = typeof(ProbeController).Assembly;

            services.AddControllers().AddApplicationPart(testAssembly);
            services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(testAssembly));
            services.AddValidatorsFromAssembly(testAssembly);

            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                var configuration = new OpenIdConnectConfiguration { Issuer = TestTokens.Issuer };
                configuration.SigningKeys.Add(TestTokens.SigningKey);

                options.Configuration = configuration;
                options.ConfigurationManager =
                    new StaticConfigurationManager<OpenIdConnectConfiguration>(configuration);
            });
        });
    }
}
