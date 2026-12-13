using System.Security.Cryptography;
using TagBites.IO.Operations;
using TagBites.IO.Streams;

namespace TagBites.IO.Systems;

internal class MemoryFileSystemOperations :
    IFileSystemWriteOperations,
    IFileSystemDirectReadWriteOperations,
    IFileSystemPermissionsOperations,
    IFileSystemFeatureSupport
{
    private readonly object _lock = new();
    private readonly MemoryDirectoryNode _root = new("");

    public string Kind => KnowFileSystemKind.Memory;
    public string? Name => null;

    public FileSystemOperationsFeatures Features =>
        FileSystemOperationsFeatures.HiddenAttribute
        | FileSystemOperationsFeatures.ReadOnlyAttribute
        | FileSystemOperationsFeatures.LastWriteTimeAttributes
        | FileSystemOperationsFeatures.ConcurrentWriteOperations
        | FileSystemOperationsFeatures.HierarchicalDirectories
        | FileSystemOperationsFeatures.RootedPaths;


    public IFileSystemStructureLinkInfo? GetLinkInfo(string fullName)
    {
        lock (_lock)
        {
            var node = FindNode(fullName);
            return node == null ? null : ToInfo(fullName, node);
        }
    }

    public void ReadFile(FileLink file, Stream stream)
    {
        lock (_lock)
        {
            if (FindNode(file.FullName) is not MemoryFileNode node)
                throw new FileNotFoundException("File not found.", file.FullName);

            stream.Write(node.Content, 0, node.Content.Length);
        }
    }
    public IFileLinkInfo WriteFile(FileLink file, Stream stream, bool overwrite)
    {
        lock (_lock)
        {
            var segments = SplitPath(file.FullName);
            var parent = FindParentDirectory(segments);
            var name = segments[segments.Length - 1];

            if (parent.Children.TryGetValue(name, out var existing))
            {
                if (existing is MemoryDirectoryNode)
                    throw new IOException($"A directory with the same name already exists: {file.FullName}");
                if (!overwrite)
                    throw new IOException($"File already exists: {file.FullName}");
            }

            using var ms = new MemoryStream();
            stream.CopyTo(ms);

            if (existing is not MemoryFileNode node)
            {
                // A brand-new node's LastWriteTime already matches CreationTime from its
                // constructor - only bump it here when overwriting previously existing content.
                node = new MemoryFileNode(name);
                parent.Children[name] = node;
            }
            else
            {
                node.LastWriteTime = DateTime.Now;
            }

            node.Content = ms.ToArray();

            return ToInfo(file.FullName, node);
        }
    }

    public FileAccess GetSupportedDirectAccess(FileLink file) => FileAccess.ReadWrite;
    public Stream OpenFileStream(FileLink file, FileAccess access, bool overwrite)
    {
        lock (_lock)
        {
            var segments = SplitPath(file.FullName);
            var parent = FindParentDirectory(segments);
            var fileName = segments[segments.Length - 1];
            parent.Children.TryGetValue(fileName, out var existing);

            switch (access)
            {
                case FileAccess.Read:
                    if (existing is not MemoryFileNode readNode)
                        throw new FileNotFoundException("File not found.", file.FullName);

                    return new MemoryStream(readNode.Content, false);

                case FileAccess.Write when existing != null && !overwrite:
                    throw new IOException($"File already exists: {file.FullName}");

                case FileAccess.Write:
                case FileAccess.ReadWrite:
                    {
                        var initialContent = access == FileAccess.ReadWrite && existing is MemoryFileNode rwNode
                            ? rwNode.Content
                            : [];

                        var ms = new MemoryStream();
                        ms.Write(initialContent, 0, initialContent.Length);
                        ms.Position = 0;

                        return new NotifyOnCloseStream(ms, () => CommitStream(parent, fileName, ms));
                    }

                default:
                    throw new ArgumentOutOfRangeException(nameof(access), access, null);
            }
        }
    }
    private void CommitStream(MemoryDirectoryNode parent, string fileName, MemoryStream stream)
    {
        lock (_lock)
        {
            if (!parent.Children.TryGetValue(fileName, out var node) || node is not MemoryFileNode fileNode)
            {
                fileNode = new MemoryFileNode(fileName);
                parent.Children[fileName] = fileNode;
            }
            else
            {
                fileNode.LastWriteTime = DateTime.Now;
            }

            fileNode.Content = stream.ToArray();
        }
    }

    public IFileLinkInfo MoveFile(FileLink source, FileLink destination, bool overwrite)
    {
        lock (_lock)
        {
            var sourceSegments = SplitPath(source.FullName);
            var sourceParent = FindParentDirectory(sourceSegments);
            var sourceName = sourceSegments[sourceSegments.Length - 1];

            if (!sourceParent.Children.TryGetValue(sourceName, out var node) || node is not MemoryFileNode fileNode)
                throw new FileNotFoundException("File not found.", source.FullName);

            var destSegments = SplitPath(destination.FullName);
            var destParent = FindParentDirectory(destSegments);
            var destName = destSegments[destSegments.Length - 1];

            if (destParent.Children.ContainsKey(destName) && !overwrite)
                throw new IOException($"File already exists: {destination.FullName}");

            sourceParent.Children.Remove(sourceName);
            fileNode.Name = destName;
            destParent.Children[destName] = fileNode;

            return ToInfo(destination.FullName, fileNode);
        }
    }
    public void DeleteFile(FileLink file)
    {
        lock (_lock)
        {
            var segments = SplitPath(file.FullName);
            var parent = FindParentDirectory(segments);
            parent.Children.Remove(segments[segments.Length - 1]);
        }
    }

    public IFileSystemStructureLinkInfo CreateDirectory(DirectoryLink directory)
    {
        lock (_lock)
        {
            var segments = SplitPath(directory.FullName);
            var parent = FindParentDirectory(segments);
            var name = segments[segments.Length - 1];

            if (!parent.Children.TryGetValue(name, out var node))
            {
                node = new MemoryDirectoryNode(name);
                parent.Children[name] = node;
            }
            else if (node is not MemoryDirectoryNode)
                throw new IOException($"A file with the same name already exists: {directory.FullName}");

            return ToInfo(directory.FullName, node);
        }
    }
    public IFileSystemStructureLinkInfo MoveDirectory(DirectoryLink source, DirectoryLink destination)
    {
        lock (_lock)
        {
            var sourceSegments = SplitPath(source.FullName);
            var sourceParent = FindParentDirectory(sourceSegments);
            var sourceName = sourceSegments[sourceSegments.Length - 1];

            if (!sourceParent.Children.TryGetValue(sourceName, out var node) || node is not MemoryDirectoryNode dirNode)
                throw new DirectoryNotFoundException($"Directory not found: {source.FullName}");

            var destSegments = SplitPath(destination.FullName);
            var destParent = FindParentDirectory(destSegments);
            var destName = destSegments[destSegments.Length - 1];

            if (destParent.Children.ContainsKey(destName))
                throw new IOException($"Directory already exists: {destination.FullName}");

            sourceParent.Children.Remove(sourceName);
            dirNode.Name = destName;
            destParent.Children[destName] = dirNode;

            return ToInfo(destination.FullName, dirNode);
        }
    }
    public void DeleteDirectory(DirectoryLink directory, bool recursive)
    {
        lock (_lock)
        {
            var segments = SplitPath(directory.FullName);
            var parent = FindParentDirectory(segments);
            var name = segments[segments.Length - 1];

            if (!parent.Children.TryGetValue(name, out var node) || node is not MemoryDirectoryNode dirNode)
                throw new DirectoryNotFoundException($"Directory not found: {directory.FullName}");

            if (!recursive && dirNode.Children.Count > 0)
                throw new IOException($"The directory is not empty: {directory.FullName}");

            parent.Children.Remove(name);
        }
    }

    public IList<IFileSystemStructureLinkInfo> GetLinks(DirectoryLink directory, FileSystem.ListingOptions options)
    {
        lock (_lock)
        {
            var items = new List<IFileSystemStructureLinkInfo>();

            if (FindNode(directory.FullName) is not MemoryDirectoryNode dir)
                return items;

            // No native recursive/pattern search, so let FileSystem walk subdirectories and filter itself.
            options.RecursiveHandled = false;

            foreach (var child in dir.Children.Values)
                items.Add(ToInfo(CombineFullName(directory.FullName, child.Name), child));

            return items;
        }
    }

    public IFileSystemStructureLinkInfo UpdateMetadata(FileSystemStructureLink link, IFileSystemLinkMetadata metadata)
    {
        lock (_lock)
        {
            var node = FindNode(link.FullName) ?? throw new FileNotFoundException("Link not found.", link.FullName);

            if (metadata.LastWriteTime.HasValue)
                node.LastWriteTime = metadata.LastWriteTime.Value;
            if (metadata.IsHidden.HasValue)
                node.IsHidden = metadata.IsHidden.Value;
            if (metadata.IsReadOnly.HasValue)
                node.IsReadOnly = metadata.IsReadOnly.Value;

            return ToInfo(link.FullName, node);
        }
    }

    public bool HasReadAccess(FileSystemStructureLink link) => true;
    public bool HasWriteAccess(FileSystemStructureLink link) => (link.Info as MemoryLinkInfo)?.IsReadOnly != true;

    private MemoryNode? FindNode(string fullName)
    {
        MemoryNode current = _root;
        foreach (var segment in SplitPath(fullName))
        {
            if (current is not MemoryDirectoryNode dir || !dir.Children.TryGetValue(segment, out current!))
                return null;
        }

        return current;
    }
    private MemoryDirectoryNode FindParentDirectory(string[] segments)
    {
        var current = _root;
        for (var i = 0; i < segments.Length - 1; i++)
        {
            if (!current.Children.TryGetValue(segments[i], out var child) || child is not MemoryDirectoryNode dir)
                throw new DirectoryNotFoundException($"Directory not found: {PathUtils.RootDirectory}{string.Join(PathUtils.DefaultSeparatorString, segments, 0, i + 1)}");

            current = dir;
        }

        return current;
    }
    private static string[] SplitPath(string fullName) => fullName.Split([PathUtils.DefaultSeparator], StringSplitOptions.RemoveEmptyEntries);
    private static string CombineFullName(string parentFullName, string name) => parentFullName == PathUtils.RootDirectory ? PathUtils.RootDirectory + name : parentFullName + PathUtils.DefaultSeparator + name;

    private static MemoryLinkInfo ToInfo(string fullName, MemoryNode node) => new(fullName, node);

    private class MemoryLinkInfo(string fullName, MemoryNode node) : IFileLinkInfo
    {
        public string FullName { get; } = fullName;
        public bool Exists => true;
        public bool? IsDirectory { get; } = node is MemoryDirectoryNode;
        public DateTime? CreationTime => node.CreationTime;
        public DateTime? LastWriteTime => node.LastWriteTime;
        public bool IsHidden => node.IsHidden;
        public bool IsReadOnly => node.IsReadOnly;

        public string ContentPath => FullName;
        public long Length => (node as MemoryFileNode)?.Content.Length ?? 0;
        public FileHash Hash
        {
            get
            {
                if (node is not MemoryFileNode fileNode)
                    return FileHash.Empty;

                using var md5 = MD5.Create();
                var hash = md5.ComputeHash(fileNode.Content);
                return new FileHash(FileHashAlgorithm.Md5, BitConverter.ToString(hash));
            }
        }
    }

    private sealed class MemoryDirectoryNode(string name) : MemoryNode(name)
    {
        public Dictionary<string, MemoryNode> Children { get; } = new(StringComparer.Ordinal);
    }
    private sealed class MemoryFileNode(string name) : MemoryNode(name)
    {
        public byte[] Content { get; set; } = [];
    }
    private abstract class MemoryNode
    {
        public string Name { get; set; }
        public DateTime CreationTime { get; set; }
        public DateTime LastWriteTime { get; set; }
        public bool IsHidden { get; set; }
        public bool IsReadOnly { get; set; }

        protected MemoryNode(string name)
        {
            Name = name;
            CreationTime = LastWriteTime = DateTime.Now;
        }
    }
}
