using System.Collections.Concurrent;
using System.Security.Cryptography;
using TagBites.IO.Operations;
using TagBites.Utils;

namespace TagBites.IO.Tests.FileSystems;

internal sealed class PrefixFileSystemOperations(StringComparison comparison = StringComparison.Ordinal) : IFileSystemWriteOperations, IFileSystemFeatureSupport
{
    private readonly ConcurrentDictionary<string, byte[]> _objects = new(StringComparer.FromComparison(comparison));

    public List<string> Items { get; } = [];
    public List<string> ListedDirectories { get; } = [];

    public string Kind => "prefix";
    public string? Name => null;

    public FileSystemOperationsFeatures Features { get; set; } =
        FileSystemOperationsFeatures.HiddenAttribute
        | FileSystemOperationsFeatures.ReadOnlyAttribute
        | FileSystemOperationsFeatures.LastWriteTimeAttributes
        | FileSystemOperationsFeatures.ConcurrentWriteOperations;

    public string? WorkingDirectory { get; init; }
    public bool ReportsHash { get; set; }
    public bool HandleSearchPattern { get; set; }
    public bool HandleRecursion { get; set; }
    public bool DeniesListing { get; set; }
    public FileSystem.ListingOptions? LastOptions { get; private set; }


    public IFileSystemStructureLinkInfo? GetLinkInfo(string fullName)
    {
        var key = ToKey(fullName);
        var serverName = PathUtils.HasRelativeSegment(fullName) ? key : fullName;
        if (_objects.ContainsKey(key))
            return ToFileInfo(serverName);

        return key == PathUtils.RootDirectory || !DeniesListing && _objects.Keys.Any(x => x.StartsWith(DirectoryPrefix(key), comparison))
            ? new LinkInfo(serverName, true, 0)
            : null;
    }
    public void ReadFile(FileLink file, Stream stream)
    {
        var content = _objects[ToKey(file.FullName)];
        stream.Write(content, 0, content.Length);
    }
    public IList<IFileSystemStructureLinkInfo> GetLinks(DirectoryLink directory, FileSystem.ListingOptions options)
    {
        if (DeniesListing)
            throw new UnauthorizedAccessException($"Listing of '{directory.FullName}' is denied.");

        ListedDirectories.Add(directory.FullName);
        LastOptions = options;

        var keyPrefix = DirectoryPrefix(ToKey(directory.FullName));
        var prefix = DirectoryPrefix(directory.FullName);
        var result = new Dictionary<string, IFileSystemStructureLinkInfo>();

        foreach (var pair in _objects)
        {
            if (!pair.Key.StartsWith(keyPrefix, comparison))
                continue;

            var rest = pair.Key[keyPrefix.Length..];
            var separator = rest.IndexOf(PathUtils.DefaultSeparator);

            if (separator < 0)
                result[prefix + rest] = ToFileInfo(prefix + rest);
            else if (HandleRecursion && options.Recursive)
            {
                result[prefix + rest] = ToFileInfo(prefix + rest);

                for (var i = separator; i >= 0; i = rest.IndexOf(PathUtils.DefaultSeparator, i + 1))
                {
                    var child = prefix + rest[..i];
                    result[child + PathUtils.DefaultSeparatorString] = new LinkInfo(child, true, 0);
                }
            }
            else
            {
                var child = prefix + rest[..separator];
                result[child + PathUtils.DefaultSeparatorString] = new LinkInfo(child, true, 0);
            }
        }

        if (HandleRecursion && options.Recursive)
            options.RecursiveHandled = true;

        if (HandleSearchPattern && options.HasSearchPattern)
            options.SearchPatternHandled = true;

        return result.Values.ToList();
    }

    public IFileLinkInfo WriteFile(FileLink file, Stream stream, bool overwrite)
    {
        Items.Add(nameof(WriteFile));

        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        _objects[ToKey(file.FullName)] = buffer.ToArray();

        return ToFileInfo(file.FullName);
    }
    public IFileLinkInfo MoveFile(FileLink source, FileLink destination, bool overwrite)
    {
        Items.Add(nameof(MoveFile));

        if (overwrite)
            _objects.TryRemove(ToKey(destination.FullName), out _);

        MoveObject(ToKey(source.FullName), ToKey(destination.FullName));

        return ToFileInfo(destination.FullName);
    }
    public void DeleteFile(FileLink file)
    {
        Items.Add(nameof(DeleteFile));
        _objects.TryRemove(ToKey(file.FullName), out _);
    }

    public IFileSystemStructureLinkInfo CreateDirectory(DirectoryLink directory)
    {
        Items.Add(nameof(CreateDirectory));
        return new LinkInfo(directory.FullName, true, 0);
    }
    public IFileSystemStructureLinkInfo MoveDirectory(DirectoryLink source, DirectoryLink destination)
    {
        Items.Add(nameof(MoveDirectory));

        var prefix = DirectoryPrefix(ToKey(source.FullName));
        foreach (var key in _objects.Keys.Where(x => x.StartsWith(prefix, comparison)).ToList())
            MoveObject(key, DirectoryPrefix(ToKey(destination.FullName)) + key[prefix.Length..]);

        return new LinkInfo(destination.FullName, true, 0);
    }
    public void DeleteDirectory(DirectoryLink directory, bool recursive)
    {
        Items.Add(nameof(DeleteDirectory));

        var prefix = DirectoryPrefix(ToKey(directory.FullName));
        foreach (var key in _objects.Keys.Where(x => x.StartsWith(prefix, comparison)).ToList())
            _objects.TryRemove(key, out _);
    }

    public IFileSystemStructureLinkInfo UpdateMetadata(FileSystemStructureLink link, IFileSystemLinkMetadata metadata)
    {
        Items.Add(nameof(UpdateMetadata));
        return _objects.ContainsKey(ToKey(link.FullName))
            ? ToFileInfo(link.FullName)
            : new LinkInfo(link.FullName, link.Type == FileSystemLinkType.Directory, 0);
    }

    private void MoveObject(string source, string destination)
    {
        _objects.TryRemove(source, out var content);
        _objects[destination] = content!;
    }
    private LinkInfo ToFileInfo(string fullName)
    {
        var content = _objects[ToKey(fullName)];
        return new LinkInfo(fullName, false, content.Length)
        {
            Hash = ReportsHash ? new FileHash(FileHashAlgorithm.Md5, BitConverter.ToString(MD5.HashData(content))) : FileHash.Empty
        };
    }
    private string ToKey(string fullName) => WorkingDirectory != null ? PathUtils.ResolveRelativeSegments(fullName.StartsWith(PathUtils.DefaultSeparator) ? fullName : WorkingDirectory + PathUtils.DefaultSeparatorString + fullName, PathUtils.DefaultSeparator) : fullName;
    private static string DirectoryPrefix(string fullName) => fullName.EndsWith(PathUtils.DefaultSeparatorString) ? fullName : fullName + PathUtils.DefaultSeparatorString;

    public static FileSystem CreateFileSystem(FileSystemOperationsFeatures features, out PrefixFileSystemOperations operations)
    {
        operations = new PrefixFileSystemOperations { Features = features };
        return new FileSystem(operations);
    }

    private sealed class LinkInfo(string fullName, bool isDirectory, long length) : IFileLinkInfo
    {
        public string FullName { get; } = fullName;
        public bool Exists => true;
        public bool? IsDirectory { get; } = isDirectory;
        public DateTime? CreationTime => null;
        public DateTime? LastWriteTime => null;
        public bool IsHidden => false;
        public bool IsReadOnly => false;
        public string? ContentPath => null;
        public FileHash Hash { get; init; } = FileHash.Empty;
        public long Length { get; } = length;
    }
}
