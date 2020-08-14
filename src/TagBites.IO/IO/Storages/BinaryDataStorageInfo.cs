using System;
using System.Linq;

namespace TagBites.IO.Storages
{
    /// <summary>
    /// Provides an information about <see cref="IBinaryDataStorage"/>.
    /// </summary>
    public class BinaryDataStorageInfo
    {
        /// <summary>
        /// Storage code.
        /// </summary>
        public string Code { get; }
        /// <summary>
        /// Gets storages prefix.
        /// </summary>
        public string Prefix { get; }
        /// <summary>
        /// Gets storage instance.
        /// </summary>
        public IBinaryDataStorage Storage { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="BinaryDataStorageInfo"/> class.
        /// </summary>
        /// <param name="prefix">The storage prefix.</param>
        /// <param name="storage">The storage.</param>
        internal BinaryDataStorageInfo(string prefix, IBinaryDataStorage storage)
        {
            const string suffix = "://";

            if (string.IsNullOrEmpty(prefix) || !prefix.EndsWith(suffix))
                throw new ArgumentException("Prefix can not by empty and must end with \"://\".", nameof(prefix));

            Prefix = prefix.ToLower();
            Code = Prefix.Substring(0, prefix.Length - suffix.Length);
            Storage = storage ?? throw new ArgumentNullException(nameof(storage));

            if (Code.Length == 0 || Code.Any(x => !char.IsLetterOrDigit(x) && x != '-' && x != '_'))
                throw new ArgumentException("Invalid prefix.", nameof(prefix));
        }
    }
}
