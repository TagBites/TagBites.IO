using System;

namespace TagBites.IO
{
    /// <summary>
    /// Represents information about a file/directory.
    /// </summary>
    public interface IFileSystemStructureLinkInfo
    {
        /// <summary>
        /// Gets the full path of the directory or file.
        /// <returns>A <see cref="string"/> containing the full path.</returns>
        /// </summary>
        string FullName { get; }
        /// <summary>
        /// Gets a value indicating whether the file/directory exists.
        /// </summary>
        /// <returns><see langword="true" /> if the file/directory exists; otherwise, <see langword="false" />.</returns>
        bool Exists { get; }
        /// <summary>
        /// Gets a value indicating whether it is directory information.
        /// </summary>
        /// <returns><see langword="true" /> if it is directory information; otherwise, <see langword="false" />.</returns>
        bool IsDirectory { get; }

        /// <summary>
        /// Gets the creation time of the current file/directory.
        /// </summary>
        /// <returns>The creation date and time of the current <see cref="IFileSystemStructureLinkInfo" /> object.</returns>
        DateTime? CreationTime { get; }
        /// <summary>
        /// Gets the time when the current file/directory was last modified.
        /// </summary>
        /// <returns>The time the current file/directory was last modified.</returns>
        DateTime? LastWriteTime { get; }

        /// <summary>
        /// Gets a value indicating whether the file/directory is hidden.
        /// </summary>
        /// <returns><see langword="true" /> if the file/directory is hidden; otherwise, <see langword="false" />.</returns>
        bool IsHidden { get; }
        /// <summary>
        /// Gets a value indicating whether the file/directory is read only.
        /// </summary>
        /// <returns><see langword="true" /> if the file/directory is read only; otherwise, <see langword="false" />.</returns>
        bool IsReadOnly { get; }
    }
}
