using System.Data;
using System.Security.Cryptography;
using Afterform.Web.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;

namespace Afterform.Web.Auth;

internal sealed record IssuedSession(PortalUser User, string Locator, SessionPrincipal Principal);
internal sealed record RecoveryDelivery(string Email, string Token, DateTime ExpiresAt);

internal sealed class AuthState(PortalDbContext db, UserManager<PortalUser> users,
    IUserClaimsPrincipalFactory<PortalUser> principalFactory, PasswordRecords passwords, TimeProvider clock)
{
    internal static readonly TimeSpan Idle = TimeSpan.FromHours(8);
    internal static readonly TimeSpan Absolute = TimeSpan.FromHours(24);
    private static readonly TimeSpan RecoveryLifetime = TimeSpan.FromHours(1);

    internal async Task<bool> RegisterAsync(string displayName, string email, string password, CancellationToken cancellation)
    {
        var address = users.NormalizeEmail(email);
        var user = new PortalUser
        {
            Id = Guid.NewGuid().ToString("D"),
            DisplayName = displayName,
            DisplayNameSearch = PortalText.FoldSearch(displayName),
            Email = address,
            UserName = address,
            CreatedAt = clock.GetUtcNow().UtcDateTime
        };
        user.PasswordHash = passwords.HashPassword(user, password);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellation);
        try
        {
            var result = await users.CreateAsync(user);
            if (result.Errors.Any(error => error.Code is "DuplicateEmail" or "DuplicateUserName"))
                return false;
            if (!result.Succeeded || !(await users.AddToRoleAsync(user, "artist")).Succeeded)
                throw new InvalidOperationException("Identity could not create the artist account.");
            await transaction.CommitAsync(cancellation);
            return true;
        }
        catch (DbUpdateException error) when (error.InnerException is MySqlException { Number: 1062 })
        {
            return false;
        }
    }

    internal async Task<PortalUser?> ReadAccountAsync(string? normalizedEmail, CancellationToken cancellation) =>
        normalizedEmail is null ? null :
        await db.Users.AsNoTracking().SingleOrDefaultAsync(user => user.NormalizedEmail == normalizedEmail, cancellation);

    internal async Task<IssuedSession?> IssueSessionAsync(PortalUser verified, string? upgradedHash, byte[]? previousDigest,
        CancellationToken cancellation)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellation);
        var account = await LockUserAsync(verified.Id, cancellation);
        if (account is null || account.CredentialVersion != verified.CredentialVersion)
            return null;

        var locator = AuthTokens.NewToken();
        var encoded = AuthTokens.Encode(locator);
        // Read the role and build the ticket under the same user lock before changing any session.
        var principal = await SessionPrincipal.CreateAsync(users, principalFactory, account, encoded);
        if (principal is null)
            return null;

        if (upgradedHash is not null && account.PasswordHash == verified.PasswordHash)
            account.PasswordHash = upgradedHash;

        var now = clock.GetUtcNow().UtcDateTime;
        await RevokeAsync(previousDigest, cancellation);
        db.ActiveSessions.Add(new ActiveSession
        {
            SessionKeyDigest = SHA256.HashData(locator),
            UserId = account.Id,
            CredentialVersion = account.CredentialVersion,
            CreatedAt = now,
            LastSeenAt = now,
            IdleExpiresAt = now + Idle,
            AbsoluteExpiresAt = now + Absolute
        });
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        return new IssuedSession(account, encoded, principal);
    }

    internal async Task RevokeAsync(byte[]? digest, CancellationToken cancellation)
    {
        if (digest is not null)
            await db.ActiveSessions.Where(row => row.SessionKeyDigest == digest).ExecuteDeleteAsync(cancellation);
    }

    internal async Task<PortalUser?> ValidateSessionAsync(byte[] digest, CancellationToken cancellation)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var row = await (from session in db.ActiveSessions.AsNoTracking()
                         join user in db.Users.AsNoTracking() on session.UserId equals user.Id
                         where session.SessionKeyDigest == digest
                             && session.CredentialVersion == user.CredentialVersion
                             && session.IdleExpiresAt > now && session.AbsoluteExpiresAt > now
                         select new { session, user }).SingleOrDefaultAsync(cancellation);
        if (row is null)
            return null;
        // MySQL stores microseconds. Avoid same-timestamp writes and never shorten a newer touch.
        if (now - row.session.LastSeenAt > TimeSpan.FromTicks(10))
        {
            var idle = now + Idle < row.session.AbsoluteExpiresAt ? now + Idle : row.session.AbsoluteExpiresAt;
            var count = await db.ActiveSessions.Where(item => item.SessionKeyDigest == digest
                    && item.CredentialVersion == row.user.CredentialVersion
                    && item.IdleExpiresAt > now && item.AbsoluteExpiresAt > now && item.LastSeenAt < now)
                .ExecuteUpdateAsync(update => update.SetProperty(item => item.LastSeenAt, now)
                    .SetProperty(item => item.IdleExpiresAt, idle), cancellation);
            if (count == 0 && !await db.ActiveSessions.AnyAsync(item => item.SessionKeyDigest == digest
                    && item.CredentialVersion == row.user.CredentialVersion && item.IdleExpiresAt > now
                    && item.AbsoluteExpiresAt > now, cancellation))
                return null;
        }
        return row.user;
    }

    internal async Task<RecoveryDelivery?> CreateRecoveryAsync(string normalizedEmail, CancellationToken cancellation)
    {
        var snapshot = await ReadAccountAsync(normalizedEmail, cancellation);
        if (snapshot is null)
            return null;
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellation);
        var user = await LockUserAsync(snapshot.Id, cancellation);
        if (user is null || user.NormalizedEmail != normalizedEmail)
            return null;
        var now = clock.GetUtcNow().UtcDateTime;
        var raw = AuthTokens.NewToken();
        db.RecoveryTokens.Add(new RecoveryToken
        {
            TokenDigest = SHA256.HashData(raw),
            UserId = user.Id,
            CredentialVersion = user.CredentialVersion,
            CreatedAt = now,
            ExpiresAt = now + RecoveryLifetime
        });
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        return new RecoveryDelivery(user.Email!, AuthTokens.Encode(raw), now + RecoveryLifetime);
    }

    internal async Task<string?> ResetAsync(string normalizedEmail, byte[] digest, string newPassword, CancellationToken cancellation)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var snapshot = await (from candidate in db.RecoveryTokens.AsNoTracking()
                              join account in db.Users.AsNoTracking() on candidate.UserId equals account.Id
                              where candidate.TokenDigest == digest && account.NormalizedEmail == normalizedEmail
                                  && candidate.CredentialVersion == account.CredentialVersion
                                  && candidate.ConsumedAt == null && candidate.ExpiresAt > now
                              select account).SingleOrDefaultAsync(cancellation);
        if (snapshot is null)
            return null;
        var replacement = passwords.HashPassword(snapshot, newPassword);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellation);
        var user = await LockUserAsync(snapshot.Id, cancellation);
        if (user is null || user.NormalizedEmail != normalizedEmail
            || user.CredentialVersion != snapshot.CredentialVersion)
            return null;
        now = clock.GetUtcNow().UtcDateTime;
        var proof = await db.RecoveryTokens.SingleOrDefaultAsync(row => row.TokenDigest == digest
            && row.UserId == user.Id && row.CredentialVersion == user.CredentialVersion
            && row.ConsumedAt == null && row.ExpiresAt > now, cancellation);
        if (proof is null)
            return null;
        user.PasswordHash = replacement;
        user.CredentialVersion = checked(user.CredentialVersion + 1);
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        user.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        await db.SaveChangesAsync(cancellation);
        proof.ConsumedAt = now;
        await db.SaveChangesAsync(cancellation);
        await db.ActiveSessions.Where(row => row.UserId == user.Id).ExecuteDeleteAsync(cancellation);
        await db.RecoveryTokens.Where(row => row.UserId == user.Id && row.TokenDigest != digest)
            .ExecuteDeleteAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        return user.Id;
    }

    private async Task<PortalUser?> LockUserAsync(string userId, CancellationToken cancellation)
    {
        var locked = await db.Users.FromSqlInterpolated(
                $"SELECT * FROM AspNetUsers WHERE Id = {userId} FOR UPDATE")
            .ToListAsync(cancellation);
        return locked.SingleOrDefault();
    }
}
