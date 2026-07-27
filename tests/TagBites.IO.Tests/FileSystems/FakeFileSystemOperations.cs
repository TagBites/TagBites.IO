using System.IO;
using TagBites.IO.Operations;

namespace TagBites.IO.Tests.FileSystems;

// Records which member the wrappers under test forwarded to, so delegation can be asserted without a real storage behind it.
internal sealed class FakeSyncOperations : IFileSystemWriteOperations, IFileSystemDirectReadWriteOperations, IFileSystemHistoryOperations
{
    public List<string> Items { get; } = [];

    public string Kind => "fake";
    public string? Name => "fake name";

    public FileAccess SupportedDirectAccess { get; set; } = FileAccess.ReadWrite;
    public bool ReadAccess { get; set; } = true;
    public bool WriteAccess { get; set; } = true;


    public IFileSystemStructureLinkInfo? GetLinkInfo(string fullName) => Record<IFileSystemStructureLinkInfo>(nameof(GetLinkInfo), new FileSystem.NotFoundFileSystemLinkInfo(fullName));
    public void ReadFile(FileLink file, Stream stream) => Items.Add(nameof(ReadFile));
    public IList<IFileSystemStructureLinkInfo> GetLinks(DirectoryLink directory, FileSystem.ListingOptions options) => Record<IList<IFileSystemStructureLinkInfo>>(nameof(GetLinks), []);

    public IFileLinkInfo WriteFile(FileLink file, Stream stream, bool overwrite) => Record<IFileLinkInfo>(nameof(WriteFile), new FileSystem.NotFoundFileLinkInfo(file.FullName));
    public IFileLinkInfo MoveFile(FileLink source, FileLink destination, bool overwrite) => Record<IFileLinkInfo>(nameof(MoveFile), new FileSystem.NotFoundFileLinkInfo(destination.FullName));
    public void DeleteFile(FileLink file) => Items.Add(nameof(DeleteFile));

    public IFileSystemStructureLinkInfo CreateDirectory(DirectoryLink directory) => Record<IFileSystemStructureLinkInfo>(nameof(CreateDirectory), new FileSystem.NotFoundFileSystemLinkInfo(directory.FullName));
    public IFileSystemStructureLinkInfo MoveDirectory(DirectoryLink source, DirectoryLink destination) => Record<IFileSystemStructureLinkInfo>(nameof(MoveDirectory), new FileSystem.NotFoundFileSystemLinkInfo(destination.FullName));
    public void DeleteDirectory(DirectoryLink directory, bool recursive) => Items.Add(nameof(DeleteDirectory));
    public IFileSystemStructureLinkInfo UpdateMetadata(FileSystemStructureLink link, IFileSystemLinkMetadata metadata) => Record<IFileSystemStructureLinkInfo>(nameof(UpdateMetadata), new FileSystem.NotFoundFileSystemLinkInfo(link.FullName));

    public FileAccess GetSupportedDirectAccess(FileLink file) => Record(nameof(GetSupportedDirectAccess), SupportedDirectAccess);
    public Stream OpenFileStream(FileLink file, FileAccess access, bool overwrite) => Record<Stream>(nameof(OpenFileStream), new MemoryStream());

    public IFileVersionLinkInfo? GetFileVersionInfo(FileLink file, DateTime modifyTime) => Record<IFileVersionLinkInfo>(nameof(GetFileVersionInfo), new FileSystem.NotFoundFileVersionLinkInfo(modifyTime));
    public bool HasReadAccess(FileVersionLink link) => Record(nameof(HasReadAccess), ReadAccess);
    public bool HasWriteAccess(FileVersionLink link) => Record(nameof(HasWriteAccess), WriteAccess);
    public Stream ReadFileVersion(FileVersionLink file) => Record<Stream>(nameof(ReadFileVersion), new MemoryStream());
    public void DeleteFileVersion(FileVersionLink file) => Items.Add(nameof(DeleteFileVersion));
    public IList<IFileVersionLinkInfo> GetFileVersions(FileLink file) => Record<IList<IFileVersionLinkInfo>>(nameof(GetFileVersions), []);

    private T Record<T>(string name, T result)
    {
        Items.Add(name);
        return result;
    }
}

internal sealed class FakeAsyncOperations : IFileSystemAsyncWriteOperations, IFileSystemAsyncDirectReadWriteOperations, IFileSystemAsyncHistoryOperations
{
    public List<string> Items { get; } = [];

    public string Kind => "fake";
    public string? Name => "fake name";

    public FileAccess SupportedDirectAccess { get; set; } = FileAccess.ReadWrite;
    public bool ReadAccess { get; set; } = true;
    public bool WriteAccess { get; set; } = true;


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
