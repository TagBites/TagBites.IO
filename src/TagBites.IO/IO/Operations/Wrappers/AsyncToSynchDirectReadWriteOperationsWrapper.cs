namespace TagBites.IO.Operations;

internal class AsyncToSynchDirectReadWriteOperationsWrapper : IFileSystemDirectReadWriteOperations
{
    private IFileSystemAsyncDirectReadWriteOperations Proxy { get; }

    public AsyncToSynchDirectReadWriteOperationsWrapper(IFileSystemAsyncDirectReadWriteOperations operations)
    {
        Proxy = operations ?? throw new ArgumentNullException(nameof(operations));
    }


    public FileAccess GetSupportedDirectAccess(FileLink file) => Proxy.GetSupportedDirectAccess(file);
    public Stream OpenFileStream(FileLink file, FileAccess access, bool overwrite) => GlobalFileSystemConfig.Run(() => Proxy.OpenFileStreamAsync(file, access, overwrite)).GetAwaiter().GetResult();
}
