using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SpartanGym.Domain.Repositories;

namespace SpartanGym.Tests.Support;

public class UsersWebApplicationFactory : JwtWebApplicationFactory
{
    public FakeUserStore Store { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.ConfigureTestServices(services =>
        {
            services.Replace(ServiceDescriptor.Singleton<IUserRepository>(Store));
            services.Replace(ServiceDescriptor.Singleton<IUnitOfWork>(Store));
            services.Replace(ServiceDescriptor.Singleton<TimeProvider>(new FixedTimeProvider()));
        });
    }
}
