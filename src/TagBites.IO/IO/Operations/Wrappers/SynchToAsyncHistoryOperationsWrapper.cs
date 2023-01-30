using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace TagBites.IO.Operations
{
    internal class SynchToAsyncHistoryOperationsWrapper : IFileSystemAsyncHistoryOperations
    {
        private IFileSystemHistoryOperations Proxy { get; }

        public SynchToAsyncHistoryOperationsWrapper(IFileSystemHistoryOperations operations)
        {
            Proxy = operations ?? throw new ArgumentNullException(nameof(operations));
        }


        public Task<IFileVersionLinkInfo> GetFileVersionInfoAsync(string fullName, DateTime modifyTime) => Task.FromResult(Proxy.GetFileVersionInfo(fullName, modifyTime));
        public bool HasReadAccess(FileVersionLink link) => Proxy.HasReadAccess(link);
        public bool HasWriteAccess(FileVersionLink link) => Proxy.HasWriteAccess(link);

        public Task<Stream> ReadFileVersionAsync(FileVersionLink file) => Task.FromResult(Proxy.ReadFileVersion(file));
        public Task DeleteFileVersionAsync(FileVersionLink file)
        {
            Proxy.DeleteFileVersion(file);
            return Task.CompletedTask;
        }
        public Task<IList<IFileVersionLinkInfo>> GetFileVersionsAsync(FileLink file) => Task.FromResult(Proxy.GetFileVersions(file));
    }
}
