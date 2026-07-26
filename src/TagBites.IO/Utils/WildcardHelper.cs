using System.Text.RegularExpressions;

namespace TagBites.Utils;

internal static class WildcardHelper
{
    public static bool EqualsWildcard(string text, string wildcardString, bool ignoreCase)
    {
        // "*" stands for any run of characters and "?" for exactly one, matching how file system search patterns are written everywhere else.
        var expression = "^" + Regex.Escape(wildcardString).Replace("\\*", ".*").Replace("\\?", ".") + "$";
        var options = ignoreCase ? RegexOptions.IgnoreCase | RegexOptions.CultureInvariant : RegexOptions.None;

        return Regex.IsMatch(text, expression, options);
    }
}
