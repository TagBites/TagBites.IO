namespace TagBites.IO.Operations;

internal class SyncToAsyncHistoryOperationsWrapper : IFileSystemAsyncHistoryOperations
{
    private IFileSystemHistoryOperations Proxy { get; }

    public SyncToAsyncHistoryOperationsWrapper(IFileSystemHistoryOperations operations)
    {
        Proxy = operations ?? throw new ArgumentNullException(nameof(operations));
    }


    public Task<IFileVersionLinkInfo?> GetFileVersionInfoAsync(FileLink file, DateTime modifyTime) => Task.FromResult(Proxy.GetFileVersionInfo(file, modifyTime));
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
