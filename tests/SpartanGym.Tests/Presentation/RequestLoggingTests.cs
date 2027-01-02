using System.Net;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SpartanGym.Tests.Support;

namespace SpartanGym.Tests.Presentation;

public class RequestLoggingTests
{
    private const string Marker = "marcadorprivado";

    [Theory]
    [InlineData(0, HttpStatusCode.OK)]
    [InlineData(100, HttpStatusCode.BadRequest)]
    public async Task ElTextoBuscado_NoQuedaEnLosLogs(int padding, HttpStatusCode expected)
    {
        var logs = new CapturingLoggerProvider();
        using var factory = new UsersWebApplicationFactory();
        using var logged = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton<ILoggerProvider>(logs)));
        var search = $"{Marker}{new string('a', padding)}@spartan-gym.test";

        var response = await logged.CreateClient().SendAsync(
            HttpMethod.Get,
            $"{UserApi.Users}?search={Uri.EscapeDataString(search)}",
            TestTokens.WithRoles("admin"));

        Assert.Equal(expected, response.StatusCode);
        Assert.Contains(logs.Entries, e => e.StartsWith("Microsoft.AspNetCore.", StringComparison.Ordinal));
        Assert.DoesNotContain(logs.Entries, e => e.Contains(Marker, StringComparison.OrdinalIgnoreCase));
    }
}
