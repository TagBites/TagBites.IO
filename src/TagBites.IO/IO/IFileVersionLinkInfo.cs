using System;

namespace TagBites.IO
{
    public interface IFileVersionLinkInfo
    {
        string FullName { get; }
        bool Exists { get; }

        DateTime ModifyTime { get; }

        string ContentPath { get; }
        FileHash Hash { get; }
        long Length { get; }
    }
}
