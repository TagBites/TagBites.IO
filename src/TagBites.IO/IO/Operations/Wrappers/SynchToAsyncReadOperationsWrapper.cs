namespace TagBites.IO.Operations;

internal class SynchToAsyncReadOperationsWrapper : IFileSystemAsyncReadOperations
{
    public string Kind => Proxy.Kind;
    public string? Name => Proxy.Name;

    protected IFileSystemReadOperations Proxy { get; }

    public SynchToAsyncReadOperationsWrapper(IFileSystemReadOperations operations) => Proxy = operations;


    public Task<IFileSystemStructureLinkInfo?> GetLinkInfoAsync(string fullName) => Task.FromResult(Proxy.GetLinkInfo(fullName));
    public Task ReadFileAsync(FileLink file, Stream stream)
    {
        Proxy.ReadFile(file, stream);
        return Task.CompletedTask;
    }
    public Task<IList<IFileSystemStructureLinkInfo>> GetLinksAsync(DirectoryLink directory, FileSystem.ListingOptions options) => Task.FromResult(Proxy.GetLinks(directory, options));
}
