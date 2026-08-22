using TagBites.IO.Operations;

namespace TagBites.IO.Tests.FileSystems;

internal sealed class WatchFailingFileSystemOperations : IFileSystemWriteOperations, IFileSystemWatchOperations
{
    private readonly FileSystem _inner = MemoryFileSystem.CreateMemory();

    public string Kind => _inner.Kind;
    public string? Name => _inner.Name;

    public HashSet<string> WatchDenied { get; } = new(StringComparer.Ordinal);

    private IFileSystemWriteOperations Operations => _inner.WriteOperations!;


    public IFileSystemStructureLinkInfo? GetLinkInfo(string fullName) => Operations.GetLinkInfo(fullName);
    public void ReadFile(FileLink file, Stream stream) => Operations.ReadFile(file, stream);
    public IList<IFileSystemStructureLinkInfo> GetLinks(DirectoryLink directory, FileSystem.ListingOptions options) => Operations.GetLinks(directory, options);

    public IFileLinkInfo WriteFile(FileLink file, Stream stream, bool overwrite) => Operations.WriteFile(file, stream, overwrite);
    public IFileLinkInfo MoveFile(FileLink source, FileLink destination, bool overwrite) => Operations.MoveFile(source, destination, overwrite);
    public void DeleteFile(FileLink file) => Operations.DeleteFile(file);

    public IFileSystemStructureLinkInfo CreateDirectory(DirectoryLink directory) => Operations.CreateDirectory(directory);
    public IFileSystemStructureLinkInfo MoveDirectory(DirectoryLink source, DirectoryLink destination) => Operations.MoveDirectory(source, destination);
    public void DeleteDirectory(DirectoryLink directory, bool recursive) => Operations.DeleteDirectory(directory, recursive);

    public IFileSystemStructureLinkInfo UpdateMetadata(FileSystemStructureLink link, IFileSystemLinkMetadata metadata) => Operations.UpdateMetadata(link, metadata);

    public IFileSystemLinkWatcher CreateFileWatcher(FileLink file, Func<IFileSystemLinkWatcher> localWatcherCreator)
    {
        return CreateWatcherCore(file.FullName, localWatcherCreator);
    }
    public IFileSystemLinkWatcher CreateDirectoryWatcher(DirectoryLink directory, bool recursive, Func<IFileSystemLinkWatcher> localWatcherCreator)
    {
        return CreateWatcherCore(directory.FullName, localWatcherCreator);
    }

    private IFileSystemLinkWatcher CreateWatcherCore(string fullName, Func<IFileSystemLinkWatcher> localWatcherCreator)
    {
        if (WatchDenied.Contains(fullName))
            throw new IOException("Watching is not available for this link.");

        return localWatcherCreator();
    }

    public static FileSystem CreateFileSystem(out WatchFailingFileSystemOperations operations)
    {
        operations = new WatchFailingFileSystemOperations();
        return new FileSystem(operations);
    }
}
