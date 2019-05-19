using System;

namespace TagBites.IO.Operations
{
    public interface IFileSystemWatchOperations
    {
        IFileSystemLinkWatcher CreateFileWatcher(FileLink file, Func<IFileSystemLinkWatcher> localWatcherCreator);
        IFileSystemLinkWatcher CreateDirectoryWatcher(DirectoryLink directory, bool recursive, Func<IFileSystemLinkWatcher> localWatcherCreator);
    }
}
