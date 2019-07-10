using System;

namespace TagBites.IO
{
    /// <summary>
    /// Represents a metadata of file system link.
    /// </summary>
    public interface IFileSystemLinkMetadata
    {
        /// <summary>
        /// Gets nullable boolean a value indicating whether the file/directory is hidden, or returns null if no value is set.
        /// </summary>
        /// <returns><see langword="true" /> if the file/directory is hidden; otherwise, <see langword="false" />. If no value is set, returns a null reference.</returns>
        bool? IsHidden { get; set; }
        /// <summary>
        /// Gets nullable boolean a value indicating whether the file/directory is read only, or returns null if no value is set.
        /// </summary>
        /// <returns><see langword="true" /> if the file/directory is read only; otherwise, <see langword="false" />. If no value is set, returns a null reference</returns>
        bool? IsReadOnly { get; set; }
        /// <summary>
        /// Gets the time when the file/directory was last modified.
        /// </summary>
        /// <returns>The time the file/directory was last modified.</returns>
        DateTime? LastWriteTime { get; set; }
    }

    /// <summary>
    /// Represents a metadata of file system link.
    /// </summary>
    public class FileSystemLinkMetadata : IFileSystemLinkMetadata
    {
        /// <override />
        public bool? IsHidden { get; set; }
        /// <override />
        public bool? IsReadOnly { get; set; }
        /// <override />
        public DateTime? LastWriteTime { get; set; }
    }
}
