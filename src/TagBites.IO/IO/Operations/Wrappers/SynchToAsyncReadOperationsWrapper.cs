using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace TagBites.IO.Operations
{
    internal class SynchToAsyncReadOperationsWrapper : IFileSystemAsyncReadOperations
    {
        private IFileSystemReadOperations Proxy { get; }

        public SynchToAsyncReadOperationsWrapper(IFileSystemReadOperations operations)
        {
            Proxy = operations ?? throw new ArgumentNullException(nameof(operations));
        }


        public IFileSystemStructureLinkInfo GetLinkInfo(string fullName) => Proxy.GetLinkInfo(fullName);
        public string CorrectPath(string path) => Proxy.CorrectPath(path);

        public Task<Stream> ReadFileAsync(FileLink file) => Task.Run(() => Proxy.ReadFile(file));
        public Task<IList<IFileSystemStructureLinkInfo>> GetLinksAsync(DirectoryLink directory, FileSystem.ListingOptions options) => Task.Run(() => Proxy.GetLinks(directory, options));
    }
}
