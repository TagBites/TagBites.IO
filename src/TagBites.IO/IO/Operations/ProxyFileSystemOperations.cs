namespace TagBites.IO.Operations;

#pragma warning disable CS1591

[PublicAPI]
public abstract class ProxyFileSystemOperations :
    IFileSystemAsyncOperations,
    IFileSystemWriteOperations,
    IFileSystemDirectWriteOperations,
    IFileSystemAsyncWriteOperations,
    IFileSystemHistoryOperations,
    IFileSystemAsyncHistoryOperations,
    IFileSystemWatchOperations,
    IFileSystemPermissionsOperations,
    IFileSystemMetadataSupport
{
    protected internal FileSystem System { get; }

    public bool SupportsIsHiddenMetadata => System.SupportsIsHiddenMetadata;
    public bool SupportsIsReadOnlyMetadata => System.SupportsIsReadOnlyMetadata;
    public bool SupportsLastWriteTimeMetadata => System.SupportsLastWriteTimeMetadata;

    protected ProxyFileSystemOperations(FileSystem system) => System = system;


    public virtual IFileSystemStructureLinkInfo? GetLinkInfo(string fullName) => System.Operations.GetLinkInfo(fullName);
    public virtual Task<IFileSystemStructureLinkInfo?> GetLinkInfoAsync(string fullName) => System.OperationsAsync!.GetLinkInfoAsync(fullName);

    public virtual Stream ReadFile(FileLink file) => System.ReadOperations.ReadFile(file);
    public virtual Task<Stream> ReadFileAsync(FileLink file) => System.ReadOperationsAsync.ReadFileAsync(file);

    public virtual IFileLinkInfo WriteFile(FileLink file, Stream stream, bool overwrite) => System.WriteOperations!.WriteFile(file, stream, overwrite);
    public virtual Task<IFileLinkInfo> WriteFileAsync(FileLink file, Stream stream, bool overwrite) => System.WriteOperationsAsync!.WriteFileAsync(file, stream, overwrite);
    public virtual Stream OpenFileWrite(FileLink file, bool overwrite) => System.DirectWriteOperations!.OpenFileWrite(file, overwrite);
    public virtual Stream OpenFileReadWrite(FileLink file) => System.DirectWriteOperations!.OpenFileReadWrite(file);

    public virtual IFileLinkInfo MoveFile(FileLink source, FileLink destination, bool overwrite) => System.WriteOperations!.MoveFile(source, destination, overwrite);
    public virtual Task<IFileLinkInfo> MoveFileAsync(FileLink source, FileLink destination, bool overwrite) => System.WriteOperationsAsync!.MoveFileAsync(source, destination, overwrite);

    public virtual IFileSystemStructureLinkInfo UpdateMetadata(FileSystemStructureLink link, IFileSystemLinkMetadata metadata) => System.WriteOperations!.UpdateMetadata(link, metadata);
    public virtual Task<IFileSystemStructureLinkInfo> UpdateMetadataAsync(FileSystemStructureLink link, IFileSystemLinkMetadata metadata) => System.WriteOperationsAsync!.UpdateMetadataAsync(link, metadata);

    public virtual void DeleteFile(FileLink file) => System.WriteOperations!.DeleteFile(file);
    public virtual Task DeleteFileAsync(FileLink file) => System.WriteOperationsAsync!.DeleteFileAsync(file);

    public virtual IFileSystemStructureLinkInfo CreateDirectory(DirectoryLink directory) => System.WriteOperations!.CreateDirectory(directory);
    public virtual Task<IFileSystemStructureLinkInfo> CreateDirectoryAsync(DirectoryLink directory) => System.WriteOperationsAsync!.CreateDirectoryAsync(directory);

    public virtual IList<IFileSystemStructureLinkInfo> GetLinks(DirectoryLink directory, FileSystem.ListingOptions options) => System.ReadOperations.GetLinks(directory, options);
    public virtual Task<IList<IFileSystemStructureLinkInfo>> GetLinksAsync(DirectoryLink directory, FileSystem.ListingOptions options) => System.ReadOperationsAsync.GetLinksAsync(directory, options);

    public virtual IFileSystemStructureLinkInfo MoveDirectory(DirectoryLink source, DirectoryLink destination) => System.WriteOperations!.MoveDirectory(source, destination);
    public virtual Task<IFileSystemStructureLinkInfo> MoveDirectoryAsync(DirectoryLink source, DirectoryLink destination) => System.WriteOperationsAsync!.MoveDirectoryAsync(source, destination);

    public virtual void DeleteDirectory(DirectoryLink directory, bool recursive) => System.WriteOperations!.DeleteDirectory(directory, recursive);
    public virtual Task DeleteDirectoryAsync(DirectoryLink directory, bool recursive) => System.WriteOperationsAsync!.DeleteDirectoryAsync(directory, recursive);

    public virtual IFileVersionLinkInfo? GetFileVersionInfo(FileLink file, DateTime modifyTime) => System.HistoryOperations!.GetFileVersionInfo(file, modifyTime);
    public virtual Task<IFileVersionLinkInfo?> GetFileVersionInfoAsync(FileLink file, DateTime modifyTime) => System.HistoryOperationsAsync!.GetFileVersionInfoAsync(file, modifyTime);

    public virtual Stream ReadFileVersion(FileVersionLink file) => System.HistoryOperations!.ReadFileVersion(file);
    public virtual Task<Stream> ReadFileVersionAsync(FileVersionLink file) => System.HistoryOperationsAsync!.ReadFileVersionAsync(file);

    public virtual void DeleteFileVersion(FileVersionLink file) => System.HistoryOperations!.DeleteFileVersion(file);
    public virtual Task DeleteFileVersionAsync(FileVersionLink file) => System.HistoryOperationsAsync!.DeleteFileVersionAsync(file);

    public virtual IList<IFileVersionLinkInfo> GetFileVersions(FileLink file) => System.HistoryOperations!.GetFileVersions(file);
    public virtual Task<IList<IFileVersionLinkInfo>> GetFileVersionsAsync(FileLink file) => System.HistoryOperationsAsync!.GetFileVersionsAsync(file);

    public virtual IFileSystemLinkWatcher CreateFileWatcher(FileLink file, Func<IFileSystemLinkWatcher> localWatcherCreator) => System.WatchOperations!.CreateFileWatcher(file, localWatcherCreator);
    public virtual IFileSystemLinkWatcher CreateDirectoryWatcher(DirectoryLink directory, bool recursive, Func<IFileSystemLinkWatcher> localWatcherCreator) => System.WatchOperations!.CreateDirectoryWatcher(directory, recursive, localWatcherCreator);

    public virtual bool HasReadAccess(FileSystemStructureLink link) => System.PermissionsOperations!.HasReadAccess(link);
    public virtual bool HasWriteAccess(FileSystemStructureLink link) => System.PermissionsOperations!.HasWriteAccess(link);
    public virtual bool HasReadAccess(FileVersionLink link) => System.HistoryOperations!.HasReadAccess(link);
    public virtual bool HasWriteAccess(FileVersionLink link) => System.HistoryOperations!.HasWriteAccess(link);

    public string CorrectPath(string path) => path;
}

#pragma warning restore CS1591
