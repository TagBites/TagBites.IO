using System;

namespace TagBites.IO.Operations
{
    /// <summary>
    /// Provides a watch operations mechanism for <see cref="FileSystem"/>.
    /// </summary>
    public interface IFileSystemWatchOperations
    {
        /// <summary>
        /// Creates a file watcher for specified link to the file and creating delegate.
        /// </summary>
        /// <param name="file">The handle for the file being watched.</param>
        /// <param name="localWatcherCreator">A delegate creating a <see cref="IFileSystemLinkWatcher"/> object.</param>
        /// <returns>A <see cref="IFileSystemLinkWatcher"/> object for listening to a file change notifications and raises events when a file changes.</returns>
        IFileSystemLinkWatcher CreateFileWatcher(FileLink file, Func<IFileSystemLinkWatcher> localWatcherCreator);
        /// <summary>
        /// Creates a directory watcher for specified link to the directory and creating delegate.
        /// </summary>
        /// <param name="directory">The handle for the directory being watched.</param>
        /// <param name="recursive"><see langword="true" /> to watch the current directory, all its subdirectories; otherwise, <see langword="false" />.</param>
        /// <param name="localWatcherCreator">A delegate creating a <see cref="IFileSystemLinkWatcher"/> object.</param>
        /// <returns>A <see cref="IFileSystemLinkWatcher"/> object for listening to a directory change notifications and raises events when a directory changes.</returns>
        IFileSystemLinkWatcher CreateDirectoryWatcher(DirectoryLink directory, bool recursive, Func<IFileSystemLinkWatcher> localWatcherCreator);
        // Includes the current directory and all its subdirectories in a search operation.
    }
}
