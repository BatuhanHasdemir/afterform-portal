using System.Buffers.Binary;
using System.Security.Cryptography;
using Afterform.Web.Data;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Afterform.Web.Auth;

internal sealed class PasswordRecords : IPasswordHasher<PortalUser>
{
    internal const int Iterations = 220_000;
    private const int RecordSize = 13 + 16 + 32;
    private readonly PasswordHasher<PortalUser> hasher;
    private readonly string dummyRecord;
    private readonly PortalUser dummyUser = new();

    public PasswordRecords() : this(Iterations, Iterations) { }

    internal PasswordRecords(int iterations, int oldestAccepted)
    {
        if (oldestAccepted < Iterations || iterations < oldestAccepted || iterations > 440_000)
            throw new ArgumentOutOfRangeException(nameof(iterations));
        CurrentIterations = iterations;
        OldestAccepted = oldestAccepted;
        hasher = new(Options.Create(new PasswordHasherOptions
        {
            CompatibilityMode = PasswordHasherCompatibilityMode.IdentityV3,
            IterationCount = iterations
        }));
        dummyRecord = hasher.HashPassword(dummyUser, AuthTokens.Encode(RandomNumberGenerator.GetBytes(32)));
    }

    private int CurrentIterations { get; }
    private int OldestAccepted { get; }

    public string HashPassword(PortalUser user, string password) => hasher.HashPassword(user, password);

    public PasswordVerificationResult VerifyHashedPassword(PortalUser user, string hashedPassword, string providedPassword)
    {
        if (providedPassword.Length is < 1 or > 128 || !HasSupportedParameters(hashedPassword))
            return PasswordVerificationResult.Failed;
        return hasher.VerifyHashedPassword(user, hashedPassword, providedPassword);
    }

    internal PasswordVerificationResult VerifyLogin(PortalUser? user, string password)
    {
        if (password.Length <= 128 && user?.PasswordHash is { } stored && HasSupportedParameters(stored))
            return VerifyHashedPassword(user, stored, password);
        _ = hasher.VerifyHashedPassword(dummyUser, dummyRecord, password.Length <= 128 ? password : "oversized input");
        return PasswordVerificationResult.Failed;
    }

    private bool HasSupportedParameters(string encoded)
    {
        Span<byte> record = stackalloc byte[RecordSize];
        if (encoded.Length != 84 || !Convert.TryFromBase64String(encoded, record, out var count) || count != RecordSize)
            return false;
        var iterations = BinaryPrimitives.ReadUInt32BigEndian(record[5..9]);
        return record[0] == 1
            && BinaryPrimitives.ReadUInt32BigEndian(record[1..5]) == (uint)KeyDerivationPrf.HMACSHA512
            && (iterations == CurrentIterations || iterations == OldestAccepted)
            && BinaryPrimitives.ReadUInt32BigEndian(record[9..13]) == 16;
    }
}
