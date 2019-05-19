using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace TagBites.IO.Operations
{
    internal class FileSystemHistoryAsyncOperationsWrapper : IFileSystemHistoryAsyncOperations
    {
        private IFileSystemHistoryOperations Proxy { get; }

        public FileSystemHistoryAsyncOperationsWrapper(IFileSystemHistoryOperations operations)
        {
            Proxy = operations ?? throw new ArgumentNullException(nameof(operations));
        }


        public Task<Stream> ReadFileVersionAsync(FileVersionLink file) => Task.Run(() => Proxy.ReadFileVersion(file));
        public Task<IFileVersionLinkInfo> CreateFileVersionAsync(FileVersionLink file, Stream stream) => Task.Run(() => Proxy.CreateFileVersion(file, stream));
        public Task DeleteFileVersionAsync(FileVersionLink file) => Task.Run(() => Proxy.DeleteFileVersion(file));
        public Task<IList<IFileVersionLinkInfo>> GetFileVersionsAsync(FileLink file, DateTime? since) => Task.Run(() => Proxy.GetFileVersions(file, since));
    }
}
