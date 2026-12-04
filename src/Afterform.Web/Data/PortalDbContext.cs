using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MySql.EntityFrameworkCore.Extensions;

namespace Afterform.Web.Data;

public sealed class PortalDbContext(DbContextOptions<PortalDbContext> options)
    : IdentityDbContext<PortalUser>(options)
{
    public const string CaseSensitiveCollation = "utf8mb4_0900_bin";

    public DbSet<DemoSubmission> DemoSubmissions => Set<DemoSubmission>();
    public DbSet<RecoveryToken> RecoveryTokens => Set<RecoveryToken>();
    public DbSet<ActiveSession> ActiveSessions => Set<ActiveSession>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        MySQLModelBuilderExtensions.UseCollation(builder, CaseSensitiveCollation);

        ConfigureIdentity(builder);
        ConfigureDemos(builder.Entity<DemoSubmission>());
        ConfigureRecovery(builder.Entity<RecoveryToken>());
        ConfigureSessions(builder.Entity<ActiveSession>());
    }

    private static void ConfigureIdentity(ModelBuilder builder)
    {
        var users = builder.Entity<PortalUser>();
        users.ToTable("AspNetUsers", table =>
            table.HasCheckConstraint("CK_AspNetUsers_CredentialVersion", "CredentialVersion >= 1"));
        Uuid(users.Property(user => user.Id));
        IdentityAddress(users.Property(user => user.UserName));
        IdentityAddress(users.Property(user => user.NormalizedUserName));
        IdentityAddress(users.Property(user => user.Email));
        IdentityAddress(users.Property(user => user.NormalizedEmail));
        users.Property(user => user.DisplayName).HasMaxLength(60).IsRequired();
        users.Property(user => user.DisplayNameSearch).HasColumnType("text").ForMySQLHasCollation(CaseSensitiveCollation);
        users.Property(user => user.CredentialVersion).HasDefaultValue(1L).IsConcurrencyToken();
        Utc(users.Property(user => user.CreatedAt));
        users.HasIndex(user => user.NormalizedEmail).HasDatabaseName("EmailIndex").IsUnique();

        var roles = builder.Entity<IdentityRole>();
        Uuid(roles.Property(role => role.Id));
        roles.Property(role => role.Name).HasMaxLength(64).IsRequired();
        roles.Property(role => role.NormalizedName).HasMaxLength(64).IsRequired();
        roles.HasData(
            new IdentityRole { Id = "6c954134-c40a-4842-83d4-dfecdfa3e3de", Name = "artist", NormalizedName = "artist", ConcurrencyStamp = "e49ce580-2766-47a8-a071-faec21d879f1" },
            new IdentityRole { Id = "a4d20de5-6015-4fc3-9e9d-549c3e84254a", Name = "admin", NormalizedName = "admin", ConcurrencyStamp = "a1236a34-c46f-4953-bd25-a0619ea87231" });

        Uuid(builder.Entity<IdentityUserRole<string>>().Property(row => row.UserId));
        Uuid(builder.Entity<IdentityUserRole<string>>().Property(row => row.RoleId));
        Uuid(builder.Entity<IdentityUserClaim<string>>().Property(row => row.UserId));
        Uuid(builder.Entity<IdentityRoleClaim<string>>().Property(row => row.RoleId));
        var logins = builder.Entity<IdentityUserLogin<string>>();
        Uuid(logins.Property(row => row.UserId));
        logins.Property(row => row.LoginProvider).HasMaxLength(128);
        logins.Property(row => row.ProviderKey).HasMaxLength(128);
        var tokens = builder.Entity<IdentityUserToken<string>>();
        Uuid(tokens.Property(row => row.UserId));
        tokens.Property(row => row.LoginProvider).HasMaxLength(128);
        tokens.Property(row => row.Name).HasMaxLength(128);
    }

    private static void ConfigureDemos(EntityTypeBuilder<DemoSubmission> demos)
    {
        demos.ToTable("DemoSubmissions", table =>
        {
            table.HasCheckConstraint("CK_Demos_Size", "SizeBytes BETWEEN 1 AND 100000000");
            table.HasCheckConstraint("CK_Demos_Status", "Status IN ('pending','in_review','accepted','rejected')");
            table.HasCheckConstraint("CK_Demos_Genre", "Genre IN ('electronic','hiphop','pop','rock','ambient','jazz','experimental','other')");
            table.HasCheckConstraint("CK_Demos_Revision", "Revision >= 1");
        });
        demos.HasKey(demo => demo.Id);
        Uuid(demos.Property(demo => demo.Id));
        Uuid(demos.Property(demo => demo.OwnerId));
        Uuid(demos.Property(demo => demo.StorageKey));
        demos.Property(demo => demo.Title).HasMaxLength(120);
        demos.Property(demo => demo.TitleSearch).HasColumnType("text").ForMySQLHasCollation(CaseSensitiveCollation);
        demos.Property(demo => demo.TitleSortKey).HasColumnType("varbinary(8192)").HasMaxLength(8192);
        demos.Property(demo => demo.Genre).HasMaxLength(16);
        demos.Property(demo => demo.Note).HasMaxLength(1000).HasDefaultValue("");
        demos.Property(demo => demo.Status).HasMaxLength(16).HasDefaultValue("pending");
        demos.Property(demo => demo.StatusNote).HasMaxLength(500);
        demos.Property(demo => demo.Revision).HasDefaultValue(1L).IsConcurrencyToken();
        demos.Property(demo => demo.OriginalName).HasMaxLength(255);
        demos.Property(demo => demo.ContentType).HasMaxLength(64);
        demos.Property(demo => demo.Sha256).HasColumnType("binary(32)").HasMaxLength(32);
        Utc(demos.Property(demo => demo.CreatedAt));
        Utc(demos.Property(demo => demo.UpdatedAt));
        demos.HasOne<PortalUser>().WithMany().HasForeignKey(demo => demo.OwnerId).OnDelete(DeleteBehavior.Restrict);
        demos.HasIndex(demo => demo.StorageKey).IsUnique();
        demos.HasIndex(demo => new { demo.OwnerId, demo.CreatedAt, demo.Id });
        demos.HasIndex(demo => new { demo.OwnerId, demo.Status, demo.CreatedAt, demo.Id });
        demos.HasIndex(demo => new { demo.Status, demo.CreatedAt, demo.Id });
        demos.HasIndex(demo => new { demo.Status, demo.UpdatedAt, demo.Id });
        demos.HasIndex(demo => new { demo.CreatedAt, demo.Id });
        demos.HasIndex(demo => new { demo.TitleSortKey, demo.Id });
    }

    private static void ConfigureRecovery(EntityTypeBuilder<RecoveryToken> tokens)
    {
        tokens.ToTable("RecoveryTokens", table =>
            table.HasCheckConstraint("CK_RecoveryToken_Expiry", "ExpiresAt > CreatedAt AND CredentialVersion >= 1"));
        tokens.HasKey(row => row.TokenDigest);
        tokens.Property(row => row.TokenDigest).HasColumnType("binary(32)").HasMaxLength(32);
        Uuid(tokens.Property(row => row.UserId));
        Utc(tokens.Property(row => row.CreatedAt));
        Utc(tokens.Property(row => row.ExpiresAt));
        tokens.Property(row => row.ConsumedAt).HasColumnType("datetime(6)")
            .HasConversion(value => value.HasValue ? RequireUtc(value.Value) : (DateTime?)null,
                           value => value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : (DateTime?)null);
        tokens.HasOne<PortalUser>().WithMany().HasForeignKey(row => row.UserId).OnDelete(DeleteBehavior.Cascade);
        tokens.HasIndex(row => new { row.UserId, row.ExpiresAt });
        tokens.HasIndex(row => row.ExpiresAt);
    }

    private static void ConfigureSessions(EntityTypeBuilder<ActiveSession> sessions)
    {
        sessions.ToTable("ActiveSessions", table =>
            table.HasCheckConstraint("CK_ActiveSession_Expiry",
                "CreatedAt <= LastSeenAt AND LastSeenAt < IdleExpiresAt AND IdleExpiresAt <= AbsoluteExpiresAt AND CredentialVersion >= 1"));
        sessions.HasKey(row => row.SessionKeyDigest);
        sessions.Property(row => row.SessionKeyDigest).HasColumnType("binary(32)").HasMaxLength(32);
        Uuid(sessions.Property(row => row.UserId));
        Utc(sessions.Property(row => row.CreatedAt));
        Utc(sessions.Property(row => row.LastSeenAt));
        Utc(sessions.Property(row => row.IdleExpiresAt));
        Utc(sessions.Property(row => row.AbsoluteExpiresAt));
        sessions.HasOne<PortalUser>().WithMany().HasForeignKey(row => row.UserId).OnDelete(DeleteBehavior.Cascade);
        sessions.HasIndex(row => row.UserId);
        sessions.HasIndex(row => row.IdleExpiresAt);
    }

    private static void Uuid(PropertyBuilder<string> property) =>
        property.HasConversion(value => Guid.ParseExact(value, "D"), value => value.ToString("D"))
            .HasColumnType("char(36)").HasMaxLength(36).ForMySQLHasCharset("ascii").ForMySQLHasCollation("ascii_bin");

    private static void IdentityAddress(PropertyBuilder<string?> property) =>
        property.IsRequired().HasMaxLength(PortalText.IdentityAddressLimit).ForMySQLHasCollation(CaseSensitiveCollation);

    private static void Utc(PropertyBuilder<DateTime> property) =>
        property.HasColumnType("datetime(6)")
            .HasConversion(value => RequireUtc(value), value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private static DateTime RequireUtc(DateTime value) => value.Kind == DateTimeKind.Utc
        ? value
        : throw new InvalidOperationException("Persistence timestamps must be UTC.");
}
