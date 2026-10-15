using Microsoft.EntityFrameworkCore;

namespace SpartanGym.Infrastructure.Persistence;

public static class SpartanGymDbContextOptions
{
    public const string ConnectionStringName = "Default";

    public static DbContextOptionsBuilder Configure(DbContextOptionsBuilder builder, string connectionString)
    {
        return builder
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention();
    }
}
