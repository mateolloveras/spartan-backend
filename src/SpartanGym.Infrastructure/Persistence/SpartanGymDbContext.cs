using System.Reflection;
using Microsoft.EntityFrameworkCore;

namespace SpartanGym.Infrastructure.Persistence;

public class SpartanGymDbContext : DbContext
{
    public SpartanGymDbContext(DbContextOptions<SpartanGymDbContext> options) : base(options)
    {
    }

    // Para subclases de test con sus propias opciones tipadas
    protected SpartanGymDbContext(DbContextOptions options) : base(options)
    {
    }

    protected virtual Assembly ConfigurationsAssembly => typeof(SpartanGymDbContext).Assembly;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Búsqueda y orden sin acentos
        modelBuilder.HasPostgresExtension("unaccent");
        modelBuilder.ApplyConfigurationsFromAssembly(ConfigurationsAssembly);
    }
}
