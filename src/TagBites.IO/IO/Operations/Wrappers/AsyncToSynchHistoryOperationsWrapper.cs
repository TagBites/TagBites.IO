#nullable enable

namespace TagBites.IO.Operations;

internal class AsyncToSynchHistoryOperationsWrapper : IFileSystemHistoryOperations
{
    private IFileSystemAsyncHistoryOperations Proxy { get; }

    public AsyncToSynchHistoryOperationsWrapper(IFileSystemAsyncHistoryOperations operations)
    {
        Proxy = operations ?? throw new ArgumentNullException(nameof(operations));
    }


    public IFileVersionLinkInfo? GetFileVersionInfo(string fullName, DateTime modifyTime) => Proxy.GetFileVersionInfoAsync(fullName, modifyTime).GetAwaiter().GetResult();
    public bool HasReadAccess(FileVersionLink link) => Proxy.HasReadAccess(link);
    public bool HasWriteAccess(FileVersionLink link) => Proxy.HasWriteAccess(link);

    public Stream ReadFileVersion(FileVersionLink file) => Proxy.ReadFileVersionAsync(file).GetAwaiter().GetResult();
    public void DeleteFileVersion(FileVersionLink file) => Proxy.DeleteFileVersionAsync(file).GetAwaiter().GetResult();
    public IList<IFileVersionLinkInfo> GetFileVersions(FileLink file) => Proxy.GetFileVersionsAsync(file).GetAwaiter().GetResult();
}