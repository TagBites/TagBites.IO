using System;

namespace TagBites.IO
{
    /// <summary>
    /// Provides a mechanism for listening to the file system change notifications and raises events when a directory, or file in directory changes.
    /// </summary>
    /// Listens to the file system change notifications and raises events when a directory, or file in a directory, changes.
    public interface IFileSystemLinkWatcher : IDisposable
    {
        /// <summary>
        /// Occurs when a file/directory is created.
        /// </summary>
        event EventHandler<FileSystemLinkChangeEventArgs> Created;
        /// <summary>
        /// Occurs when a file/directory is changed.
        /// </summary>
        event EventHandler<FileSystemLinkChangeEventArgs> Changed;
        /// <summary>
        /// Occurs when a file/directory is deleted.
        /// </summary>
        event EventHandler<FileSystemLinkChangeEventArgs> Deleted;
        /// <summary>
        /// Occurs when a file/directory is moved.
        /// </summary>
        event EventHandler<FileSystemLinkMoveEventArgs> Moved;

        /// <summary>
        /// Gets a link to file/file version/directory.
        /// </summary>
        /// <returns>A <see cref="IFileSystemLink"/> object representing a link to file/directory.</returns>
        IFileSystemLink Link { get; }
    }
}
