using System.Buffers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Afterform.Web.Data;
using Microsoft.Net.Http.Headers;

namespace Afterform.Web.Auth;

internal sealed class AuthInput(JsonElement value)
{
    private const int Limit = 16 * 1024;
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);
    private static readonly Regex Address = new(
        @"\A[^\u0009-\u000D\u0020\u00A0\u1680\u2000-\u200A\u2028\u2029\u202F\u205F\u3000\uFEFF@]+@[^\u0009-\u000D\u0020\u00A0\u1680\u2000-\u200A\u2028\u2029\u202F\u205F\u3000\uFEFF@]+\.[^\u0009-\u000D\u0020\u00A0\u1680\u2000-\u200A\u2028\u2029\u202F\u205F\u3000\uFEFF@]+\z",
        RegexOptions.NonBacktracking | RegexOptions.CultureInvariant);

    internal Dictionary<string, string[]> Fields { get; } = new(StringComparer.Ordinal);
    internal static AuthInput Empty => new(default);

    internal static async Task<AuthInput?> ReadAsync(HttpRequest request)
    {
        if (!MediaTypeHeaderValue.TryParse(request.ContentType, out var type)
            || !string.Equals(type.MediaType.Value, "application/json", StringComparison.OrdinalIgnoreCase))
            return Empty;
        if ((type.Charset.HasValue
                && !string.Equals(HeaderUtilities.RemoveQuotes(type.Charset).Value, "utf-8", StringComparison.OrdinalIgnoreCase))
            || request.ContentLength > Limit)
            return null;

        var buffer = ArrayPool<byte>.Shared.Rent(Limit + 1);
        try
        {
            var read = await request.Body.ReadAtLeastAsync(buffer.AsMemory(0, Limit + 1), Limit + 1,
                false, request.HttpContext.RequestAborted);
            if (read == 0) return Empty;
            if (read > Limit) return null;
            var start = buffer.AsSpan(0, read).StartsWith(new byte[] { 0xef, 0xbb, 0xbf }) ? 3 : 0;
            _ = StrictUtf8.GetCharCount(buffer.AsSpan(start, read - start));
            using var document = JsonDocument.Parse(buffer.AsMemory(start, read - start), new JsonDocumentOptions { MaxDepth = 64 });
            if (document.RootElement.ValueKind is not (JsonValueKind.Object or JsonValueKind.Array))
                return null;
            ValidateDecodedStrings(document.RootElement);
            return new AuthInput(document.RootElement.Clone());
        }
        catch (Exception error) when (error is JsonException or DecoderFallbackException or InvalidOperationException
                or BadHttpRequestException)
        {
            return null;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer, clearArray: true);
        }
    }

    internal string? Text(string name) =>
        Property(name) is { ValueKind: JsonValueKind.String } element ? element.GetString() : null;

    internal string? RequiredLogin(string name, bool trim)
    {
        var raw = Text(name);
        var text = raw is null || !trim ? raw : PortalText.TrimLikeEcmaScript(raw);
        if (string.IsNullOrEmpty(text))
            Fields[name] = ["required"];
        return text;
    }

    internal string? Validated(string name, int min, int max, bool trim = true, bool email = false)
    {
        var field = Property(name);
        if (field.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            Fields[name] = ["required"];
            return null;
        }
        if (field.ValueKind != JsonValueKind.String)
        {
            Fields[name] = ["invalid_value"];
            return null;
        }
        var text = field.GetString()!;
        if (trim) text = PortalText.TrimLikeEcmaScript(text);
        var error = text.Length switch
        {
            0 => "required",
            var length when length < min => "too_short",
            var length when length > max => "too_long",
            _ when email && !Address.IsMatch(text) => "invalid_format",
            _ => null
        };
        if (error is not null)
            Fields[name] = [error];
        return text;
    }

    internal JsonElement Property(string name) =>
        value.ValueKind == JsonValueKind.Object && value.TryGetProperty(name, out var field) ? field : default;

    private static void ValidateDecodedStrings(JsonElement item)
    {
        switch (item.ValueKind)
        {
            case JsonValueKind.String:
                _ = item.GetString();
                break;
            case JsonValueKind.Object:
                foreach (var property in item.EnumerateObject())
                {
                    _ = property.Name;
                    ValidateDecodedStrings(property.Value);
                }
                break;
            case JsonValueKind.Array:
                foreach (var element in item.EnumerateArray())
                    ValidateDecodedStrings(element);
                break;
        }
    }
}
