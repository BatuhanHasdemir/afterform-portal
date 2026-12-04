using System.Security.Cryptography;
using Afterform.Web.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MySql.Data.MySqlClient;

namespace Afterform.IntegrationTests;

public sealed class MySqlTests
{
    private static readonly DateTime Stamp = new(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task IdentityColumnsAcceptAnExpandedMaximumAddressAndRejectDuplicateEmail()
    {
        await using var services = FoundationFixture.Services();
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<PortalUser>>();
        var sql = """
            SELECT COUNT(*) FROM information_schema.COLUMNS
            WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'AspNetUsers'
              AND COLUMN_NAME IN ('Email','NormalizedEmail','UserName','NormalizedUserName')
              AND CHARACTER_MAXIMUM_LENGTH = 512 AND COLLATION_NAME = 'utf8mb4_0900_bin'
              AND IS_NULLABLE = 'NO'
            """;
        Assert.Equal(4L, await Scalar(db, sql));
        Assert.Equal(2L, await Scalar(db, """
            SELECT COUNT(*) FROM information_schema.STATISTICS
            WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'AspNetUsers'
              AND INDEX_NAME IN ('EmailIndex','UserNameIndex') AND NON_UNIQUE = 0 AND SUB_PART IS NULL
            """));
        Assert.Equal(1L, await Scalar(db, """
            SELECT COUNT(*) FROM information_schema.COLLATIONS
            WHERE COLLATION_NAME = 'utf8mb4_0900_bin' AND PAD_ATTRIBUTE = 'NO PAD'
            """));

        var raw = new string('İ', 246) + "@x." + Guid.NewGuid().ToString("N")[..5];
        var normalized = Assert.IsType<string>(users.NormalizeEmail(raw));
        Assert.Equal(254, raw.Length);
        Assert.Equal(500, normalized.Length);
        var user = User(normalized);
        var created = await users.CreateAsync(user);
        Assert.True(created.Succeeded, string.Join(", ", created.Errors.Select(error => error.Code)));

        Assert.Equal(user.Id, (await users.FindByEmailAsync(raw))?.Id);
        Assert.Equal(user.Id, (await users.FindByNameAsync(raw))?.Id);
        Assert.Equal(user.Id, (await users.FindByEmailAsync(normalized))?.Id);
        Assert.Null(await users.FindByEmailAsync(normalized.Replace("\u0307", "")));
        var other = User(RandomEmail());
        other.Email = normalized;
        other.NormalizedEmail = normalized;
        db.Add(other);
        await Reject(db, 1062);
    }

    [Fact]
    public async Task DemosEnforceConstraintsAndUseBinaryDigestsUtcAndOptimisticRevision()
    {
        await using var services = FoundationFixture.Services();
        await using var scope = services.CreateAsyncScope();
        await using var otherScope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var otherDb = otherScope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var owner = User(RandomEmail());
        var demo = Demo(owner.Id, "Integrity fixture");
        db.AddRange(owner, demo);
        await db.SaveChangesAsync();

        var durable = await otherDb.DemoSubmissions.SingleAsync(row => row.Id == demo.Id);
        Assert.Equal(demo.Sha256, durable.Sha256);
        Assert.Equal(32, durable.Sha256.Length);
        Assert.Equal(100_000_000, durable.SizeBytes);
        Assert.Equal(DateTimeKind.Utc, durable.CreatedAt.Kind);
        Assert.Equal(Stamp, durable.CreatedAt);
        Assert.Null(durable.StatusNote);
        Assert.Equal(1, durable.Revision);

        demo.Status = "accepted";
        demo.Revision++;
        await db.SaveChangesAsync();
        durable.Status = "rejected";
        durable.Revision++;
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => otherDb.SaveChangesAsync());

        db.ChangeTracker.Clear();
        db.Add(Demo(Guid.NewGuid().ToString("D"), "Missing owner"));
        await Reject(db, 1452);
        var duplicate = Demo(owner.Id, "Duplicate locator");
        duplicate.StorageKey = demo.StorageKey;
        db.Add(duplicate);
        await Reject(db, 1062);
        var invalidSize = Demo(owner.Id, "Oversized");
        invalidSize.SizeBytes = 100_000_001;
        db.Add(invalidSize);
        await Reject(db, 3819);
        var invalidStatus = Demo(owner.Id, "Status");
        invalidStatus.Status = "unknown";
        db.Add(invalidStatus);
        await Reject(db, 3819);
        db.Remove(await db.Users.SingleAsync(row => row.Id == owner.Id));
        await Reject(db, 1451);

        Assert.Equal(1L, await Scalar(db, """
            SELECT COUNT(*) FROM information_schema.COLUMNS
            WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'DemoSubmissions' AND COLUMN_NAME = 'Sha256'
              AND COLUMN_TYPE = 'binary(32)'
            """));
        Assert.Equal(1L, await Scalar(db, """
            SELECT COUNT(*) FROM information_schema.COLUMNS
            WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'DemoSubmissions' AND COLUMN_NAME = 'Id'
              AND COLUMN_TYPE = 'char(36)' AND COLLATION_NAME = 'ascii_bin'
            """));
    }

    [Fact]
    public async Task IdentityRolesRecoveryAndSessionsCascadeWithAUserWithoutDemos()
    {
        await using var services = FoundationFixture.Services();
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var manager = scope.ServiceProvider.GetRequiredService<UserManager<PortalUser>>();
        var user = User(RandomEmail());
        Assert.True((await manager.CreateAsync(user)).Succeeded);
        Assert.True((await manager.AddToRoleAsync(user, "artist")).Succeeded);

        db.Add(new RecoveryToken
        {
            TokenDigest = RandomNumberGenerator.GetBytes(32), UserId = user.Id, CredentialVersion = 1,
            CreatedAt = Stamp, ExpiresAt = Stamp.AddHours(1)
        });
        db.Add(new ActiveSession
        {
            SessionKeyDigest = RandomNumberGenerator.GetBytes(32), UserId = user.Id, CredentialVersion = 1,
            CreatedAt = Stamp, LastSeenAt = Stamp, IdleExpiresAt = Stamp.AddHours(8), AbsoluteExpiresAt = Stamp.AddDays(1)
        });
        await db.SaveChangesAsync();
        Assert.Single(await db.UserRoles.Where(row => row.UserId == user.Id).ToListAsync());
        Assert.Single(await db.RecoveryTokens.Where(row => row.UserId == user.Id).ToListAsync());
        Assert.Single(await db.ActiveSessions.Where(row => row.UserId == user.Id).ToListAsync());
        db.ChangeTracker.Clear();

        db.Remove(await db.Users.SingleAsync(row => row.Id == user.Id));
        await db.SaveChangesAsync();
        Assert.False(await db.UserRoles.AnyAsync(row => row.UserId == user.Id));
        Assert.False(await db.RecoveryTokens.AnyAsync(row => row.UserId == user.Id));
        Assert.False(await db.ActiveSessions.AnyAsync(row => row.UserId == user.Id));
    }

    [Fact]
    public async Task MySqlUsesPersistedTurkishKeysAndAStableUuidTieBreak()
    {
        await using var services = FoundationFixture.Services();
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var owner = User(RandomEmail());
        var equivalent = new[] { Demo(owner.Id, "Tráck 2"), Demo(owner.Id, "Track 2") };
        var large = Demo(owner.Id, "Track 10");
        var literal = Demo(owner.Id, "Müzik_100% İzmir");
        var lookalike = Demo(owner.Id, "MuzikX100X Izmir");
        var longKey = Demo(owner.Id, new string('\uFDFA', 120));
        db.AddRange(owner, equivalent[0], equivalent[1], large, literal, lookalike, longKey);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        Assert.Equal(longKey.TitleSortKey, (await db.DemoSubmissions.SingleAsync(row => row.Id == longKey.Id)).TitleSortKey);

        var ordered = await db.DemoSubmissions.Where(row => row.OwnerId == owner.Id && row.TitleSearch.StartsWith("track"))
            .OrderBy(row => row.TitleSortKey).ThenBy(row => row.Id).Select(row => row.Id).ToArrayAsync();
        var expected = equivalent.Select(row => row.Id).Order(StringComparer.Ordinal).Append(large.Id);
        Assert.Equal(expected, ordered);

        var needle = PortalText.FoldSearch("MÜZİK_100% İZMİR");
        var match = await db.DemoSubmissions.SingleAsync(row => row.OwnerId == owner.Id && row.TitleSearch.Contains(needle));
        Assert.Equal(literal.Id, match.Id);
    }

    [Fact]
    public async Task RuntimeCanReadMigrationsButCannotCreateTables()
    {
        await using var services = FoundationFixture.Services();
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        Assert.Equal(new[] { "20261201191241_InitialFoundation", "20261204090000_DemoReviewQueue" },
            await db.Database.GetAppliedMigrationsAsync());
        Assert.False(db.Database.HasPendingModelChanges());
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        var error = await Assert.ThrowsAsync<MySqlException>(() =>
            db.Database.ExecuteSqlRawAsync("CREATE TABLE phase2_privilege_probe (id INT)"));
        Assert.Equal(1142, error.Number);
    }

    [Fact]
    public async Task PersistenceMarker()
    {
        const string id = "c27356a9-0312-41f5-ac2f-7f01b517a3a6";
        const string email = "phase2-persistence-marker@example.test";
        await using var services = FoundationFixture.Services();
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        if (Environment.GetEnvironmentVariable("AFTERFORM_PERSISTENCE_STAGE") != "verify" &&
            !await db.Users.AnyAsync(row => row.Id == id))
        {
            var marker = User(email);
            marker.Id = id;
            db.Add(marker);
            await db.SaveChangesAsync();
        }
        db.ChangeTracker.Clear();
        var stored = await db.Users.SingleAsync(row => row.Id == id);
        Assert.Equal(email, stored.NormalizedEmail);
        Assert.Equal(Stamp, stored.CreatedAt);
        Assert.Equal(DateTimeKind.Utc, stored.CreatedAt.Kind);
    }

    private static async Task<long> Scalar(PortalDbContext db, string sql)
    {
        await db.Database.OpenConnectionAsync();
        try
        {
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.CommandText = sql;
            return Convert.ToInt64(await command.ExecuteScalarAsync());
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    private static async Task Reject(PortalDbContext db, int number)
    {
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Equal(number, Assert.IsType<MySqlException>(error.InnerException).Number);
        db.ChangeTracker.Clear();
    }

    private static string RandomEmail() => Guid.NewGuid().ToString("N") + "@example.test";

    private static PortalUser User(string email) => new()
    {
        Email = email, NormalizedEmail = email, UserName = email, NormalizedUserName = email,
        DisplayName = "İzmir fixture", DisplayNameSearch = PortalText.FoldSearch("İzmir fixture"), CreatedAt = Stamp
    };

    private static DemoSubmission Demo(string owner, string title) => new()
    {
        OwnerId = owner, Title = title, TitleSearch = PortalText.FoldSearch(title), TitleSortKey = PortalText.TitleKey(title),
        Genre = "rock", OriginalName = "fixture.mp3", SizeBytes = 100_000_000,
        Sha256 = SHA256.HashData("phase2 media fixture"u8), CreatedAt = Stamp, UpdatedAt = Stamp
    };
}
