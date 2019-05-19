using System;

namespace TagBites.IO
{
    public interface IFileSystemLinkMetadata
    {
        bool? IsHidden { get; set; }
        bool? IsReadOnly { get; set; }
        DateTime? LastWriteTime { get; set; }
    }

    public class FileSystemLinkMetadata : IFileSystemLinkMetadata
    {
        public bool? IsHidden { get; set; }
        public bool? IsReadOnly { get; set; }
        public DateTime? LastWriteTime { get; set; }
    }
}
