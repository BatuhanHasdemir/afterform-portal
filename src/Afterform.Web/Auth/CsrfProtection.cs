using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Afterform.Web.Auth;

internal sealed record CsrfKey(byte Id, byte[] Material, long? RetireAt = null);

internal sealed class CsrfKeyRing(CsrfKey current, CsrfKey? previous = null)
{
    internal CsrfKey Current { get; } = current;

    internal CsrfKey? Find(byte id, long now) =>
        id == Current.Id ? Current : previous is { } old && old.Id == id && old.RetireAt > now ? old : null;

    internal static CsrfKeyRing Read(IConfiguration config, TimeProvider clock)
    {
        var rawId = config["Security:CsrfKeyId"] ?? "1";
        var path = config["Security:CsrfKeyFile"];
        var previousPath = config["Security:CsrfPreviousKeyFile"];
        if (!byte.TryParse(rawId, out var id) || id == 0 || !Path.IsPathFullyQualified(path ?? ""))
            throw new FoundationConfigurationException("Security CSRF key configuration is invalid.");
        var current = new CsrfKey(id, ReadMaterial(path!));
        if (previousPath is null)
            return new CsrfKeyRing(current);
        var now = clock.GetUtcNow().ToUnixTimeSeconds();
        if (!Path.IsPathFullyQualified(previousPath)
            || !byte.TryParse(config["Security:CsrfPreviousKeyId"], out var previousId)
            || previousId == 0 || previousId == id
            || !long.TryParse(config["Security:CsrfPreviousRetireAt"], out var retireAt)
            || retireAt > now + CsrfProtection.PairLifetimeSeconds || retireAt <= 0)
            throw new FoundationConfigurationException("Security previous CSRF key configuration is invalid.");
        var old = ReadMaterial(previousPath);
        if (CryptographicOperations.FixedTimeEquals(current.Material, old))
            throw new FoundationConfigurationException("Security CSRF rollover requires distinct keys.");
        return new CsrfKeyRing(current, new CsrfKey(previousId, old, retireAt));
    }

    private static byte[] ReadMaterial(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            if (stream.Length == 64)
            {
                Span<byte> encoded = stackalloc byte[64];
                stream.ReadExactly(encoded);
                return Convert.FromHexString(System.Text.Encoding.ASCII.GetString(encoded));
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or FormatException) { }
        throw new FoundationConfigurationException("Security CSRF key file is unreadable or invalid.");
    }
}

internal sealed class CsrfProtection(CsrfKeyRing keys, TimeProvider clock)
{
    internal const int PairLifetimeSeconds = 3600;
    private const int MetadataSize = 18;
    private const int SignedSize = MetadataSize + AuthTokens.TokenSize;
    private const int PairSize = SignedSize + 32;
    private const int TokenSize = MetadataSize + 32;

    internal (string Pair, string Token) Issue(string? existingPair, byte[]? session)
    {
        var now = clock.GetUtcNow().ToUnixTimeSeconds();
        var pair = ReadPair(existingPair, session, now);
        if (pair is null || pair[1] != keys.Current.Id)
        {
            pair = new byte[PairSize];
            pair[0] = 1;
            pair[1] = keys.Current.Id;
            BinaryPrimitives.WriteInt64BigEndian(pair.AsSpan(2, 8), now);
            BinaryPrimitives.WriteInt64BigEndian(pair.AsSpan(10, 8), now + PairLifetimeSeconds);
            RandomNumberGenerator.Fill(pair.AsSpan(MetadataSize, AuthTokens.TokenSize));
            Mac("AF-CSRF-PAIR"u8, pair.AsSpan(0, SignedSize), session, keys.Current, pair.AsSpan(SignedSize));
        }
        Span<byte> token = stackalloc byte[TokenSize];
        pair.AsSpan(0, MetadataSize).CopyTo(token);
        Mac("AF-CSRF-TOKEN"u8, pair.AsSpan(0, SignedSize), session, keys.Current, token[MetadataSize..]);
        return (AuthTokens.Encode(pair), AuthTokens.Encode(token));
    }

    internal bool Validate(string? encodedPair, string? encodedToken, byte[]? session)
    {
        var now = clock.GetUtcNow().ToUnixTimeSeconds();
        var token = AuthTokens.Decode(encodedToken, TokenSize);
        var pair = ReadPair(encodedPair, session, now);
        if (pair is null || token is null || !token.AsSpan(0, MetadataSize).SequenceEqual(pair.AsSpan(0, MetadataSize)))
            return false;
        Span<byte> expected = stackalloc byte[32];
        Mac("AF-CSRF-TOKEN"u8, pair.AsSpan(0, SignedSize), session, keys.Find(pair[1], now)!, expected);
        return CryptographicOperations.FixedTimeEquals(token.AsSpan(MetadataSize), expected);
    }

    private byte[]? ReadPair(string? text, byte[]? session, long now)
    {
        var pair = AuthTokens.Decode(text, PairSize);
        if (pair is null || pair[0] != 1 || keys.Find(pair[1], now) is not { } key)
            return null;
        var created = BinaryPrimitives.ReadInt64BigEndian(pair.AsSpan(2, 8));
        var expires = BinaryPrimitives.ReadInt64BigEndian(pair.AsSpan(10, 8));
        if (created <= 0 || created > now || created <= now - PairLifetimeSeconds || expires != created + PairLifetimeSeconds)
            return null;
        Span<byte> expected = stackalloc byte[32];
        Mac("AF-CSRF-PAIR"u8, pair.AsSpan(0, SignedSize), session, key, expected);
        return CryptographicOperations.FixedTimeEquals(pair.AsSpan(SignedSize), expected) ? pair : null;
    }

    private static void Mac(ReadOnlySpan<byte> domain, ReadOnlySpan<byte> payload, byte[]? session,
        CsrfKey key, Span<byte> result)
    {
        Span<byte> input = stackalloc byte[1 + domain.Length + payload.Length + 1 + AuthTokens.TokenSize];
        input.Clear();
        input[0] = (byte)domain.Length;
        domain.CopyTo(input[1..]);
        payload.CopyTo(input[(1 + domain.Length)..]);
        if (session is not null)
        {
            input[^(AuthTokens.TokenSize + 1)] = 1;
            session.CopyTo(input[^AuthTokens.TokenSize..]);
        }
        HMACSHA256.HashData(key.Material, input, result);
    }
}
