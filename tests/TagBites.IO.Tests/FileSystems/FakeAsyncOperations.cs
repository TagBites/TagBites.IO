using TagBites.IO.Operations;

namespace TagBites.IO.Tests.FileSystems;

internal sealed class FakeAsyncOperations : IFileSystemAsyncWriteOperations, IFileSystemAsyncDirectReadWriteOperations, IFileSystemAsyncHistoryOperations, IFileSystemFeatureSupport, IDisposable
{
    public List<string> Items { get; } = [];

    public FileSystemOperationsFeatures Features { get; set; }

    public string Kind => "fake";
    public string? Name => "fake name";

    public FileAccess SupportedDirectAccess { get; set; } = FileAccess.ReadWrite;
    public bool ReadAccess { get; set; } = true;
    public bool WriteAccess { get; set; } = true;
    public bool IsDisposed { get; private set; }


    public Task<IFileSystemStructureLinkInfo?> GetLinkInfoAsync(string fullName) => Record<IFileSystemStructureLinkInfo?>(nameof(GetLinkInfoAsync), new FileSystem.NotFoundFileSystemLinkInfo(fullName));
    public Task ReadFileAsync(FileLink file, Stream stream) => Record(nameof(ReadFileAsync));
    public Task<IList<IFileSystemStructureLinkInfo>> GetLinksAsync(DirectoryLink directory, FileSystem.ListingOptions options) => Record<IList<IFileSystemStructureLinkInfo>>(nameof(GetLinksAsync), []);

    public Task<IFileLinkInfo> WriteFileAsync(FileLink file, Stream stream, bool overwrite) => Record<IFileLinkInfo>(nameof(WriteFileAsync), new FileSystem.NotFoundFileLinkInfo(file.FullName));
    public Task<IFileLinkInfo> MoveFileAsync(FileLink source, FileLink destination, bool overwrite) => Record<IFileLinkInfo>(nameof(MoveFileAsync), new FileSystem.NotFoundFileLinkInfo(destination.FullName));
    public Task DeleteFileAsync(FileLink file) => Record(nameof(DeleteFileAsync));

    public Task<IFileSystemStructureLinkInfo> CreateDirectoryAsync(DirectoryLink directory) => Record<IFileSystemStructureLinkInfo>(nameof(CreateDirectoryAsync), new FileSystem.NotFoundFileSystemLinkInfo(directory.FullName));
    public Task<IFileSystemStructureLinkInfo> MoveDirectoryAsync(DirectoryLink source, DirectoryLink destination) => Record<IFileSystemStructureLinkInfo>(nameof(MoveDirectoryAsync), new FileSystem.NotFoundFileSystemLinkInfo(destination.FullName));
    public Task DeleteDirectoryAsync(DirectoryLink directory, bool recursive) => Record(nameof(DeleteDirectoryAsync));
    public Task<IFileSystemStructureLinkInfo> UpdateMetadataAsync(FileSystemStructureLink link, IFileSystemLinkMetadata metadata) => Record<IFileSystemStructureLinkInfo>(nameof(UpdateMetadataAsync), new FileSystem.NotFoundFileSystemLinkInfo(link.FullName));

    public FileAccess GetSupportedDirectAccess(FileLink file)
    {
        Items.Add(nameof(GetSupportedDirectAccess));
        return SupportedDirectAccess;
    }
    public Task<Stream> OpenFileStreamAsync(FileLink file, FileAccess access, bool overwrite) => Record<Stream>(nameof(OpenFileStreamAsync), new MemoryStream());

    public Task<IFileVersionLinkInfo?> GetFileVersionInfoAsync(FileLink file, DateTime modifyTime) => Record<IFileVersionLinkInfo?>(nameof(GetFileVersionInfoAsync), new FileSystem.NotFoundFileVersionLinkInfo(modifyTime));
    public bool HasReadAccess(FileVersionLink link)
    {
        Items.Add(nameof(HasReadAccess));
        return ReadAccess;
    }
    public bool HasWriteAccess(FileVersionLink link)
    {
        Items.Add(nameof(HasWriteAccess));
        return WriteAccess;
    }
    public Task<Stream> ReadFileVersionAsync(FileVersionLink file) => Record<Stream>(nameof(ReadFileVersionAsync), new MemoryStream());
    public Task DeleteFileVersionAsync(FileVersionLink file) => Record(nameof(DeleteFileVersionAsync));
    public Task<IList<IFileVersionLinkInfo>> GetFileVersionsAsync(FileLink file) => Record<IList<IFileVersionLinkInfo>>(nameof(GetFileVersionsAsync), []);

    public void Dispose() => IsDisposed = true;

    private Task Record(string name)
    {
        Items.Add(name);
        return Task.CompletedTask;
    }
    private Task<T> Record<T>(string name, T result)
    {
        Items.Add(name);
        return Task.FromResult(result);
    }
}
