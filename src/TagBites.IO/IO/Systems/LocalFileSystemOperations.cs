using System.Runtime.InteropServices;
using TagBites.IO.Operations;
using Path = TagBites.Utils.Path;

namespace TagBites.IO.Systems;

internal class LocalFileSystemOperations :
    IFileSystemWriteOperations,
    IFileSystemAsyncWriteOperations,
    IFileSystemDirectReadWriteOperations,
    IFileSystemAsyncDirectReadWriteOperations,
    IFileSystemWatchOperations,
    IFileSystemCustomPathOperations,
    IFileSystemFeatureSupport
{
    public bool IsWindows { get; } = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);

    public string Kind => KnowFileSystemKind.Local;
    public string Name => Kind;

    public char DirectorySeparator => System.IO.Path.DirectorySeparatorChar;

    public FileSystemOperationsFeatures Features =>
        FileSystemOperationsFeatures.ReadOnlyAttribute
        | FileSystemOperationsFeatures.LastWriteTimeAttributes
        | FileSystemOperationsFeatures.ConcurrentWriteOperations
        | (IsWindows ? FileSystemOperationsFeatures.HiddenAttribute : default)
        | FileSystemOperationsFeatures.HierarchicalDirectories;


    public IFileSystemStructureLinkInfo? GetLinkInfo(string fullName)
    {
        var file = new FileInfo(fullName);
        if (file.Exists)
            return new LocalFileInfo(file);

        var directory = new DirectoryInfo(fullName);
        if (directory.Exists)
            return new LocalDirectoryInfo(directory);

        return null;
    }
    public Task<IFileSystemStructureLinkInfo?> GetLinkInfoAsync(string fullName) => Task.FromResult(GetLinkInfo(fullName));

    public void ReadFile(FileLink file, Stream stream)
    {
        using var fileStream = File.OpenRead(file.FullName);
        fileStream.CopyTo(stream);
    }
    public async Task ReadFileAsync(FileLink file, Stream stream)
    {
        var fileStream = File.OpenRead(file.FullName);

#if NETSTANDARD2_1 || NET5_0_OR_GREATER
        await using (fileStream.ConfigureAwait(false))
#else
        using (fileStream)
#endif
            await fileStream.CopyToAsync(stream).ConfigureAwait(false);
    }

    public IFileLinkInfo WriteFile(FileLink file, Stream stream, bool overwrite)
    {
        using (var fileStream = overwrite ? File.Create(file.FullName) : File.Open(file.FullName, FileMode.CreateNew))
            stream.CopyTo(fileStream);

        return (IFileLinkInfo)GetLinkInfo(file.FullName)!;
    }
    public async Task<IFileLinkInfo> WriteFileAsync(FileLink file, Stream stream, bool overwrite)
    {
        var fileStream = overwrite
            ? File.Create(file.FullName)
            : File.Open(file.FullName, FileMode.CreateNew);

#if NETSTANDARD2_1 || NET5_0_OR_GREATER
        await using (fileStream.ConfigureAwait(false))
#else
        using (fileStream)
#endif
            await stream.CopyToAsync(fileStream).ConfigureAwait(false);

        return (IFileLinkInfo)(await GetLinkInfoAsync(file.FullName).ConfigureAwait(false))!;
    }

    public FileAccess GetSupportedDirectAccess(FileLink file) => FileAccess.ReadWrite;
    public Stream OpenFileStream(FileLink file, FileAccess access, bool overwrite)
    {
        return access switch
        {
            FileAccess.Read => File.Open(file.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite),
            FileAccess.Write when overwrite => File.Create(file.FullName),
            FileAccess.Write => File.Open(file.FullName, FileMode.CreateNew, FileAccess.Write, FileShare.Read),
            FileAccess.ReadWrite => File.Open(file.FullName, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read),
            _ => throw new ArgumentOutOfRangeException(nameof(access), access, null)
        };
    }
    public Task<Stream> OpenFileStreamAsync(FileLink file, FileAccess access, bool overwrite) => Task.FromResult(OpenFileStream(file, access, overwrite));

    public IFileLinkInfo MoveFile(FileLink source, FileLink destination, bool overwrite)
    {
#if NET5_0_OR_GREATER
        File.Move(source.FullName, destination.FullName, overwrite);
#else

        if (overwrite && File.Exists(destination.FullName))
            File.Delete(destination.FullName);

        File.Move(source.FullName, destination.FullName);
#endif

        return new LocalFileInfo(new FileInfo(destination.FullName));
    }
    public Task<IFileLinkInfo> MoveFileAsync(FileLink source, FileLink destination, bool overwrite) => Task.FromResult(MoveFile(source, destination, overwrite));

    public void DeleteFile(FileLink file)
    {
        File.SetAttributes(file.FullName, FileAttributes.Normal);
        File.Delete(file.FullName);
    }
    public Task DeleteFileAsync(FileLink file)
    {
        DeleteFile(file);
        return Task.CompletedTask;
    }

    public IFileSystemStructureLinkInfo CreateDirectory(DirectoryLink directory) => new LocalDirectoryInfo(Directory.CreateDirectory(directory.FullName));
    public Task<IFileSystemStructureLinkInfo> CreateDirectoryAsync(DirectoryLink directory) => Task.FromResult(CreateDirectory(directory));

    public IFileSystemStructureLinkInfo MoveDirectory(DirectoryLink source, DirectoryLink destination)
    {
        Directory.Move(source.FullName, destination.FullName);
        return new LocalDirectoryInfo(new DirectoryInfo(destination.FullName));
    }
    public Task<IFileSystemStructureLinkInfo> MoveDirectoryAsync(DirectoryLink source, DirectoryLink destination) => Task.FromResult(MoveDirectory(source, destination));

    public void DeleteDirectory(DirectoryLink directory, bool recursive) => Directory.Delete(directory.FullName, recursive);
    public Task DeleteDirectoryAsync(DirectoryLink directory, bool recursive)
    {
        DeleteDirectory(directory, recursive);
        return Task.CompletedTask;
    }

    public IList<IFileSystemStructureLinkInfo> GetLinks(DirectoryLink directory, FileSystem.ListingOptions options)
    {
        options.SearchPatternHandled = true;
        options.RecursiveHandled = true;

        var searchPattern = !options.HasSearchPattern ? "*" : options.SearchPattern!;

        if (ToLocalInfo(directory) is not { } info)
            return [];

        return info
            .GetFileSystemInfos(searchPattern, options.Recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly)
            .Select(x => x is FileInfo fs ? (IFileSystemStructureLinkInfo)new LocalFileInfo(fs) : new LocalDirectoryInfo((DirectoryInfo)x))
            .ToList();
    }
    public Task<IList<IFileSystemStructureLinkInfo>> GetLinksAsync(DirectoryLink directory, FileSystem.ListingOptions options) => Task.FromResult(GetLinks(directory, options));

    public IFileSystemStructureLinkInfo UpdateMetadata(FileSystemStructureLink link, IFileSystemLinkMetadata metadata)
    {
        if (metadata.LastWriteTime.HasValue)
            File.SetLastWriteTime(link.FullName, metadata.LastWriteTime.Value);

        var info = ToLocalInfo(link)!;
        var attributes = info.Attributes;

        if (metadata.IsReadOnly.HasValue)
        {
            if (metadata.IsReadOnly.Value)
                attributes |= FileAttributes.ReadOnly;
            else
                attributes &= ~FileAttributes.ReadOnly;
        }

        if (metadata.IsHidden.HasValue)
        {
            if (metadata.IsHidden.Value)
                attributes |= FileAttributes.Hidden;
            else
                attributes &= ~FileAttributes.Hidden;
        }

        if (attributes != info.Attributes)
            File.SetAttributes(link.FullName, attributes);

        // link.Info is cached from before the update and does not refresh itself, so the current values need a fresh lookup.
        return GetLinkInfo(link.FullName)!;
    }
    public Task<IFileSystemStructureLinkInfo> UpdateMetadataAsync(FileSystemStructureLink link, IFileSystemLinkMetadata metadata) => Task.FromResult(UpdateMetadata(link, metadata));

    public IFileSystemLinkWatcher CreateFileWatcher(FileLink file, Func<IFileSystemLinkWatcher> localWatcherCreator) => new LocalWatcher(file);
    public IFileSystemLinkWatcher CreateDirectoryWatcher(DirectoryLink directory, bool recursive, Func<IFileSystemLinkWatcher> localWatcherCreator) => new LocalWatcher(directory, recursive);

    private static FileSystemInfo? ToLocalInfo(FileSystemStructureLink link)
    {
        return link is FileLink f
            ? ToLocalInfo(f)
            : ToLocalInfo((DirectoryLink)link);
    }
    private static FileInfo? ToLocalInfo(FileLink link) => (link.Info as LocalFileInfo)?.Info;
    private static DirectoryInfo? ToLocalInfo(DirectoryLink link) => (link.Info as LocalDirectoryInfo)?.Info;

    public string CorrectPath(string path) => Path.CorrectSeparators(path, DirectorySeparator, true);

    private class LocalFileInfo : IFileLinkInfo
    {
        public FileInfo Info => field ??= new FileInfo(FullName);
        public string FullName { get; }
        public bool Exists => Info.Exists;
        public bool? IsDirectory => false;

        public DateTime? CreationTime => Info.Exists ? Info.CreationTime : null;
        public DateTime? LastWriteTime => Info.Exists ? Info.LastWriteTime : null;
        public bool IsHidden => (Info.Attributes & FileAttributes.Hidden) != 0;
        public bool IsReadOnly => (Info.Attributes & FileAttributes.ReadOnly) != 0;

        public string ContentPath => FullName;
        public long Length => Info.Length;
        public FileHash Hash
        {
            get
            {
                if (!Exists)
                    return FileHash.Empty;

                if (field.IsEmpty)
                {
                    using var stream = File.Open(FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    field = new FileHash(FileHashAlgorithm.Md5, HashUtils.Md5(stream));
                }

                return field;
            }
        }

        public LocalFileInfo(FileInfo info)
        {
            Info = info;
            FullName = info.FullName;
        }
    }
    private class LocalDirectoryInfo : IFileSystemStructureLinkInfo
    {
        public DirectoryInfo Info => field ??= new DirectoryInfo(FullName);
        public string FullName { get; }
        public bool Exists => Info.Exists;
        public bool? IsDirectory => true;

        public DateTime? CreationTime => Info.Exists ? Info.CreationTime : null;
        public DateTime? LastWriteTime => Info.Exists ? Info.LastWriteTime : null;
        public bool IsHidden => (Info.Attributes & FileAttributes.Hidden) != 0;
        public bool IsReadOnly => false;

        public LocalDirectoryInfo(DirectoryInfo info)
        {
            Info = info;
            FullName = info.FullName;
        }
    }
    private class LocalWatcher : FileSystemLinkWatcher
    {
        private readonly HashSet<string> _pending = [];

        private FileSystemWatcher? Watcher { get; set; }

        public LocalWatcher(IFileSystemLink link, bool recursive = false)
            : base(link, recursive)
        {
            switch (link.Type)
            {
                case FileSystemLinkType.Directory:
                    Watcher = new FileSystemWatcher(link.FullName);
                    Watcher.IncludeSubdirectories = recursive;
                    break;

                case FileSystemLinkType.File:
                    var file = (FileLink)link;
                    var directoryName = file.DirectoryName ?? throw new NotSupportedException($"Watching {link.FullName} is not supported, the file has no parent directory.");
                    Watcher = new FileSystemWatcher(directoryName, file.Name);
                    break;

                default:
                    throw new NotSupportedException($"Watching {link.Type} is not supported.");
            }

            Watcher.Created += LocalWatcher_Created;
            Watcher.Changed += LocalWatcher_Changed;
            Watcher.Deleted += LocalWatcher_Deleted;
            Watcher.Renamed += LocalWatcher_Renamed;

            Watcher.EnableRaisingEvents = true;
        }


        private void LocalWatcher_Created(object sender, FileSystemEventArgs e) => OnCreated(e.FullPath);
        private void LocalWatcher_Changed(object sender, FileSystemEventArgs e)
        {
            var path = e.FullPath;

            lock (_pending)
                _pending.Add(path);

            Task.Run(async () =>
            {
                await Task.Delay(50).ConfigureAwait(false);

                bool call;
                lock (_pending)
                    call = _pending.Remove(path);

                if (call)
                    OnChanged(path);
            });
        }
        private void LocalWatcher_Deleted(object sender, FileSystemEventArgs e) => OnDeleted(e.FullPath);
        private void LocalWatcher_Renamed(object sender, RenamedEventArgs e) => OnMoved(e.OldFullPath, e.FullPath);

        protected override void Dispose(bool disposing)
        {
            if (!disposing)
                return;

            if (Watcher != null)
            {
                try
                {
                    Watcher.Dispose();
                }
                finally
                {
                    Watcher = null;
                }
            }
        }
    }
}
