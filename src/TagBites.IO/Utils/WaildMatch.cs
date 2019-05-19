using System.Text.RegularExpressions;

namespace TagBites.Utils
{
    internal static class WildcardHelper
    {
        public static bool EqualsWildcard(string text, string wildcardString, bool ignoreCase)
        {
            if (ignoreCase)
            {
                text = text.ToLower();
                wildcardString = wildcardString.ToLower();
            }

            var expression = "^" + Regex.Escape(wildcardString).Replace("\\*", ".*") + "$";
            return Regex.IsMatch(text, expression);
        }
    }
}
