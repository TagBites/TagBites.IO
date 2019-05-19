using System;

namespace TagBites.IO
{
    public interface IFileSystemLinkWatcher : IDisposable
    {
        event EventHandler<FileSystemLinkChangeEventArgs> Created;
        event EventHandler<FileSystemLinkChangeEventArgs> Changed;
        event EventHandler<FileSystemLinkChangeEventArgs> Deleted;
        event EventHandler<FileSystemLinkMoveEventArgs> Moved;

        IFileSystemLink Link { get; }
    }
}
