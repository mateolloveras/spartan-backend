using FluentValidation;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace SpartanGym.Tests.Support;

public class SpartanWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        // Ningún test debe alcanzar spartan_db por user-secrets
        builder.UseSetting("ConnectionStrings:Default", "Host=127.0.0.1;Port=1;Database=test");
        // https: algunos tests levantan la app en Production
        builder.UseSetting("Keycloak:Authority", "https://keycloak.test/realms/spartan-gym");

        builder.ConfigureTestServices(services =>
        {
            var testAssembly = typeof(ProbeController).Assembly;

            services.AddControllers().AddApplicationPart(testAssembly);
            services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(testAssembly));
            services.AddValidatorsFromAssembly(testAssembly);

            services.AddAuthentication(TestAuthHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });
        });
    }
}
