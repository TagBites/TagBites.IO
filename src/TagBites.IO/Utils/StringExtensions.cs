using System.Diagnostics.CodeAnalysis;

namespace TagBites.Utils;

internal static class StringExtensions
{
    public static bool HasContent([NotNullWhen(true)] this string? value) => value?.Length > 0;
    public static bool HasContent([NotNullWhen(true)] this string? value, bool includeWhiteSpaces) => includeWhiteSpaces ? value?.Length > 0 : !string.IsNullOrWhiteSpace(value);
}
