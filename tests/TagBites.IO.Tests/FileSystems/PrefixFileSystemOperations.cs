using System.IO;
using TagBites.IO.Operations;

namespace TagBites.IO.Tests.FileSystems;

// Models an object storage: keys only, directories exist purely as a prefix of some key. Records the operations the file system asked for, so behavior driven by FileSystemFlags can be observed.
internal sealed class PrefixFileSystemOperations : IFileSystemWriteOperations
{
    private readonly Dictionary<string, byte[]> _objects = new();

    public List<string> Items { get; } = [];
    public List<string> ListedDirectories { get; } = [];

    public string Kind => "prefix";
    public string? Name => null;

    public bool HandleSearchPattern { get; set; }
    public bool HandleRecursion { get; set; }
    public FileSystem.ListingOptions? LastOptions { get; private set; }


    public IFileSystemStructureLinkInfo? GetLinkInfo(string fullName)
    {
        if (_objects.TryGetValue(fullName, out var content))
            return new LinkInfo(fullName, false, content.Length);

        return fullName == "/" || _objects.Keys.Any(x => x.StartsWith(DirectoryPrefix(fullName)))
            ? new LinkInfo(fullName, true, 0)
            : null;
    }
    public void ReadFile(FileLink file, Stream stream)
    {
        var content = _objects[file.FullName];
        stream.Write(content, 0, content.Length);
    }
    public IList<IFileSystemStructureLinkInfo> GetLinks(DirectoryLink directory, FileSystem.ListingOptions options)
    {
        ListedDirectories.Add(directory.FullName);
        LastOptions = options;

        var prefix = DirectoryPrefix(directory.FullName);
        var result = new Dictionary<string, IFileSystemStructureLinkInfo>();

        foreach (var pair in _objects)
        {
            if (!pair.Key.StartsWith(prefix))
                continue;

            var rest = pair.Key.Substring(prefix.Length);
            var separator = rest.IndexOf('/');

            if (separator < 0)
                result[pair.Key] = new LinkInfo(pair.Key, false, pair.Value.Length);
            else if (HandleRecursion && options.Recursive)
            {
                result[pair.Key] = new LinkInfo(pair.Key, false, pair.Value.Length);

                for (var i = separator; i >= 0; i = rest.IndexOf('/', i + 1))
                {
                    var child = prefix + rest.Substring(0, i);
                    result[child] = new LinkInfo(child, true, 0);
                }
            }
            else
            {
                var child = prefix + rest.Substring(0, separator);
                result[child] = new LinkInfo(child, true, 0);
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
        _objects[file.FullName] = buffer.ToArray();

        return new LinkInfo(file.FullName, false, _objects[file.FullName].Length);
    }
    public IFileLinkInfo MoveFile(FileLink source, FileLink destination, bool overwrite)
    {
        Items.Add(nameof(MoveFile));

        _objects[destination.FullName] = _objects[source.FullName];
        _objects.Remove(source.FullName);

        return new LinkInfo(destination.FullName, false, _objects[destination.FullName].Length);
    }
    public void DeleteFile(FileLink file)
    {
        Items.Add(nameof(DeleteFile));
        _objects.Remove(file.FullName);
    }

    public IFileSystemStructureLinkInfo CreateDirectory(DirectoryLink directory)
    {
        // A directory is only a prefix, so there is nothing to store - the call is recorded to prove the file system asked for it.
        Items.Add(nameof(CreateDirectory));
        return new LinkInfo(directory.FullName, true, 0);
    }
    public IFileSystemStructureLinkInfo MoveDirectory(DirectoryLink source, DirectoryLink destination)
    {
        Items.Add(nameof(MoveDirectory));

        var prefix = DirectoryPrefix(source.FullName);
        foreach (var key in _objects.Keys.Where(x => x.StartsWith(prefix)).ToList())
        {
            _objects[DirectoryPrefix(destination.FullName) + key.Substring(prefix.Length)] = _objects[key];
            _objects.Remove(key);
        }

        return new LinkInfo(destination.FullName, true, 0);
    }
    public void DeleteDirectory(DirectoryLink directory, bool recursive)
    {
        Items.Add(nameof(DeleteDirectory));

        var prefix = DirectoryPrefix(directory.FullName);
        foreach (var key in _objects.Keys.Where(x => x.StartsWith(prefix)).ToList())
            _objects.Remove(key);
    }

    public IFileSystemStructureLinkInfo UpdateMetadata(FileSystemStructureLink link, IFileSystemLinkMetadata metadata)
    {
        Items.Add(nameof(UpdateMetadata));
        return GetLinkInfo(link.FullName) ?? new LinkInfo(link.FullName, link.Type == FileSystemLinkType.Directory, 0);
    }

    private static string DirectoryPrefix(string fullName) => fullName.EndsWith("/") ? fullName : fullName + "/";

    public static FileSystem CreateFileSystem(FileSystemFlags flags, out PrefixFileSystemOperations operations)
    {
        operations = new PrefixFileSystemOperations();
        return new FileSystem(operations, flags);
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
        public FileHash Hash => FileHash.Empty;
        public long Length { get; } = length;
    }
}
