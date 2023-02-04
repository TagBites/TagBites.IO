namespace TagBites.IO.Operations;

internal class SynchToAsyncDirectReadWriteOperationsWrapper : IFileSystemAsyncDirectReadWriteOperations
{
    private IFileSystemDirectReadWriteOperations Proxy { get; }

    public SynchToAsyncDirectReadWriteOperationsWrapper(IFileSystemDirectReadWriteOperations operations)
    {
        Proxy = operations ?? throw new ArgumentNullException(nameof(operations));
    }


    public FileAccess GetSupportedDirectAccess(FileLink file) => Proxy.GetSupportedDirectAccess(file);
    public Task<Stream> OpenFileStreamAsync(FileLink file, FileAccess access, bool overwrite) => Task.FromResult(Proxy.OpenFileStream(file, access, overwrite));
}
