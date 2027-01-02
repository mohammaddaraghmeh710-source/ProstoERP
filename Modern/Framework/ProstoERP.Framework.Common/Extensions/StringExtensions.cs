using System.Security.Cryptography;
using System.Text;

namespace ProstoERP.Framework.Common.Extensions;

public static class StringExtensions
{
    /// <summary>
    /// Computes the SHA256 hash of the input string and returns it as a lowercase hexadecimal string.
    /// </summary>
    /// <param name="input">The string to hash</param>
    /// <returns>The SHA256 hash as a lowercase hexadecimal string</returns>
    public static string ComputeSha256Hash(this string input)
    {
        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(input);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToHexString(hash).ToLower();
    }

    /// <summary>
    /// Wraps a value with locale markers: "|{lang}|{value}|/{lang}|".
    /// Useful when assembling multi-language strings consumed by <see cref="ExtractByLocale"/>.
    /// </summary>
    public static string WrapWithLocale(this string value, string locale)
    {
        return $"|{locale}|{value}|/{locale}|";
    }

    /// <summary>
    /// Extracts a tagged segment for the given locale from a string formatted as
    /// "|{lang}|{value}|/{lang}|" segments concatenated together. Returns the raw input
    /// if the markers are not present (backwards compatibility with single-language values).
    /// </summary>
    public static string ExtractByLocale(this string? stored, string? locale)
    {
        if (string.IsNullOrWhiteSpace(stored))
            return string.Empty;

        var lang = string.IsNullOrWhiteSpace(locale) ? "en" : locale!.ToLower();
        var open = $"|{lang}|";
        var close = $"|/{lang}|";

        var startIdx = stored.IndexOf(open, StringComparison.Ordinal);
        if (startIdx < 0)
            return stored;

        startIdx += open.Length;
        var endIdx = stored.IndexOf(close, startIdx, StringComparison.Ordinal);
        if (endIdx < 0)
            return stored;

        return stored.Substring(startIdx, endIdx - startIdx);
    }
}
