using System.Security.Cryptography;
using Microsoft.AspNetCore.WebUtilities;

namespace Afterform.Web.Auth;

internal static class AuthTokens
{
    internal const int TokenSize = 32;
    internal static byte[] NewToken() => RandomNumberGenerator.GetBytes(TokenSize);
    internal static string Encode(ReadOnlySpan<byte> value) => WebEncoders.Base64UrlEncode(value);

    internal static byte[]? Decode(string? text, int size)
    {
        if (text is null || text.Length != (size * 8 + 5) / 6)
            return null;
        try
        {
            var bytes = WebEncoders.Base64UrlDecode(text);
            return bytes.Length == size && Encode(bytes) == text ? bytes : null;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    internal static byte[]? Digest(string? text) =>
        Decode(text, TokenSize) is { } token ? SHA256.HashData(token) : null;
}
