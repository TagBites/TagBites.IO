using System;
using System.Collections.Generic;
using System.IO;

namespace TagBites.IO.Operations
{
    public interface IFileSystemHistoryOperations
    {
        IFileVersionLinkInfo GetFileVersionInfo(string fullName, DateTime modifyTime);

        Stream ReadFileVersion(FileVersionLink file);
        IFileVersionLinkInfo CreateFileVersion(FileVersionLink file, Stream stream);
        void DeleteFileVersion(FileVersionLink file);
        IList<IFileVersionLinkInfo> GetFileVersions(FileLink file, DateTime? since);

        bool HasReadAccess(FileVersionLink link);
        bool HasWriteAccess(FileVersionLink link);
    }
}
