using System.Data.Common;
using Afterform.Web.Auth;
using Afterform.Web.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace Afterform.IntegrationTests;

public sealed class AuthStateTests
{
    private const string OldPassword = "synthetic current credential";
    private const string NewPassword = "synthetic replacement credential";

    [Fact]
    public async Task ConcurrentRegistrationUsesRealUniqueIndexesAndCreatesOneArtist()
    {
        using var services = FoundationFixture.Services();
        var email = new string('İ', 225) + Guid.NewGuid().ToString("N")[..12] + "@x.test";
        await using var left = services.CreateAsyncScope();
        await using var right = services.CreateAsyncScope();
        var gate = Gate();
        var first = RegisterAfterAsync(left, email);
        var second = RegisterAfterAsync(right, email.Replace("@x.test", "@X.TEST", StringComparison.Ordinal));
        gate.SetResult();
        Assert.Equal(new[] { false, true }, (await Task.WhenAll(first, second)).Order().ToArray());

        await using var proof = services.CreateAsyncScope();
        var account = await State(proof).ReadAccountAsync(new PortalText().NormalizeEmail(email), CancellationToken.None);
        Assert.NotNull(account);
        var manager = proof.ServiceProvider.GetRequiredService<UserManager<PortalUser>>();
        Assert.Equal("artist", Assert.Single(await manager.GetRolesAsync(account)));
        Assert.True(account.NormalizedEmail!.Length > 256);

        async Task<bool> RegisterAfterAsync(AsyncServiceScope scope, string address)
        {
            await gate.Task.WaitAsync(CancellationToken.None);
            return await State(scope).RegisterAsync("Synthetic artist", address, OldPassword, CancellationToken.None);
        }
    }

    [Fact]
    public async Task ResetCommitsAfterVerificationAndBlocksOldLoginBeforeIssuance()
    {
        using var services = FoundationFixture.Services();
        var ct = CancellationToken.None;
        var email = await CreateAccountAsync(services);
        var recovery = await CreateRecoveryAsync(services, email);
        var verified = Gate();
        var resume = Gate();

        async Task<IssuedSession?> StagedLoginAsync()
        {
            await using var login = services.CreateAsyncScope();
            var state = State(login);
            var snapshot = await state.ReadAccountAsync(email, ct);
            Assert.Equal(PasswordVerificationResult.Success, login.ServiceProvider.GetRequiredService<PasswordRecords>()
                .VerifyLogin(snapshot, OldPassword));
            verified.SetResult();
            await resume.Task.WaitAsync(ct);
            return await state.IssueSessionAsync(snapshot!, null, null, ct);
        }

        var request = StagedLoginAsync();
        try
        {
            await verified.Task.WaitAsync(TimeSpan.FromSeconds(10), ct);
            Assert.True(await ResetAsync(services, email, recovery));
        }
        finally
        {
            resume.TrySetResult();
        }
        Assert.Null(await request);
        await using var end = services.CreateAsyncScope();
        var current = (await State(end).ReadAccountAsync(email, ct))!;
        Assert.Equal(2, current.CredentialVersion);
        var passwords = end.ServiceProvider.GetRequiredService<PasswordRecords>();
        Assert.Equal(PasswordVerificationResult.Failed, passwords.VerifyLogin(current, OldPassword));
        Assert.Equal(PasswordVerificationResult.Success, passwords.VerifyLogin(current, NewPassword));
        Assert.False(await Db(end).ActiveSessions.AnyAsync(item => item.UserId == current.Id, ct));
    }

    [Fact]
    public async Task ResetRevokesAlreadyCommittedLoginBeforeItsLocatorIsDelivered()
    {
        using var services = FoundationFixture.Services();
        var ct = CancellationToken.None;
        var email = await CreateAccountAsync(services);
        var recovery = await CreateRecoveryAsync(services, email);
        var concurrentProof = await CreateRecoveryAsync(services, email);

        var committed = Gate();
        var deliver = Gate();
        async Task<IssuedSession> SignInBeforeDeliveryAsync()
        {
            await using var scope = services.CreateAsyncScope();
            var state = State(scope);
            var snapshot = (await state.ReadAccountAsync(email, ct))!;
            Assert.Equal(PasswordVerificationResult.Success, scope.ServiceProvider.GetRequiredService<PasswordRecords>()
                .VerifyLogin(snapshot, OldPassword));
            var issued = await state.IssueSessionAsync(snapshot, null, null, ct);
            Assert.NotNull(issued);
            committed.SetResult();
            await deliver.Task.WaitAsync(ct);
            return issued;
        }

        var delayed = SignInBeforeDeliveryAsync();
        try
        {
            await committed.Task.WaitAsync(TimeSpan.FromSeconds(10), ct);
            await using var before = services.CreateAsyncScope();
            var user = (await State(before).ReadAccountAsync(email, ct))!;
            Assert.Single(await Db(before).ActiveSessions.Where(session => session.UserId == user.Id).ToListAsync(ct));
            Assert.True(await ResetAsync(services, email, recovery));
        }
        finally
        {
            deliver.TrySetResult();
        }
        var old = await delayed;
        await using var end = services.CreateAsyncScope();
        Assert.Null(await State(end).ValidateSessionAsync(AuthTokens.Digest(old.Locator)!, ct));
        Assert.False(await ResetAsync(services, email, concurrentProof));
        Assert.False(await ResetAsync(services, email, recovery));
        var proofs = await Db(end).RecoveryTokens.Where(row => row.UserId == old.User.Id).ToListAsync(ct);
        Assert.NotNull(Assert.Single(proofs).ConsumedAt);
    }

    [Fact]
    public async Task RoleChangedAfterCredentialVerificationIsReadUnderIssuanceLock()
    {
        using var fixture = FoundationFixture.Services();
        var email = await CreateAccountAsync(fixture);
        var priorEmail = await CreateAccountAsync(fixture);
        await using var setup = fixture.CreateAsyncScope();
        var priorState = State(setup);
        var priorUser = (await priorState.ReadAccountAsync(priorEmail, CancellationToken.None))!;
        var prior = (await priorState.IssueSessionAsync(priorUser, null, null, CancellationToken.None))!;
        var priorDigest = AuthTokens.Digest(prior.Locator)!;
        var verified = Gate();
        var resume = Gate();

        async Task<IssuedSession?> LoginAsync()
        {
            await using var scope = fixture.CreateAsyncScope();
            var state = State(scope);
            var snapshot = (await state.ReadAccountAsync(email, CancellationToken.None))!;
            var passwords = scope.ServiceProvider.GetRequiredService<PasswordRecords>();
            Assert.Equal(PasswordVerificationResult.Success, passwords.VerifyLogin(snapshot, OldPassword));
            verified.SetResult();
            await resume.Task.WaitAsync(TimeSpan.FromSeconds(10));
            return await state.IssueSessionAsync(snapshot, null, priorDigest, CancellationToken.None);
        }

        var pending = LoginAsync();
        try
        {
            await verified.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await using var provision = fixture.CreateAsyncScope();
            var manager = provision.ServiceProvider.GetRequiredService<UserManager<PortalUser>>();
            var user = (await manager.FindByEmailAsync(email))!;
            Assert.True((await manager.AddToRoleAsync(user, "admin")).Succeeded);
        }
        finally
        {
            resume.TrySetResult();
        }
        Assert.Null(await pending);
        await using var proof = fixture.CreateAsyncScope();
        var changed = (await State(proof).ReadAccountAsync(email, CancellationToken.None))!;
        Assert.Equal(1, changed.CredentialVersion);
        Assert.False(await Db(proof).ActiveSessions.AnyAsync(row => row.UserId == changed.Id));
        Assert.NotNull(await State(proof).ValidateSessionAsync(priorDigest, CancellationToken.None));
    }

    [Fact]
    public async Task InvalidRecoveryProofUsesTheSameSingleMySqlStatementForKnownAndUnknownAddresses()
    {
        using var fixture = FoundationFixture.Services();
        var known = await CreateAccountAsync(fixture);
        var unknown = Guid.NewGuid().ToString("N") + "@example.invalid";
        var absentProof = AuthTokens.NewToken();
        var recorder = new ReadShape();
        using var traced = FoundationFixture.Services(interceptor: recorder);

        await using (var first = traced.CreateAsyncScope())
            Assert.Null(await State(first).ResetAsync(known, absentProof, NewPassword, CancellationToken.None));
        var expected = Assert.Single(recorder.Statements);
        Assert.Contains("RecoveryTokens", expected, StringComparison.Ordinal);
        Assert.Contains("AspNetUsers", expected, StringComparison.Ordinal);
        recorder.Statements.Clear();
        await using (var second = traced.CreateAsyncScope())
            Assert.Null(await State(second).ResetAsync(unknown, absentProof, NewPassword, CancellationToken.None));
        Assert.Equal(expected, Assert.Single(recorder.Statements));
    }

    private sealed class ReadShape : DbCommandInterceptor
    {
        internal List<string> Statements { get; } = [];

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
            CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            Statements.Add(command.CommandText);
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }
    }

    [Fact]
    public async Task ConcurrentRecoveryAllowsOneConsumerAtMost()
    {
        using var services = FoundationFixture.Services();
        var email = await CreateAccountAsync(services);
        var recovery = await CreateRecoveryAsync(services, email);
        var start = Gate();
        async Task<bool> RunAsync()
        {
            await start.Task.WaitAsync(CancellationToken.None);
            return await ResetAsync(services, email, recovery);
        }
        var left = RunAsync();
        var right = RunAsync();
        start.SetResult();
        Assert.Equal(new[] { false, true }, (await Task.WhenAll(left, right)).Order().ToArray());
    }

    [Theory]
    [InlineData("AspNetUsers")]
    [InlineData("RecoveryTokens")]
    public async Task WriteFailureRollsBackVersionPasswordProofAndSession(string table)
    {
        using var fixture = FoundationFixture.Services();
        var ct = CancellationToken.None;
        var email = await CreateAccountAsync(fixture);
        var proof = await CreateRecoveryAsync(fixture, email);
        await using var setup = fixture.CreateAsyncScope();
        var user = (await State(setup).ReadAccountAsync(email, ct))!;
        var issued = (await State(setup).IssueSessionAsync(user, null, null, ct))!;
        var injected = new FailUpdate(table);
        using var broken = FoundationFixture.Services(interceptor: injected);
        await Assert.ThrowsAsync<DbUpdateException>(() => ResetAsync(broken, email, proof));
        Assert.True(injected.Observed);
        await using var verify = fixture.CreateAsyncScope();
        var account = (await State(verify).ReadAccountAsync(email, ct))!;
        Assert.Equal(user.PasswordHash, account.PasswordHash);
        Assert.Equal(1, account.CredentialVersion);
        Assert.Null((await Db(verify).RecoveryTokens.SingleAsync(row => row.UserId == account.Id, ct)).ConsumedAt);
        Assert.NotNull(await State(verify).ValidateSessionAsync(AuthTokens.Digest(issued.Locator)!, ct));
        Assert.True(await ResetAsync(fixture, email, proof));
    }

    [Fact]
    public async Task IdleAndRecoveryExpireAtBoundaryAndSlidingCannotExceedAbsoluteCap()
    {
        var clock = new TestClock();
        using var fixture = FoundationFixture.Services(clock);
        var ct = CancellationToken.None;
        var email = await CreateAccountAsync(fixture);
        var recovery = await CreateRecoveryAsync(fixture, email);
        await using var setup = fixture.CreateAsyncScope();
        var user = (await State(setup).ReadAccountAsync(email, ct))!;
        var first = (await State(setup).IssueSessionAsync(user, null, null, ct))!;
        var second = (await State(setup).IssueSessionAsync(user, null, null, ct))!;
        var firstKey = AuthTokens.Digest(first.Locator)!;
        var secondKey = AuthTokens.Digest(second.Locator)!;
        clock.Advance(TimeSpan.FromHours(1));
        Assert.False(await ResetAsync(fixture, email, recovery));
        clock.Advance(TimeSpan.FromHours(6));
        await using var verify = fixture.CreateAsyncScope();
        var state = State(verify);
        Assert.NotNull(await state.ValidateSessionAsync(firstKey, ct));
        clock.Advance(TimeSpan.FromHours(1));
        Assert.Null(await state.ValidateSessionAsync(secondKey, ct));
        Assert.NotNull(await state.ValidateSessionAsync(firstKey, ct));
        for (var n = 0; n < 2; n++)
        {
            clock.Advance(TimeSpan.FromHours(7));
            Assert.NotNull(await state.ValidateSessionAsync(firstKey, ct));
        }
        clock.Advance(TimeSpan.FromHours(2));
        Assert.Null(await state.ValidateSessionAsync(firstKey, ct));
    }

    private static async Task<string> CreateAccountAsync(ServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var email = Guid.NewGuid().ToString("N") + "@test.example.invalid";
        Assert.True(await State(scope).RegisterAsync("Synthetic artist", email, OldPassword, CancellationToken.None));
        return email;
    }

    private static async Task<RecoveryDelivery> CreateRecoveryAsync(ServiceProvider services, string email)
    {
        await using var scope = services.CreateAsyncScope();
        return (await State(scope).CreateRecoveryAsync(email, CancellationToken.None))!;
    }

    private static async Task<bool> ResetAsync(ServiceProvider services, string email, RecoveryDelivery proof)
    {
        await using var scope = services.CreateAsyncScope();
        var ct = CancellationToken.None;
        return await State(scope).ResetAsync(email, AuthTokens.Digest(proof.Token)!, NewPassword, ct) is not null;
    }

    private static AuthState State(AsyncServiceScope scope) => scope.ServiceProvider.GetRequiredService<AuthState>();
    private static PortalDbContext Db(AsyncServiceScope scope) => scope.ServiceProvider.GetRequiredService<PortalDbContext>();
    private static TaskCompletionSource Gate() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    private sealed class TestClock : TimeProvider
    {
        private DateTimeOffset now = new(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => now;
        internal void Advance(TimeSpan elapsed) => now += elapsed;
    }

    private sealed class FailUpdate(string table) : DbCommandInterceptor
    {
        internal bool Observed { get; private set; }

        private void Inspect(DbCommand command)
        {
            if (command.CommandText.Contains("UPDATE `" + table + "`", StringComparison.Ordinal))
            {
                Observed = true;
                throw new InvalidOperationException("Synthetic persistence failure.");
            }
        }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
            CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            Inspect(command);
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }

        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command,
            CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            Inspect(command);
            return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
        }
    }
}
