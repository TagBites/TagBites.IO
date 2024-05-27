namespace TagBites.IO.Operations;

internal class AsyncToSynchWriteOperationsWrapper : AsyncToSynchReadOperationsWrapper, IFileSystemWriteOperations
{
    private new IFileSystemAsyncWriteOperations Proxy => (IFileSystemAsyncWriteOperations)base.Proxy;

    // ReSharper disable once SuggestBaseTypeForParameterInConstructor
    public AsyncToSynchWriteOperationsWrapper(IFileSystemAsyncWriteOperations operations)
        : base(operations)
    { }


    public IFileLinkInfo WriteFile(FileLink file, Stream stream, bool overwrite) => GlobalFileSystemConfig.Run(() => Proxy.WriteFileAsync(file, stream, overwrite)).GetAwaiter().GetResult();
    public IFileLinkInfo MoveFile(FileLink source, FileLink destination, bool overwrite) => GlobalFileSystemConfig.Run(() => Proxy.MoveFileAsync(source, destination, overwrite)).GetAwaiter().GetResult();
    public void DeleteFile(FileLink file) => GlobalFileSystemConfig.Run(() => GlobalFileSystemConfig.Run(() => Proxy.DeleteFileAsync(file))).GetAwaiter().GetResult();

    public IFileSystemStructureLinkInfo CreateDirectory(DirectoryLink directory) => GlobalFileSystemConfig.Run(() => Proxy.CreateDirectoryAsync(directory)).GetAwaiter().GetResult();
    public IFileSystemStructureLinkInfo MoveDirectory(DirectoryLink source, DirectoryLink destination) => GlobalFileSystemConfig.Run(() => Proxy.MoveDirectoryAsync(source, destination)).GetAwaiter().GetResult();
    public void DeleteDirectory(DirectoryLink directory, bool recursive) => GlobalFileSystemConfig.Run(() => GlobalFileSystemConfig.Run(() => Proxy.DeleteDirectoryAsync(directory, recursive))).GetAwaiter().GetResult();
    public IFileSystemStructureLinkInfo UpdateMetadata(FileSystemStructureLink link, IFileSystemLinkMetadata metadata) => GlobalFileSystemConfig.Run(() => Proxy.UpdateMetadataAsync(link, metadata)).GetAwaiter().GetResult();
}
