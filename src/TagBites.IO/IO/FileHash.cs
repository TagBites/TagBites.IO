using System;

namespace TagBites.IO
{
    public struct FileHash
    {
        public static readonly FileHash Empty = new FileHash();

        public bool IsEmpty => Algorithm == FileHashAlgorithm.None;
        public string Value { get; }
        public FileHashAlgorithm Algorithm { get; }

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


        public bool Equals(FileHash other) => Algorithm == other.Algorithm && string.Equals(Value, other.Value, StringComparison.InvariantCultureIgnoreCase);
        public override bool Equals(object obj) => !(obj is null) && obj is FileHash hash && Equals(hash);
        public override int GetHashCode()
        {
            unchecked
            {
                return ((Value != null ? Value.GetHashCode() : 0) * 397) ^ (int)Algorithm;
            }
        }
        public override string ToString() => IsEmpty ? "Empty" : $"{Algorithm} {Value}";

        public static bool operator ==(FileHash left, FileHash right) => left.Equals(right);
        public static bool operator !=(FileHash left, FileHash right) => !left.Equals(right);
    }
}
