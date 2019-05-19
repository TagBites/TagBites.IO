using System;

namespace TagBites.IO
{
    public class FileSystemLinkEventArgs : System.EventArgs
    {
        public IFileSystemLink Link { get; }

        public FileSystemLinkEventArgs(IFileSystemLink link)
        {
            Link = link ?? throw new ArgumentNullException(nameof(link));
        }
    }
}
