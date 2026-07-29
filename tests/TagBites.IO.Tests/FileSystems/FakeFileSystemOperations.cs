using System.IO;
using TagBites.IO.Operations;

namespace TagBites.IO.Tests.FileSystems;

internal sealed class FakeSyncOperations : IFileSystemWriteOperations, IFileSystemDirectReadWriteOperations, IFileSystemHistoryOperations, IDisposable
{
    public List<string> Items { get; } = [];

    public string Kind => "fake";
    public string? Name => "fake name";

    public FileAccess SupportedDirectAccess { get; set; } = FileAccess.ReadWrite;
    public bool ReadAccess { get; set; } = true;
    public bool WriteAccess { get; set; } = true;

    public bool Disposed { get; private set; }


    public void Dispose() => Disposed = true;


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
