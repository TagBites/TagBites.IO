using System;

namespace TagBites.IO
{
    /// <summary>
    /// Represents file version information.
    /// </summary>
    public interface IFileVersionLinkInfo
    {
        /// <summary>
        /// Gets the full path of file version.
        /// <returns>A <see cref="string"/> containing the full path.</returns>
        /// </summary>
        string FullName { get; }
        /// <summary>
        /// Gets a value indicating whether the file version.
        /// </summary>
        /// <returns><see langword="true" /> if the file version exists; otherwise, <see langword="false" />.</returns>
        bool Exists { get; }

        /// <summary>
        /// Gets the creation time of the file version.
        /// </summary>
        /// <returns>The creation time of the file version.</returns>
        DateTime CreationTime { get; }
        /// <summary>
        /// Gets the time when the current file version was last modified.
        /// </summary>
        /// <returns>The time the current file version was last modified.</returns>
        DateTime ModifyTime { get; }

        /// <summary>
        /// Gets a string representing the path to the file version content.
        /// </summary>
        /// <returns>A string representing the path to the file version content.</returns>
        string ContentPath { get; }
        /// <summary>
        /// Gets the hash value for a file version.
        /// <returns>A <see cref="FileHash"/> object representing hash value for a file version.</returns>
        /// </summary>
        FileHash Hash { get; }
        /// <summary>
        /// Gets the size, in bytes, of the file version.
        /// </summary>
        /// <returns>The size of the file version in bytes.</returns>
        long Length { get; }
    }
}
