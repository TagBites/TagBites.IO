using System.Diagnostics.CodeAnalysis;

namespace TagBites.Utils;

internal static class StringUtils
{
    public static bool HasContent([NotNullWhen(true)] this string? value) => value?.Length > 0;
}
