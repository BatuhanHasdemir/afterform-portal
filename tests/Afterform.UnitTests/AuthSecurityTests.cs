using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Afterform.Web.Auth;
using Afterform.Web.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;

namespace Afterform.UnitTests;

public sealed class AuthSecurityTests
{
    [Fact]
    public void IdentityV3HasExpectedParametersAndMatchesPlatformVector()
    {
        var hasher = new PasswordRecords();
        var account = new PortalUser();
        const string password = " Ğİ🗝 two spaces  ";
        var stored = hasher.HashPassword(account, password);
        var data = Convert.FromBase64String(stored);
        Assert.Equal(61, data.Length);
        Assert.Equal(1, data[0]);
        Assert.Equal(2u, BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(1)));
        Assert.Equal(220_000u, BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(5)));
        Assert.Equal(16u, BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(9)));
        var expected = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password), data.AsSpan(13, 16),
            220_000, HashAlgorithmName.SHA512, 32);
        Assert.Equal(expected, data[29..]);
        Assert.False(data.AsSpan(13, 16).SequenceEqual(Convert.FromBase64String(hasher.HashPassword(account, password)).AsSpan(13, 16)));
        Assert.Equal(PasswordVerificationResult.Success, hasher.VerifyHashedPassword(account, stored, password));
        Assert.Equal(PasswordVerificationResult.Failed, hasher.VerifyHashedPassword(account, stored, password.Trim()));
    }

    [Fact]
    public void FormatAndWorkAreBoundedAndAllowlistedForUpgrade()
    {
        var old = new PasswordRecords();
        const string password = "test fixture password";
        var user = new PortalUser();
        var encoded = old.HashPassword(user, password);
        var upgraded = new PasswordRecords(230_000, 220_000);
        Assert.Equal(PasswordVerificationResult.SuccessRehashNeeded, upgraded.VerifyHashedPassword(user, encoded, password));
        var newRecord = upgraded.HashPassword(user, password);
        Assert.Equal(PasswordVerificationResult.Success, upgraded.VerifyHashedPassword(user, newRecord, password));
        Assert.Equal(PasswordVerificationResult.Failed, old.VerifyHashedPassword(user, newRecord, password));
        var bytes = Convert.FromBase64String(encoded);
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(5), uint.MaxValue);
        Assert.Equal(PasswordVerificationResult.Failed, old.VerifyHashedPassword(user, Convert.ToBase64String(bytes), password));
        Assert.Equal(PasswordVerificationResult.Failed, old.VerifyHashedPassword(user, "bad base64", password));
        Assert.Equal(PasswordVerificationResult.Failed, old.VerifyHashedPassword(user, encoded, new string('x', 129)));
        Assert.Equal(PasswordVerificationResult.Failed, old.VerifyLogin(null, password));
    }

    [Fact]
    public void SignedPairIsStableAcrossTabsAndRestartsAndBoundToScopeAndSession()
    {
        var clock = new TestClock();
        var key = Key(1);
        var protocol = new CsrfProtection(new CsrfKeyRing(key), clock);
        var session = AuthTokens.NewToken();
        var issued = protocol.Issue(null, session);
        Assert.Equal(issued, protocol.Issue(issued.Pair, session));
        Assert.True(new CsrfProtection(new CsrfKeyRing(key), clock).Validate(issued.Pair, issued.Token, session));
        Assert.False(protocol.Validate(issued.Pair, issued.Token, null));
        Assert.False(protocol.Validate(issued.Pair, issued.Token, AuthTokens.NewToken()));
        Assert.False(protocol.Validate(null, issued.Token, session));
        Assert.False(protocol.Validate(issued.Pair, null, session));
        Assert.False(protocol.Validate(issued.Pair, protocol.Issue(null, session).Token, session));
        Assert.False(protocol.Validate(issued.Pair, issued.Token + "=", session));
        var guest = protocol.Issue(null, null);
        Assert.False(protocol.Validate(guest.Pair, guest.Token, session));
    }

    [Fact]
    public void CsrfAuthenticatesPairTimeAndEnforcesExactExpiryAndKeyRetirement()
    {
        var clock = new TestClock();
        var old = Key(1);
        var start = new CsrfProtection(new CsrfKeyRing(old), clock);
        var issued = start.Issue(null, null);
        var pair = Convert.FromBase64String(issued.Pair.Replace('-', '+').Replace('_', '/') + "==");
        var token = AuthTokens.Decode(issued.Token, 50)!;
        pair[9] ^= 1;
        token[9] ^= 1;
        Assert.False(start.Validate(AuthTokens.Encode(pair), AuthTokens.Encode(token), null));

        var retirement = clock.GetUtcNow().AddMinutes(10).ToUnixTimeSeconds();
        var nextKey = Key(2);
        var rotated = new CsrfProtection(new CsrfKeyRing(nextKey, old with { RetireAt = retirement }), clock);
        Assert.True(rotated.Validate(issued.Pair, issued.Token, null));
        Assert.NotEqual(issued.Pair, rotated.Issue(issued.Pair, null).Pair);
        Assert.False(new CsrfProtection(new CsrfKeyRing(nextKey), clock).Validate(issued.Pair, issued.Token, null));
        clock.Advance(TimeSpan.FromMinutes(10));
        Assert.False(rotated.Validate(issued.Pair, issued.Token, null));
        clock.Advance(TimeSpan.FromMinutes(50) - TimeSpan.FromSeconds(1));
        Assert.True(start.Validate(issued.Pair, issued.Token, null));
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.False(start.Validate(issued.Pair, issued.Token, null));
        Assert.NotEqual(issued.Pair, start.Issue(issued.Pair, null).Pair);
    }

    [Fact]
    public void AuthenticatedPairRejectsUnknownKeyAndTamperedAgeAndExpiresExactly()
    {
        var clock = new TestClock();
        var protocol = new CsrfProtection(new CsrfKeyRing(Key(1)), clock);
        var binding = AuthTokens.NewToken();
        var issued = protocol.Issue(null, binding);
        var differentKey = new CsrfProtection(new CsrfKeyRing(Key(2)), clock);
        Assert.False(differentKey.Validate(issued.Pair, issued.Token, binding));

        var pair = AuthTokens.Decode(issued.Pair, 82)!;
        var token = AuthTokens.Decode(issued.Token, 50)!;
        var earlier = clock.GetUtcNow().ToUnixTimeSeconds() - 1;
        foreach (var value in new[] { pair, token })
        {
            BinaryPrimitives.WriteInt64BigEndian(value.AsSpan(2, 8), earlier);
            BinaryPrimitives.WriteInt64BigEndian(value.AsSpan(10, 8), earlier + CsrfProtection.PairLifetimeSeconds);
        }
        Assert.False(protocol.Validate(AuthTokens.Encode(pair), AuthTokens.Encode(token), binding));
        clock.Advance(TimeSpan.FromSeconds(CsrfProtection.PairLifetimeSeconds - 1));
        Assert.True(protocol.Validate(issued.Pair, issued.Token, binding));
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.False(protocol.Validate(issued.Pair, issued.Token, binding));
    }

    [Fact]
    public void CsrfRejectsFuturePairAndMatchesIndependentHmacInput()
    {
        var clock = new TestClock();
        var key = Key(1);
        var protocol = new CsrfProtection(new CsrfKeyRing(key), clock);
        var data = protocol.Issue(null, null);
        var pair = AuthTokens.Decode(data.Pair, 82)!;
        var token = AuthTokens.Decode(data.Token, 50)!;
        var domain = "AF-CSRF-TOKEN"u8.ToArray();
        var message = new[] { (byte)domain.Length }.Concat(domain).Concat(pair.Take(50)).Concat(new byte[33]).ToArray();
        Assert.Equal(HMACSHA256.HashData(key.Material, message), token[18..]);
        clock.Advance(TimeSpan.FromSeconds(-1));
        Assert.False(protocol.Validate(data.Pair, data.Token, null));
    }

    [Fact]
    public void ThrottleWindowsHaveExactLimitsAndIndependentKeys()
    {
        var clock = new TestClock();
        var limiter = new AuthThrottle(clock);
        var key = limiter.AccountKey("known@example.invalid");
        Assert.NotEqual(key, limiter.AccountKey("unknown@example.invalid"));
        for (var n = 0; n < 10; n++) Assert.Null(limiter.LoginIp("127.0.0.1"));
        Assert.Equal(60, limiter.LoginIp("127.0.0.1"));
        for (var n = 0; n < 5; n++) Assert.Null(limiter.RecoveryIp("127.0.0.1"));
        Assert.Equal(900, limiter.RecoveryIp("127.0.0.1"));
        for (var n = 0; n < 4; n++) Assert.Null(limiter.LoginFailed(key));
        Assert.Equal(900, limiter.LoginFailed(key));
        Assert.Equal(900, limiter.Locked(key));
        clock.Advance(TimeSpan.FromMinutes(1));
        Assert.Null(limiter.LoginIp("127.0.0.1"));
        Assert.Equal(840, limiter.Locked(key));
        limiter.LoginSucceeded(key);
        Assert.Null(limiter.Locked(key));
        clock.Advance(TimeSpan.FromMinutes(14));
        Assert.Null(limiter.RecoveryIp("127.0.0.1"));
    }

    [Fact]
    public async Task ParserUsesUtf8ScalarStringsAndEcmaTrim()
    {
        var data = await ReadAsync("""{"displayName":" \uFEFF🎵 ","extra":false,"email":"user@example.invalid"}""");
        Assert.Equal("🎵", data!.Validated("displayName", 2, 60));
        Assert.Equal("user@example.invalid", data.Validated("email", 1, 254, email: true));
        Assert.Empty(data.Fields);
        Assert.Null(await ReadAsync("""{"unexpected":"\uD800"}"""));
        Assert.Null(await ReadAsync("""{"\uDC00":1}"""));
        Assert.Null(await ReadAsync("{}", "application/json; charset=utf-16le"));
        Assert.Null(await ReadAsync("{"));
    }

    [Fact]
    public void InvalidSecretConfigurationRedactsPathsAndRejectsNonLocalMailSink()
    {
        const string marker = "private-config-marker";
        var secretPath = Path.Combine(Path.GetTempPath(), marker, "missing.txt");
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Security:CsrfKeyFile"] = secretPath,
            ["Security:PublicOrigin"] = "https://example.invalid/",
            ["Security:LocalRecoverySink"] = Path.GetDirectoryName(secretPath)
        }).Build();
        var keyFault = Assert.Throws<Afterform.Web.FoundationConfigurationException>(() => CsrfKeyRing.Read(config, new TestClock()));
        Assert.DoesNotContain(marker, keyFault.Message, StringComparison.Ordinal);
        var sinkFault = Assert.Throws<Afterform.Web.FoundationConfigurationException>(() =>
            RecoveryConfiguration.Read(config, local: false, Path.GetTempPath()));
        Assert.DoesNotContain(marker, sinkFault.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void CanonicalTokenRejectsOtherLengthsAndCookieNameFollowsTransport()
    {
        var token = AuthTokens.NewToken();
        var text = AuthTokens.Encode(token);
        Assert.Equal(43, text.Length);
        Assert.Equal(SHA256.HashData(token), AuthTokens.Digest(text));
        Assert.Null(AuthTokens.Digest(text + "="));
        Assert.Null(AuthTokens.Digest("@" + text[1..]));
        var ctx = new DefaultHttpContext();
        ctx.Request.Scheme = "http";
        Assert.Equal("af_session", HostCookieManager.Name(ctx, "af_session"));
        ctx.Request.Scheme = "https";
        Assert.Equal("__Host-af_session", HostCookieManager.Name(ctx, "af_session"));
    }

    private static async Task<AuthInput?> ReadAsync(string json, string contentType = "application/json; charset=utf-8")
    {
        var request = new DefaultHttpContext().Request;
        request.ContentType = contentType;
        request.Body = new MemoryStream(Encoding.UTF8.GetBytes(json));
        return await AuthInput.ReadAsync(request);
    }

    private static CsrfKey Key(byte id) => new(id, RandomNumberGenerator.GetBytes(32));

    private sealed class TestClock : TimeProvider
    {
        private DateTimeOffset now = new(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => now;
        internal void Advance(TimeSpan elapsed) => now += elapsed;
    }
}
