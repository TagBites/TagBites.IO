using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace TagBites.IO.Operations
{
    public interface IFileSystemHistoryAsyncOperations
    {
        Task<Stream> ReadFileVersionAsync(FileVersionLink file);
        Task<IFileVersionLinkInfo> CreateFileVersionAsync(FileVersionLink file, Stream stream);
        Task DeleteFileVersionAsync(FileVersionLink file);
        Task<IList<IFileVersionLinkInfo>> GetFileVersionsAsync(FileLink file, DateTime? since);
    }
}
