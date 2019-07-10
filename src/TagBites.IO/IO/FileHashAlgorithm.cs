namespace TagBites.IO
{
    /// <summary>
    /// Specifies the algorithm used for generating hash value.
    /// </summary>
    public enum FileHashAlgorithm
    {
        /// <summary>
        /// No hashing algorithm is used.
        /// </summary>
        None = 0,
        /// <summary>
        /// The Secure Hashing Algorithm (SHA1).
        /// </summary>
        Sha1 = 1,
        /// <summary>
        /// The Secure Hashing Algorithm 2 (SHA-2), using a 256-bit digest.
        /// </summary>
        Sha256 = 2,
        /// <summary>
        /// The Secure Hashing Algorithm 2 (SHA-2), using a 512-bit digest.
        /// </summary>
        Sha512 = 3,
        /// <summary>
        /// The Message Digest 5 (MD5) hashing algorithm.
        /// </summary>
        Md5 = 4,
        /// <summary>
        /// The Cyclic Redundancy Code.
        /// </summary>
        Crc = 5
    }
}
