#nullable enable

namespace TagBites.IO.Operations
{
    internal class AsyncToSynchReadOperationsWrapper : IFileSystemReadOperations
    {
        private IFileSystemAsyncReadOperations Proxy { get; }

        public AsyncToSynchReadOperationsWrapper(IFileSystemAsyncReadOperations operations)
        {
            Proxy = operations ?? throw new ArgumentNullException(nameof(operations));
        }


        public IFileSystemStructureLinkInfo? GetLinkInfo(string fullName) => Proxy.GetLinkInfo(fullName);
        public string CorrectPath(string path) => Proxy.CorrectPath(path);

        public Stream ReadFile(FileLink file) => Proxy.ReadFileAsync(file).GetAwaiter().GetResult();
        public IList<IFileSystemStructureLinkInfo> GetLinks(DirectoryLink directory, FileSystem.ListingOptions options) => Proxy.GetLinksAsync(directory, options).GetAwaiter().GetResult();
    }
}
