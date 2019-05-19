using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace TagBites.Utils
{
    internal static class HashHelper
    {
        internal static string Md5(Stream stream)
        {
            using var algorithm = MD5.Create();
            var hash = algorithm.ComputeHash(stream);
            return HashBytesToString(hash);
        }

        private static string HashBytesToString(byte[] hash)
        {
            var sb = new StringBuilder(hash.Length);

            // ReSharper disable once ForCanBeConvertedToForeach
            for (var i = 0; i < hash.Length; i++)
                sb.Append(hash[i].ToString("X2"));

            return sb.ToString().ToLower();
        }
    }
}
