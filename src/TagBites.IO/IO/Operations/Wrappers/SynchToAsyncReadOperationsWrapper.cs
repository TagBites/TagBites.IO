namespace TagBites.IO.Operations;

internal class SynchToAsyncReadOperationsWrapper : IFileSystemAsyncReadOperations
{
    protected IFileSystemReadOperations Proxy { get; }

    public SynchToAsyncReadOperationsWrapper(IFileSystemReadOperations operations) => Proxy = operations;



    public Task<IFileSystemStructureLinkInfo?> GetLinkInfoAsync(string fullName) => Task.FromResult(Proxy.GetLinkInfo(fullName));
    public Task ReadFileAsync(FileLink file, Stream stream)
    {
        Proxy.ReadFile(file, stream);
        return Task.CompletedTask;
    }
    public Task<IList<IFileSystemStructureLinkInfo>> GetLinksAsync(DirectoryLink directory, FileSystem.ListingOptions options) => Task.FromResult(Proxy.GetLinks(directory, options));

    public string CorrectPath(string path) => Proxy.CorrectPath(path);
}
