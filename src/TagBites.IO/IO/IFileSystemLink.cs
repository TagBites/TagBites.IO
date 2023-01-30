using System;
using System.ComponentModel;
using System.Threading.Tasks;

namespace TagBites.IO
{
    /// <summary>
    /// Provides a mechanism for linking to the file/directory/file version.
    /// </summary>
    public interface IFileSystemLink
    {
        /// <summary>
        /// Gets a file system to which the the file/directory/file version belongs.
        /// <returns>A <see cref="IO.FileSystem"/>> object representing file system to which the the file/directory/file version belongs.</returns>
        /// </summary>
        FileSystem FileSystem { get; }
        /// <summary>
        /// Gets the type of file system link.
        /// <returns>A <see cref="FileSystemLinkType"/> value defines whether the link is associated with file, directory or file version.</returns>
        /// </summary>
        FileSystemLinkType Type { get; }

        /// <summary>
        /// Gets the full path of the file/directory/file version.
        /// <returns>A <see cref="string"/> containing the full path of the directory/file/file version.</returns>
        /// </summary>
        string FullName { get; }
        /// <summary>
        /// For files, gets the name of the file/file version. For directories, gets the name of the last directory in the hierarchy if a hierarchy exists. Otherwise, the <see langword="Name" /> property gets the name of the directory.
        /// </summary>
        /// <returns>A <see cref="string"/> that is the name of the parent directory, the name of the last directory in the hierarchy, or the name of a file/file version, including the file name extension.</returns>
        string Name { get; }

        /// <summary>
        /// Gets a value indicating whether the file/directory/file version exists.
        /// </summary>
        /// <returns><see langword="true" /> if the file/directory/file version exists; otherwise, <see langword="false" />.</returns>
        bool Exists { get; }
        /// <summary>
        /// Gets the creation time of the file/directory/file version.
        /// <returns>The creation time of the file/directory/file version.</returns>
        /// </summary>
        DateTime? CreationTime { get; }
        /// <summary>
        /// Gets the time when the current file/directory/file version was last modified.
        /// </summary>
        /// <returns>The time the current file/directory/file version was last modified.</returns>
        DateTime? ModifyTime { get; }

        /// <summary>
        /// Gets a value indicating whether the file/directory/file version is read only.
        /// <returns><see langword="true" /> if the file/directory/file version is read only; otherwise, <see langword="false" />.</returns>
        /// </summary>
        bool IsReadOnly { get; }

        /// <summary>
        /// Gets a value indicating whether the file/directory/file version can be read.
        /// </summary>
        /// <returns><see langword="true" /> if the file/directory/file version can be read; otherwise, <see langword="false" />.</returns>
        bool CanRead { get; }
        /// <summary>
        /// Gets a value indicating whether the file/directory/file version can be written.
        /// </summary>
        /// <returns><see langword="true" /> if the file/directory/file version can be written; otherwise, <see langword="false" />.</returns>
        bool CanWrite { get; }

        /// <summary>
        /// Gets a container to store user's metadata.
        /// </summary>
        FileSystemLinkBag Bag { get; }


        /// <summary>
        /// Deletes the file/directory/file version.
        /// </summary>
        void Delete();
        /// <summary>
        /// Asynchronously deletes the file/directory/file version.
        /// </summary>
        /// <returns>The task object representing the asynchronous operation.</returns>
        Task DeleteAsync();

        /// <summary>
        /// Loads information (like Exists, ModifyTime, etc.) about file/directory if its not loaded already.
        /// </summary>
        void LoadInfo();
        /// <summary>
        /// Loads information (like Exists, ModifyTime, etc.) about file/directory if its not loaded already.
        /// </summary>
        Task LoadInfoAsync();

        /// <summary>
        /// Refreshes information (like Exists, ModifyTime, etc.) about file/directory.
        /// </summary>
        void RefreshInfo();
        /// <summary>
        /// Refreshes information (like Exists, ModifyTime, etc.) about file/directory.
        /// </summary>
        Task RefreshInfoAsync();

        /// <summary>
        /// Demands a read access to the file/directory/file version.
        /// </summary>
        void DemandReadAccess();

        /// <summary>
        /// Refreshes information (like Exists, ModifyTime, etc.) about file/directory.
        /// </summary>
        [Obsolete("Please use " + nameof(RefreshInfo) + "instead.", true), EditorBrowsable(EditorBrowsableState.Never)]
        void Refresh();
    }
}
