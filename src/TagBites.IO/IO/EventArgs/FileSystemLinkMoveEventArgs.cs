using System;

namespace TagBites.IO
{
    public class FileSystemLinkMoveEventArgs : FileSystemLinkChangeEventArgs
    {
        public IFileSystemLink Destination { get; }

        public FileSystemLinkMoveEventArgs(IFileSystemLink link, IFileSystemLink destination)
            : base(link, FileSystemLinkEventType.Move)
        {
            Destination = destination ?? throw new ArgumentNullException(nameof(destination));
        }
    }
}
