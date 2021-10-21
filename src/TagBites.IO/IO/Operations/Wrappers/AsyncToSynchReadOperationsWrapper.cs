using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace TagBites.IO.Operations
{
    internal class AsyncToSynchReadOperationsWrapper : IFileSystemReadOperations
    {
        private IFileSystemAsyncReadOperations Proxy { get; }

        public AsyncToSynchReadOperationsWrapper(IFileSystemAsyncReadOperations operations)
        {
            Proxy = operations ?? throw new ArgumentNullException(nameof(operations));
        }


        public IFileSystemStructureLinkInfo GetLinkInfo(string fullName) => Proxy.GetLinkInfo(fullName);
        public string CorrectPath(string path) => Proxy.CorrectPath(path);

        public Stream ReadFile(FileLink file) => Task.Run(() => Proxy.ReadFileAsync(file)).GetAwaiter().GetResult();
        public IList<IFileSystemStructureLinkInfo> GetLinks(DirectoryLink directory, FileSystem.ListingOptions options) => Task.Run(() => Proxy.GetLinksAsync(directory, options)).GetAwaiter().GetResult();
    }
}
