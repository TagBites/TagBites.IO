using System;

namespace TagBites.Utils
{
    internal static class StringExtensions
    {
        public static string ErrorSafeFormat(string format, params object[] args)
        {
            try
            {
                return String.Format(format, args);
            }
            catch
            {
                return format;
            }
        }
    }
}
