#nullable enable

namespace TagBites.IO.Operations;

internal class SynchToAsyncReadOperationsWrapper : IFileSystemAsyncReadOperations
{
    private IFileSystemReadOperations Proxy { get; }

    public SynchToAsyncReadOperationsWrapper(IFileSystemReadOperations operations)
    {
        Proxy = operations ?? throw new ArgumentNullException(nameof(operations));
    }


    public IFileSystemStructureLinkInfo? GetLinkInfo(string fullName) => Proxy.GetLinkInfo(fullName);
    public string CorrectPath(string path) => Proxy.CorrectPath(path);

    public Task<Stream> ReadFileAsync(FileLink file) => Task.FromResult(Proxy.ReadFile(file));
    public Task<IList<IFileSystemStructureLinkInfo>> GetLinksAsync(DirectoryLink directory, FileSystem.ListingOptions options) => Task.FromResult(Proxy.GetLinks(directory, options));
}