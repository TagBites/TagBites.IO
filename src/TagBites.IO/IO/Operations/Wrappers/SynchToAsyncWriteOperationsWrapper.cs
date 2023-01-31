#nullable enable

namespace TagBites.IO.Operations;

internal class SynchToAsyncWriteOperationsWrapper : SynchToAsyncReadOperationsWrapper, IFileSystemAsyncWriteOperations
{
    private IFileSystemWriteOperations Proxy { get; }

    public SynchToAsyncWriteOperationsWrapper(IFileSystemWriteOperations operations)
        : base(operations)
    {
        Proxy = operations;
    }


    public Task<IFileLinkInfo> WriteFileAsync(FileLink file, Stream stream, bool overwrite) => Task.FromResult(Proxy.WriteFile(file, stream, overwrite));
    public Task<IFileLinkInfo> MoveFileAsync(FileLink source, FileLink destination, bool overwrite) => Task.FromResult(Proxy.MoveFile(source, destination, overwrite));
    public Task DeleteFileAsync(FileLink file)
    {
        Proxy.DeleteFile(file);
        return Task.CompletedTask;
    }

    public Task<IFileSystemStructureLinkInfo> CreateDirectoryAsync(DirectoryLink directory) => Task.FromResult(Proxy.CreateDirectory(directory));
    public Task<IFileSystemStructureLinkInfo> MoveDirectoryAsync(DirectoryLink source, DirectoryLink destination) => Task.FromResult(Proxy.MoveDirectory(source, destination));
    public Task DeleteDirectoryAsync(DirectoryLink directory, bool recursive)
    {
        Proxy.DeleteDirectory(directory, recursive);
        return Task.CompletedTask;
    }

    public Task<IFileSystemStructureLinkInfo> UpdateMetadataAsync(FileSystemStructureLink link, IFileSystemLinkMetadata metadata) => Task.FromResult(Proxy.UpdateMetadata(link, metadata));
}