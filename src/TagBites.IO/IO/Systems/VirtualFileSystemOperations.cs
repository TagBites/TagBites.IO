using TagBites.IO.Operations;

namespace TagBites.IO.Systems;

internal sealed class VirtualFileSystemOperations :
    IFileSystemWriteOperations,
    IFileSystemAsyncWriteOperations,
    IFileSystemDirectReadWriteOperations,
    IFileSystemAsyncDirectReadWriteOperations,
    IFileSystemHistoryOperations,
    IFileSystemAsyncHistoryOperations,
    IFileSystemWatchOperations,
    IFileSystemPermissionsOperations,
    IFileSystemFeatureSupport
{
    private VirtualDirectory Root { get; }

    public string Kind => KnowFileSystemKind.Virtual;
    public string? Name => null;

    public FileSystemOperationsFeatures Features =>
        FileSystemOperationsFeatures.HiddenAttribute
        | FileSystemOperationsFeatures.ReadOnlyAttribute
        | FileSystemOperationsFeatures.LastWriteTimeAttributes
        | FileSystemOperationsFeatures.ConcurrentWriteOperations
        | FileSystemOperationsFeatures.HierarchicalDirectories
        | FileSystemOperationsFeatures.RootedPaths;

    private VirtualFileSystemOperations(VirtualDirectory root) => Root = root;


    public IFileSystemStructureLinkInfo? GetLinkInfo(string fullName) => GetLinkInfoAsync(fullName).GetAwaiter().GetResult();
    public async Task<IFileSystemStructureLinkInfo?> GetLinkInfoAsync(string fullName)
    {
        if (fullName == PathUtils.DefaultSeparatorString)
            return Root.Root!.Info;

        var current = Root;
        var enumerator = new PathEnumerator(fullName);

        foreach (var part in enumerator)
        {
            await current.ResolveAsync().ConfigureAwait(false);

            switch (current.Find(part))
            {
                case VirtualDirectory d:
                    current = d;
                    break;

                case DirectoryLink d:
                    if (enumerator.Rest is { } relativePath)
                    {
                        var relative = IsValidPath(d, relativePath)
                            ? await d.GetExistingLinkAsync(relativePath).ConfigureAwait(false)
                            : null;
                        return relative != null
                            ? new RealLinkInfo(fullName, relative)
                            : new RealNotFoundInfo(fullName, d, relativePath);
                    }

                    return new RealLinkInfo(fullName, d);

                case FileLink file when enumerator.Rest == null:
                    return new RealLinkInfo(fullName, file);

                default:
                    return null;
            }
        }

        return new VirtualDirectoryInfo(fullName, current);
    }

    public void ReadFile(FileLink file, Stream stream) => ToRealFile(file).Read(stream);
    public Task ReadFileAsync(FileLink file, Stream stream) => ToRealFile(file).ReadAsync(stream);

    public IFileLinkInfo WriteFile(FileLink file, Stream stream, bool overwrite)
    {
        var realFile = ToRealFile(file);
        realFile.Write(stream, overwrite);
        return new RealLinkInfo(file.FullName, realFile);
    }
    public async Task<IFileLinkInfo> WriteFileAsync(FileLink file, Stream stream, bool overwrite)
    {
        var realFile = ToRealFile(file);
        await realFile.WriteAsync(stream, overwrite).ConfigureAwait(false);
        return new RealLinkInfo(file.FullName, realFile);
    }

    public FileAccess GetSupportedDirectAccess(FileLink file)
    {
        var realFile = ToRealFile(file);
        return realFile.FileSystem.DirectReadWriteOperations?.GetSupportedDirectAccess(realFile) ?? 0;
    }
    public Stream OpenFileStream(FileLink file, FileAccess access, bool overwrite)
    {
        var realFile = ToRealFile(file);
        return realFile.FileSystem.OpenFileStreamInternal(realFile, access, overwrite);
    }
    public Task<Stream> OpenFileStreamAsync(FileLink file, FileAccess access, bool overwrite)
    {
        var realFile = ToRealFile(file);
        return realFile.FileSystem.OpenFileStreamAsyncInternal(realFile, access, overwrite);
    }

    public IFileLinkInfo MoveFile(FileLink source, FileLink destination, bool overwrite)
    {
        var realSource = ToRealFile(source);
        var realDestination = ToRealFile(destination);
        realSource.Move(realDestination, true);
        return new RealLinkInfo(destination.FullName, realDestination);
    }
    public async Task<IFileLinkInfo> MoveFileAsync(FileLink source, FileLink destination, bool overwrite)
    {
        var realSource = ToRealFile(source);
        var realDestination = ToRealFile(destination);
        await realSource.MoveAsync(realDestination, true).ConfigureAwait(false);
        return new RealLinkInfo(destination.FullName, realDestination);
    }

    public IFileSystemStructureLinkInfo UpdateMetadata(FileSystemStructureLink link, IFileSystemLinkMetadata metadata)
    {
        var realLink = ToRealLink(link);
        realLink.UpdateMetadata(metadata);
        return new RealLinkInfo(link.FullName, realLink);
    }
    public async Task<IFileSystemStructureLinkInfo> UpdateMetadataAsync(FileSystemStructureLink link, IFileSystemLinkMetadata metadata)
    {
        var realLink = ToRealLink(link);
        await realLink.UpdateMetadataAsync(metadata).ConfigureAwait(false);
        return new RealLinkInfo(link.FullName, realLink);
    }

    public void DeleteFile(FileLink file)
    {
        ThrowIfOtherType(file);
        ToRealFile(file).Delete();
    }
    public Task DeleteFileAsync(FileLink file)
    {
        ThrowIfOtherType(file);
        return ToRealFile(file).DeleteAsync();
    }

    public IFileSystemStructureLinkInfo CreateDirectory(DirectoryLink directory)
    {
        var realDirectory = ToRealDirectory(directory);
        realDirectory.Create();
        return new RealLinkInfo(directory.FullName, realDirectory);
    }
    public async Task<IFileSystemStructureLinkInfo> CreateDirectoryAsync(DirectoryLink directory)
    {
        var realDirectory = ToRealDirectory(directory);
        await realDirectory.CreateAsync().ConfigureAwait(false);
        return new RealLinkInfo(directory.FullName, realDirectory);
    }

    public IList<IFileSystemStructureLinkInfo> GetLinks(DirectoryLink directory, FileSystem.ListingOptions options)
    {
        var fullName = directory.FullName;

        if (TryToVirtualDirectory(directory) is { } virtualDir)
        {
            virtualDir.ResolveAsync().GetAwaiter().GetResult();

            return virtualDir.Entries
                .Select(x => ToLinkInfo(fullName, x))
                .ToList();
        }

        if (GetRealLink(directory) is not DirectoryLink link)
            return [];

        var links = link.FileSystem.GetLinksCore(
            link.FileSystem.ReadOperations.GetLinks(link, options),
            link,
            options.Recursive);
        return links
            .Where(x => x.GetRelativeNameTo(link) != null)
            .Select(x => ToLinkInfo(fullName, link, x))
            .ToList();
    }
    public async Task<IList<IFileSystemStructureLinkInfo>> GetLinksAsync(DirectoryLink directory, FileSystem.ListingOptions options)
    {
        var fullName = directory.FullName;

        if (TryToVirtualDirectory(directory) is { } virtualDir)
        {
            await virtualDir.ResolveAsync().ConfigureAwait(false);

            return virtualDir.Entries
                .Select(x => ToLinkInfo(fullName, x))
                .ToList();
        }

        if (GetRealLink(directory) is not DirectoryLink link)
            return [];

        var links = link.FileSystem.GetLinksCore(
            await link.FileSystem.ReadOperationsAsync.GetLinksAsync(link, options).ConfigureAwait(false),
            link,
            options.Recursive);
        return links
            .Where(x => x.GetRelativeNameTo(link) != null)
            .Select(x => ToLinkInfo(fullName, link, x))
            .ToList();
    }

    public IFileSystemStructureLinkInfo MoveDirectory(DirectoryLink source, DirectoryLink destination)
    {
        var realSource = ToRealDirectory(source);
        var realDestination = ToRealDirectory(destination);
        realSource.Move(realDestination, LinkIdentity.IsSameResource(realSource, realDestination));
        return new RealLinkInfo(destination.FullName, realDestination);
    }
    public async Task<IFileSystemStructureLinkInfo> MoveDirectoryAsync(DirectoryLink source, DirectoryLink destination)
    {
        var realSource = ToRealDirectory(source);
        var realDestination = ToRealDirectory(destination);
        var isSameResource = await LinkIdentity.IsSameResourceAsync(realSource, realDestination).ConfigureAwait(false);
        await realSource.MoveAsync(realDestination, isSameResource).ConfigureAwait(false);
        return new RealLinkInfo(destination.FullName, realDestination);
    }

    public void DeleteDirectory(DirectoryLink directory, bool recursive)
    {
        ThrowIfOtherType(directory);
        ToRealDirectory(directory).Delete(recursive);
    }
    public Task DeleteDirectoryAsync(DirectoryLink directory, bool recursive)
    {
        ThrowIfOtherType(directory);
        return ToRealDirectory(directory).DeleteAsync(recursive);
    }
    private static void ThrowIfOtherType(FileSystemStructureLink link)
    {
        if (link.ExistsAsDifferentResource)
            throw new IOException($"'{link.FullName}' is not a {(link is FileLink ? "file" : "directory")}.");
    }

    public IFileVersionLinkInfo? GetFileVersionInfo(FileLink file, DateTime modifyTime)
    {
        var realFile = ToRealFile(file);
        realFile.FileSystem.CheckFileHistorySupport();

        var realInfo = realFile.FileSystem.HistoryOperations!.GetFileVersionInfo(realFile, modifyTime);
        if (realInfo == null)
            return null;

        var realVersionLink = new FileVersionLink(realFile, realInfo);
        return new RealFileVersionInfo(realVersionLink);
    }
    public async Task<IFileVersionLinkInfo?> GetFileVersionInfoAsync(FileLink file, DateTime modifyTime)
    {
        var realFile = ToRealFile(file);
        realFile.FileSystem.CheckFileHistorySupport();

        var realInfo = await realFile.FileSystem.HistoryOperationsAsync!.GetFileVersionInfoAsync(realFile, modifyTime).ConfigureAwait(false);
        if (realInfo == null)
            return null;

        var realVersionLink = new FileVersionLink(realFile, realInfo);
        return new RealFileVersionInfo(realVersionLink);
    }

    public Stream ReadFileVersion(FileVersionLink file) => ToRealFileVersion(file).Read();
    public Task<Stream> ReadFileVersionAsync(FileVersionLink file) => ToRealFileVersion(file).ReadAsync();

    public void DeleteFileVersion(FileVersionLink file) => ToRealFileVersion(file).Delete();
    public Task DeleteFileVersionAsync(FileVersionLink file) => ToRealFileVersion(file).DeleteAsync();

    public IList<IFileVersionLinkInfo> GetFileVersions(FileLink file)
    {
        var link = ToRealFile(file);
        var versions = link.GetHistoryVersions();
        return versions
            .Select(x => (IFileVersionLinkInfo)new RealFileVersionInfo(x))
            .ToList();
    }
    public async Task<IList<IFileVersionLinkInfo>> GetFileVersionsAsync(FileLink file)
    {
        var link = ToRealFile(file);
        var versions = await link.GetHistoryVersionsAsync().ConfigureAwait(false);
        return versions
            .Select(x => (IFileVersionLinkInfo)new RealFileVersionInfo(x))
            .ToList();
    }

    public IFileSystemLinkWatcher CreateFileWatcher(FileLink file, Func<IFileSystemLinkWatcher> localWatcherCreator)
    {
        var realFile = ToRealFile(file);
        var watcher = realFile.CreateWatcher();
        return new ProxyWatcher(file, watcher);
    }
    public IFileSystemLinkWatcher CreateDirectoryWatcher(DirectoryLink directory, bool recursive, Func<IFileSystemLinkWatcher> localWatcherCreator)
    {
        if (TryToVirtualDirectory(directory) is { })
            return localWatcherCreator();

        var realDirectory = ToRealDirectory(directory);
        var watcher = realDirectory.CreateWatcher(recursive);
        return new ProxyWatcher(directory, watcher);
    }

    public bool HasReadAccess(FileSystemStructureLink link) => HasAccessCore(link, true);
    public bool HasWriteAccess(FileSystemStructureLink link) => HasAccessCore(link, false);
    private static bool HasAccessCore(FileSystemStructureLink link, bool read)
    {
        switch (link)
        {
            case FileLink f:
                {
                    var rf = ToRealFile(f);
                    return rf.FileSystem.PermissionsOperations is not { } access
                           || (read ? access.HasReadAccess(rf) : access.HasWriteAccess(rf));
                }

            case DirectoryLink d:
                {
                    if (TryToVirtualDirectory(d) is { })
                        return true;

                    var rd = ToRealDirectory(d);
                    return rd.FileSystem.PermissionsOperations is not { } access
                           || (read ? access.HasReadAccess(rd) : access.HasWriteAccess(rd));
                }
        }

        return read;
    }

    public bool HasReadAccess(FileVersionLink link)
    {
        var real = ToRealFileVersion(link);
        return real.FileSystem.HistoryOperations!.HasReadAccess(real);
    }
    public bool HasWriteAccess(FileVersionLink link)
    {
        var real = ToRealFileVersion(link);
        return real.FileSystem.HistoryOperations!.HasWriteAccess(real);
    }

    private static IFileSystemStructureLinkInfo ToLinkInfo(string directory, VirtualDirectoryEntry x)
    {
        return x.Value is FileSystemStructureLink sl
            ? new RealLinkInfo(PathUtils.Combine(directory, x.Name), sl)
            : new VirtualDirectoryInfo(PathUtils.Combine(directory, x.Name), (VirtualDirectory)x.Value);
    }
    private static IFileSystemStructureLinkInfo ToLinkInfo(string directory, DirectoryLink realDirectory, FileSystemStructureLink sl)
    {
        var fullName = PathUtils.Combine(directory, sl.GetRelativeNameTo(realDirectory)!);
        return new RealLinkInfo(PathUtils.CorrectSeparators(fullName, PathUtils.DefaultSeparator), sl);
    }

    private static bool IsValidPath(DirectoryLink realDirectory, string relativePath)
    {
        var useHostRules = realDirectory.FileSystem.UsesDriveLetters;

        var fullName = realDirectory.FileSystem.GetPathPrefix(realDirectory.FullName) + relativePath;
        if (!PathUtils.IsValidDirectoryName(fullName, useHostRules))
            return false;

        return !useHostRules
            || relativePath.IndexOf(System.IO.Path.VolumeSeparatorChar) < 0 && (LocalFileSystemOperations.SkipsNormalization(fullName) || !LocalFileSystemOperations.HasTrimmedName(relativePath));
    }
    private static IFileSystemStructureLinkInfo GetInfo(FileSystemStructureLink link)
    {
        if (link.Info is FileSystem.NotFoundFileLinkInfo or FileSystem.NotFoundFileSystemLinkInfo)
            link.RefreshInfo();

        return link.Info;
    }
    public static FileSystemStructureLink? GetRealLink(FileSystemStructureLink link)
    {
        return GetInfo(link) switch
        {
            RealLinkInfo info => info.Link,
            RealNotFoundInfo info when !IsValidPath(info.Directory, info.DirectoryRelativePath) => null,
            RealNotFoundInfo info when link is FileLink => info.Directory.GetFile(info.DirectoryRelativePath),
            RealNotFoundInfo info => info.Directory.GetDirectory(info.DirectoryRelativePath),
            FileSystem.ExistsAsDifferentFileSystemLinkInfo when link.FileSystem.GetExisting(link.FullName)?.Info is RealLinkInfo { Link: var other } =>
                link is FileLink ? other.FileSystem.GetFile(other.FullName) : other.FileSystem.GetDirectory(other.FullName),
            _ => null
        };
    }
    private static FileSystemStructureLink ToRealLink(FileSystemStructureLink link)
    {
        return GetInfo(link) switch
        {
            RealLinkInfo info => info.Link,
            _ => throw new InvalidOperationException()
        };
    }
    private static FileLink ToRealFile(FileLink file)
    {
        return GetInfo(file) switch
        {
            RealLinkInfo { Link: FileLink f } => f,
            RealNotFoundInfo info => info.Directory.GetFile(info.DirectoryRelativePath),
            _ => GetRealLink(file) as FileLink ?? throw new InvalidOperationException()
        };
    }
    private static DirectoryLink ToRealDirectory(DirectoryLink file)
    {
        return GetInfo(file) switch
        {
            RealLinkInfo { Link: DirectoryLink d } => d,
            RealNotFoundInfo info => info.Directory.GetDirectory(info.DirectoryRelativePath),
            _ => GetRealLink(file) as DirectoryLink ?? throw new InvalidOperationException()
        };
    }
    private static FileVersionLink ToRealFileVersion(FileVersionLink file)
    {
        return file.Info switch
        {
            RealFileVersionInfo info => info.Version,
            _ => throw new InvalidOperationException()
        };
    }
    private static VirtualDirectory? TryToVirtualDirectory(DirectoryLink directory) => (GetInfo(directory) as VirtualDirectoryInfo)?.Directory;

    public static DirectoryLink CreateRoot(VirtualDirectory directory)
    {
        var operations = new VirtualFileSystemOperations(directory);
        var fs = new FileSystem(operations);

        return new DirectoryLink(fs, new VirtualDirectoryInfo(PathUtils.DefaultSeparatorString, directory));
    }

    private sealed class VirtualDirectoryInfo : IFileSystemStructureLinkInfo
    {
        public VirtualDirectory Directory { get; }

        public string FullName { get; }
        public bool Exists => true;
        public bool? IsDirectory => true;

        public DateTime? CreationTime => Directory.CreateTime;
        public DateTime? LastWriteTime => Directory.ModifyTime;

        public bool IsHidden => Directory.IsHidden;
        public bool IsReadOnly => Directory.IsReadOnly;

        public VirtualDirectoryInfo(string fullName, VirtualDirectory directory)
        {
            FullName = fullName;
            Directory = directory;
        }
    }
    internal sealed class RealLinkInfo : IFileLinkInfo
    {
        public FileSystemStructureLink Link { get; }

        public string FullName { get; }
        public bool Exists => Link.Exists;
        public bool? IsDirectory => Link.Type == FileSystemLinkType.Directory;

        public DateTime? CreationTime => Link.CreationTime;
        public DateTime? LastWriteTime => Link.ModifyTime;

        public bool IsHidden => Link.IsHidden;
        public bool IsReadOnly => Link.IsReadOnly;

        public string? ContentPath => ((FileLink)Link).ContentPath;
        public FileHash Hash => ((FileLink)Link).Hash;
        public long Length => ((FileLink)Link).Length;

        public RealLinkInfo(string fullName, FileSystemStructureLink link)
        {
            FullName = fullName;
            Link = link;
        }
    }
    private sealed class RealNotFoundInfo : IFileLinkInfo
    {
        public DirectoryLink Directory { get; }
        public string DirectoryRelativePath { get; }

        public string FullName { get; }
        public bool Exists => false;
        public bool? IsDirectory => null;

        public DateTime? CreationTime => null;
        public DateTime? LastWriteTime => null;

        public bool IsHidden => false;
        public bool IsReadOnly => false;

        public string? ContentPath => null;
        public FileHash Hash => FileHash.Empty;
        public long Length => 0;

        public RealNotFoundInfo(string fullName, DirectoryLink directory, string directoryRelativePath)
        {
            FullName = fullName;
            Directory = directory;
            DirectoryRelativePath = directoryRelativePath;
        }

    }
    private sealed class RealFileVersionInfo : IFileVersionLinkInfo
    {
        public FileVersionLink Version { get; }

        public bool Exists => Version.Exists;

        public DateTime CreationTime => Version.CreationTime;
        public DateTime ModifyTime => Version.ModifyTime;

        public string? ContentPath => Version.ContentPath;
        public FileHash Hash => Version.Hash;
        public long Length => Version.Length;

        public RealFileVersionInfo(FileVersionLink version) => Version = version;
    }

    private sealed class PathEnumerator
    {
        private readonly string _fullName;
        private int _start;
        private int _end;

        public string Current => _fullName.Substring(_start, _end - _start);
        public string? Rest => _end < _fullName.Length ? _fullName.Substring(_end + 1) : null;

        public PathEnumerator(string fullName)
        {
            _fullName = fullName;
            _end = fullName.Length == 0 || fullName[0] == PathUtils.DefaultSeparator ? 0 : -1;
        }


        public bool MoveNext()
        {
            if (_end >= _fullName.Length)
                return false;

            _start = _end + 1;
            _end = _fullName.IndexOf(PathUtils.DefaultSeparator, _start);
            if (_end < 0)
                _end = _fullName.Length;

            return _end >= _start;
        }

        public PathEnumerator GetEnumerator() => this;
    }

    internal class ProxyWatcher : IFileSystemLinkWatcher
    {
        private readonly IFileSystemLinkWatcher _watcher;

        public event EventHandler<FileSystemLinkChangeEventArgs>? Created;
        public event EventHandler<FileSystemLinkChangeEventArgs>? Changed;
        public event EventHandler<FileSystemLinkChangeEventArgs>? Deleted;
        public event EventHandler<FileSystemLinkMoveEventArgs>? Moved;

        public IFileSystemLink Link { get; }

        public ProxyWatcher(IFileSystemLink link, IFileSystemLinkWatcher watcher)
        {
            Link = link;

            _watcher = watcher;
            _watcher.Created += OnCreated;
            _watcher.Changed += OnChanged;
            _watcher.Deleted += OnDeleted;
            _watcher.Moved += OnMoved;
        }


        private void OnCreated(object? sender, FileSystemLinkChangeEventArgs e) => Created?.Invoke(this, new FileSystemLinkChangeEventArgs(Link, e.EventType));
        private void OnChanged(object? sender, FileSystemLinkChangeEventArgs e) => Changed?.Invoke(this, new FileSystemLinkChangeEventArgs(Link, e.EventType));
        private void OnDeleted(object? sender, FileSystemLinkChangeEventArgs e) => Deleted?.Invoke(this, new FileSystemLinkChangeEventArgs(Link, e.EventType));
        private void OnMoved(object? sender, FileSystemLinkMoveEventArgs e) => Moved?.Invoke(this, new FileSystemLinkMoveEventArgs(Link, e.Destination)); // TODO change destination

        public void Dispose() => _watcher.Dispose();
    }
}
