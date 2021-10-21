using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace TagBites.IO.Operations
{
    internal class AsyncToSynchHistoryOperationsWrapper : IFileSystemHistoryOperations
    {
        private IFileSystemAsyncHistoryOperations Proxy { get; }

        public AsyncToSynchHistoryOperationsWrapper(IFileSystemAsyncHistoryOperations operations)
        {
            Proxy = operations ?? throw new ArgumentNullException(nameof(operations));
        }


        public IFileVersionLinkInfo GetFileVersionInfo(string fullName, DateTime modifyTime) => Proxy.GetFileVersionInfo(fullName, modifyTime);
        public bool HasReadAccess(FileVersionLink link) => Proxy.HasReadAccess(link);
        public bool HasWriteAccess(FileVersionLink link) => Proxy.HasWriteAccess(link);

        public Stream ReadFileVersion(FileVersionLink file) => Task.Run(() => Proxy.ReadFileVersionAsync(file)).GetAwaiter().GetResult();
        public IFileVersionLinkInfo CreateFileVersion(FileVersionLink file, Stream stream) => Task.Run(() => Proxy.CreateFileVersionAsync(file, stream)).GetAwaiter().GetResult();
        public void DeleteFileVersion(FileVersionLink file) => Task.Run(() => Proxy.DeleteFileVersionAsync(file)).GetAwaiter().GetResult();
        public IList<IFileVersionLinkInfo> GetFileVersions(FileLink file, DateTime? since) => Task.Run(() => Proxy.GetFileVersionsAsync(file, since)).GetAwaiter().GetResult();
    }
}
