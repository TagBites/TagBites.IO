using TagBites.IO.Operations;
using TagBites.IO.Tests.Core;

namespace TagBites.IO.Tests.FileSystems;

internal sealed class VersioningFileSystemOperations : IFileSystemWriteOperations, IFileSystemHistoryOperations, IFileSystemFeatureSupport
{
    private readonly FileSystem _inner = MemoryFileSystem.CreateMemory();
    private readonly Dictionary<string, List<VersionInfo>> _versions = new();

    public string Kind => _inner.Kind;
    public string? Name => _inner.Name;

    public FileSystemOperationsFeatures Features =>
        FileSystemOperationsFeatures.HiddenAttribute
        | FileSystemOperationsFeatures.ReadOnlyAttribute
        | FileSystemOperationsFeatures.LastWriteTimeAttributes
        | FileSystemOperationsFeatures.ConcurrentWriteOperations
        | FileSystemOperationsFeatures.HierarchicalDirectories;

    public bool ReadAccess { get; set; } = true;
    public bool WriteAccess { get; set; } = true;
    public bool HistoryFails { get; set; }
    public int ReadableVersionLength { get; set; } = int.MaxValue;

    public int ReadFileVersionCount { get; private set; }

    private IFileSystemWriteOperations Operations => _inner.WriteOperations!;


    public IFileSystemStructureLinkInfo? GetLinkInfo(string fullName) => Operations.GetLinkInfo(fullName);
    public void ReadFile(FileLink file, Stream stream) => Operations.ReadFile(file, stream);
    public IList<IFileSystemStructureLinkInfo> GetLinks(DirectoryLink directory, FileSystem.ListingOptions options) => Operations.GetLinks(directory, options);

    public IFileLinkInfo WriteFile(FileLink file, Stream stream, bool overwrite)
    {
        StoreVersion(file);
        return Operations.WriteFile(file, stream, overwrite);
    }
    public IFileLinkInfo MoveFile(FileLink source, FileLink destination, bool overwrite) => Operations.MoveFile(source, destination, overwrite);
    public void DeleteFile(FileLink file) => Operations.DeleteFile(file);

    public IFileSystemStructureLinkInfo CreateDirectory(DirectoryLink directory) => Operations.CreateDirectory(directory);
    public IFileSystemStructureLinkInfo MoveDirectory(DirectoryLink source, DirectoryLink destination) => Operations.MoveDirectory(source, destination);
    public void DeleteDirectory(DirectoryLink directory, bool recursive) => Operations.DeleteDirectory(directory, recursive);

    public IFileSystemStructureLinkInfo UpdateMetadata(FileSystemStructureLink link, IFileSystemLinkMetadata metadata) => Operations.UpdateMetadata(link, metadata);

    public IFileVersionLinkInfo? GetFileVersionInfo(FileLink file, DateTime modifyTime) => GetVersions(file.FullName).FirstOrDefault(x => x.ModifyTime == modifyTime);
    public IList<IFileVersionLinkInfo> GetFileVersions(FileLink file)
    {
        ThrowIfHistoryFails();
        return GetVersions(file.FullName).Cast<IFileVersionLinkInfo>().ToList();
    }

    public Stream ReadFileVersion(FileVersionLink file)
    {
        ReadFileVersionCount++;
        ThrowIfHistoryFails();

        var version = Find(file) ?? throw new FileNotFoundException(file.FullName);
        return ReadableVersionLength < version.Content.Length
            ? new DeclaredLengthStream(version.Content.Take(ReadableVersionLength).ToArray(), version.Content.Length)
            : new MemoryStream(version.Content, false);
    }
    public void DeleteFileVersion(FileVersionLink file)
    {
        ThrowIfHistoryFails();

        if (Find(file) is { } version)
            _versions[file.FullName].Remove(version);
    }

    private void ThrowIfHistoryFails()
    {
        if (HistoryFails)
            throw new IOException("The version history is not available.");
    }

    public bool HasReadAccess(FileVersionLink link) => ReadAccess;
    public bool HasWriteAccess(FileVersionLink link) => WriteAccess;

    private void StoreVersion(FileLink file)
    {
        var info = GetLinkInfo(file.FullName);
        if (info is not { Exists: true })
            return;

        using var buffer = new MemoryStream();
        ReadFile(file, buffer);

        if (!_versions.TryGetValue(file.FullName, out var list))
            _versions[file.FullName] = list = [];

        // The version is identified by its modify time, so two versions of one file must never share a tick.
        var modifyTime = info.LastWriteTime ?? DateTime.Now;
        while (list.Any(x => x.ModifyTime == modifyTime))
            modifyTime = modifyTime.AddTicks(1);

        list.Add(new VersionInfo(file.FullName, modifyTime, buffer.ToArray()));
    }
    private List<VersionInfo> GetVersions(string fullName) => _versions.TryGetValue(fullName, out var list) ? list : [];
    private VersionInfo? Find(FileVersionLink file) => GetVersions(file.FullName).FirstOrDefault(x => x.ModifyTime == file.ModifyTime);

    public static FileSystem CreateFileSystem(out VersioningFileSystemOperations operations)
    {
        operations = new VersioningFileSystemOperations();
        return new FileSystem(operations);
    }

    private sealed class VersionInfo(string fullName, DateTime modifyTime, byte[] content) : IFileVersionLinkInfo
    {
        public byte[] Content { get; } = content;

        public string FullName { get; } = fullName;
        public bool Exists => true;
        public DateTime CreationTime { get; } = modifyTime;
        public DateTime ModifyTime { get; } = modifyTime;
        public string? ContentPath => null;
        public FileHash Hash { get; } = new(FileHashAlgorithm.Md5, Convert.ToBase64String(content).ToLowerInvariant());
        public long Length { get; } = content.Length;
    }
}
