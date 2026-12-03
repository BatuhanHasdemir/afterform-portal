using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.AspNetCore.Identity;

namespace Afterform.Web.Data;

public sealed class PortalText : ILookupNormalizer
{
    public const int IdentityAddressLimit = 512;

    private static readonly char[] TrimCharacters = [
        '\u0009', '\u000A', '\u000B', '\u000C', '\u000D', '\u0020', '\u00A0', '\u1680',
        '\u2000', '\u2001', '\u2002', '\u2003', '\u2004', '\u2005', '\u2006', '\u2007',
        '\u2008', '\u2009', '\u200A', '\u2028', '\u2029', '\u202F', '\u205F', '\u3000', '\uFEFF'
    ];
    private static readonly CompareInfo Turkish = CultureInfo.GetCultureInfo("tr-TR").CompareInfo;

    public string? NormalizeEmail(string? email) => NormalizeName(email);

    public string? NormalizeName(string? name)
    {
        if (name is null) return null;
        var normalized = IcuCase.ToLower(TrimLikeEcmaScript(name));
        if (normalized.Length > IdentityAddressLimit)
            throw new ArgumentException("The normalized identity value exceeds the supported length.", nameof(name));
        return normalized;
    }

    public static string TrimLikeEcmaScript(string value) => value.Trim(TrimCharacters);

    public static string FoldSearch(string value)
    {
        var folded = new StringBuilder();
        foreach (var rune in value.Normalize(NormalizationForm.FormKD).EnumerateRunes())
        {
            if (Rune.GetUnicodeCategory(rune) is UnicodeCategory.NonSpacingMark
                or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark)
                continue;
            folded.Append(rune.ToString());
        }
        return IcuCase.ToLower(folded.ToString()).Replace('ı', 'i');
    }

    public static byte[] TitleKey(string title) =>
        Turkish.GetSortKey(title, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace | CompareOptions.NumericOrdering).KeyData;
}

// Use ICU full root casing rather than the runtime's simple invariant casing. For example,
// JS lowercases dotted capital I to two code points and uses contextual final sigma.
internal static partial class IcuCase
{
    [LibraryImport("icu.dll", EntryPoint = "u_strToLower", StringMarshalling = StringMarshalling.Utf8)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static unsafe partial int WindowsLower(char* dest, int capacity, char* source, int length, string locale, ref int error);

    [LibraryImport("libicuuc.so.74", EntryPoint = "u_strToLower_74", StringMarshalling = StringMarshalling.Utf8)]
    private static unsafe partial int LinuxLower(char* dest, int capacity, char* source, int length, string locale, ref int error);

    internal static unsafe string ToLower(string value)
    {
        if (value.Length == 0) return value;
        var buffer = new char[checked(value.Length * 2 + 1)];
        var error = 0;
        fixed (char* source = value)
        fixed (char* dest = buffer)
        {
            var length = OperatingSystem.IsWindows()
                ? WindowsLower(dest, buffer.Length, source, value.Length, "", ref error)
                : LinuxLower(dest, buffer.Length, source, value.Length, "", ref error);
            if (error > 0 || length >= buffer.Length)
                throw new InvalidOperationException("ICU could not normalize the text within the supported bounds.");
            return new string(buffer, 0, length);
        }
    }
}
