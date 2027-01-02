using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SpartanGym.Domain.Entities;
using SpartanGym.Domain.Enums;
using SpartanGym.Infrastructure.Persistence.Conversions;

namespace SpartanGym.Infrastructure.Persistence.Configurations;

public class UserEntityConfiguration : IEntityTypeConfiguration<UserEntity>
{
    public const string KeycloakIdIndex = "ux_users_keycloak_id";
    public const string MemberNumberIndex = "ux_users_member_number";
    public const string EmailIndex = "ux_users_email";
    public const string DniIndex = "ux_users_dni";
    public const string StatusRoleIndex = "ix_users_status_role";

    private const int EnumMaxLength = 20;

    public void Configure(EntityTypeBuilder<UserEntity> builder)
    {
        // "user" es palabra reservada en PostgreSQL
        builder.ToTable("users");
        builder.ConfigureBaseEntity();

        builder.Property(x => x.KeycloakId).HasMaxLength(UserEntity.KeycloakIdMaxLength).IsRequired();
        builder.Property(x => x.MemberNumber).UseIdentityAlwaysColumn();
        builder.Property(x => x.FirstName).HasMaxLength(UserEntity.NameMaxLength).IsRequired();
        builder.Property(x => x.LastName).HasMaxLength(UserEntity.NameMaxLength).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(UserEntity.EmailMaxLength).IsRequired();
        builder.Property(x => x.Dni).HasMaxLength(UserEntity.DniMaxLength);
        builder.Property(x => x.Phone).HasMaxLength(UserEntity.PhoneMaxLength);

        builder.Property(x => x.Role)
            .HasConversion(new SnakeCaseEnumConverter<UserRole>())
            .HasMaxLength(EnumMaxLength)
            .IsRequired();

        builder.Property(x => x.Status)
            .HasConversion(new SnakeCaseEnumConverter<UserStatus>())
            .HasMaxLength(EnumMaxLength)
            .IsRequired();

        builder.HasIndex(x => x.KeycloakId).IsUnique().HasDatabaseName(KeycloakIdIndex);
        builder.HasIndex(x => x.MemberNumber).IsUnique().HasDatabaseName(MemberNumberIndex);
        builder.HasIndex(x => x.Email).IsUnique().HasDatabaseName(EmailIndex);
        builder.HasIndex(x => x.Dni).IsUnique().HasDatabaseName(DniIndex);

        // status primero: las altas pendientes filtran solo por estado
        builder.HasIndex(x => new { x.Status, x.Role }).HasDatabaseName(StatusRoleIndex);
    }
}
