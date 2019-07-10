using System;

namespace TagBites.IO
{
    /// <summary>
    /// Provides evidence about the hash value for a file.
    /// </summary>
    public struct FileHash
    {
        /// <summary>
        /// Represents the empty file hash. This field is read-only.
        /// </summary>
        public static readonly FileHash Empty = new FileHash();

        /// <summary>
        /// Determines whether the current file hash is empty.
        /// <returns><see langword="true" /> if the file hash is empty; otherwise, <see langword="false" />.</returns>
        /// </summary>
        public bool IsEmpty => Algorithm == FileHashAlgorithm.None;
        /// <summary>
        /// Gets a <see cref="string"/> representing the value of current file hash.
        /// <returns>Gets a <see cref="string"/> representing the value of current file hash.</returns>
        /// </summary>
        public string Value { get; }
        /// <summary>
        /// Gets the algorithm used for generating hash value.
        /// <returns>A <see cref="FileHashAlgorithm"/> value specifies the algorithm used for generating hash value.</returns>
        /// </summary>
        public FileHashAlgorithm Algorithm { get; }

        /// <summary>
        /// Initializes a new instance of type <see cref="FileHash"/> with specified algorithm and value.
        /// </summary>
        /// <param name="algorithm">The algorithm use for generating hash value.</param>
        /// <param name="value">The value of file hash.</param>
        public FileHash(FileHashAlgorithm algorithm, string value)
        {
            Algorithm = algorithm;

            if (algorithm == FileHashAlgorithm.None)
                Value = null;
            else
            {
                if (string.IsNullOrEmpty(value))
                    throw new ArgumentException("Value cannot be null or empty.", nameof(value));

                Value = value.Replace("-", "").ToLower();
            }
        }


        /// <summary>
        ///  Determines whether the specified <see cref="FileHash"/> instance is equals to current file hash.
        /// </summary>
        /// <param name="other">The other <see cref="FileHash"/> object to compare.</param>
        /// <returns><see langword="true" /> if the <see cref="FileHash"/> object is equals to current file hash; otherwise, <see langword="false" />.</returns>
        public bool Equals(FileHash other) => Algorithm == other.Algorithm && string.Equals(Value, other.Value, StringComparison.InvariantCultureIgnoreCase);
        /// <inheritdoc />
        public override bool Equals(object obj) => !(obj is null) && obj is FileHash hash && Equals(hash);
        /// <inheritdoc />
        public override int GetHashCode()
        {
            unchecked
            {
                return ((Value != null ? Value.GetHashCode() : 0) * 397) ^ (int)Algorithm;
            }
        }
        /// <inheritdoc />
        public override string ToString() => IsEmpty ? "Empty" : $"{Algorithm} {Value}";

        /// <summary>
        /// Determines whether the specified <see cref="FileHash"/> instances are considered equal.
        /// </summary>
        /// <param name="left">The first <see cref="FileHash"/> object to compare.</param>
        /// <param name="right">The second <see cref="FileHash"/> object to compare.</param>
        /// <returns><see langword="true" /> if the <see cref="FileHash"/> objects are considered equal; otherwise, <see langword="false" />.</returns>
        public static bool operator ==(FileHash left, FileHash right) => left.Equals(right);
        /// <summary>
        /// Determines whether the specified <see cref="FileHash"/> instances are considered different.
        /// </summary>
        /// <param name="left">The first <see cref="FileHash"/> object to compare.</param>
        /// <param name="right">The second <see cref="FileHash"/> object to compare.</param>
        /// <returns><see langword="true" /> if the <see cref="FileHash"/> objects are considered different; otherwise, <see langword="false" />.</returns>
        public static bool operator !=(FileHash left, FileHash right) => !left.Equals(right);
    }
}
