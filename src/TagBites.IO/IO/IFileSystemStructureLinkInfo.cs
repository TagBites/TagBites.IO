using System;

namespace TagBites.IO
{
    public interface IFileSystemStructureLinkInfo
    {
        string FullName { get; }
        bool Exists { get; }
        bool IsDirectory { get; }

        DateTime? CreationTime { get; }
        DateTime? LastWriteTime { get; }

        bool IsHidden { get; }
        bool IsReadOnly { get; }
    }
}
