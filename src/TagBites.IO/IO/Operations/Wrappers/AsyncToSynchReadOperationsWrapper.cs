namespace TagBites.IO.Operations;

internal class AsyncToSynchReadOperationsWrapper : IFileSystemReadOperations
{
    protected IFileSystemAsyncReadOperations Proxy { get; }

    public string Kind => Proxy.Kind;
    public string Name => Proxy.Name;

    public AsyncToSynchReadOperationsWrapper(IFileSystemAsyncReadOperations operations) => Proxy = operations;


    public IFileSystemStructureLinkInfo? GetLinkInfo(string fullName) => Proxy.GetLinkInfoAsync(fullName).GetAwaiter().GetResult();
    public void ReadFile(FileLink file, Stream stream) => Proxy.ReadFileAsync(file, stream).GetAwaiter().GetResult();
    public IList<IFileSystemStructureLinkInfo> GetLinks(DirectoryLink directory, FileSystem.ListingOptions options) => Proxy.GetLinksAsync(directory, options).GetAwaiter().GetResult();
}
