namespace TagBites.IO.Operations;

internal class AsyncToSynchWriteOperationsWrapper : AsyncToSynchReadOperationsWrapper, IFileSystemWriteOperations
{
    private new IFileSystemAsyncWriteOperations Proxy => (IFileSystemAsyncWriteOperations)base.Proxy;

    // ReSharper disable once SuggestBaseTypeForParameterInConstructor
    public AsyncToSynchWriteOperationsWrapper(IFileSystemAsyncWriteOperations operations)
        : base(operations)
    { }


    public IFileLinkInfo WriteFile(FileLink file, Stream stream, bool overwrite) => Proxy.WriteFileAsync(file, stream, overwrite).GetAwaiter().GetResult();
    public IFileLinkInfo MoveFile(FileLink source, FileLink destination, bool overwrite) => Proxy.MoveFileAsync(source, destination, overwrite).GetAwaiter().GetResult();
    public void DeleteFile(FileLink file) => Proxy.DeleteFileAsync(file).GetAwaiter().GetResult();

    public IFileSystemStructureLinkInfo CreateDirectory(DirectoryLink directory) => Proxy.CreateDirectoryAsync(directory).GetAwaiter().GetResult();
    public IFileSystemStructureLinkInfo MoveDirectory(DirectoryLink source, DirectoryLink destination) => Proxy.MoveDirectoryAsync(source, destination).GetAwaiter().GetResult();
    public void DeleteDirectory(DirectoryLink directory, bool recursive) => Proxy.DeleteDirectoryAsync(directory, recursive).GetAwaiter().GetResult();
    public IFileSystemStructureLinkInfo UpdateMetadata(FileSystemStructureLink link, IFileSystemLinkMetadata metadata) => Proxy.UpdateMetadataAsync(link, metadata).GetAwaiter().GetResult();
}
