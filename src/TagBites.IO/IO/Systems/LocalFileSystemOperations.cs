using System.Runtime.InteropServices;
using TagBites.IO.Operations;

namespace TagBites.IO.Systems;

internal class LocalFileSystemOperations :
    IFileSystemWriteOperations,
    IFileSystemAsyncWriteOperations,
    IFileSystemDirectReadWriteOperations,
    IFileSystemAsyncDirectReadWriteOperations,
    IFileSystemWatchOperations,
    IFileSystemCustomPathOperations,
    IFileSystemHostPathOperations,
    IFileSystemFeatureSupport
{
    private static readonly char[] s_hostInvalidPathCharacters = Path.GetInvalidPathChars();
    private static readonly char[] s_hostInvalidNameCharacters = Path.GetInvalidFileNameChars();

    private bool IsWindows { get; } = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);

    public string Kind => KnowFileSystemKind.Local;
    public string Name => Kind;

    public char DirectorySeparator => Path.DirectorySeparatorChar;
    public bool IgnoresLetterCase => IsWindows;
    public char[] InvalidPathCharacters => IsWindows ? s_hostInvalidPathCharacters : PathUtils.InvalidPathCharacters;
    public char[] InvalidNameCharacters => IsWindows ? s_hostInvalidNameCharacters : PathUtils.InvalidNameCharacters;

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
            return new LocalFileInfo(file, file.FullName);

        var directory = new DirectoryInfo(fullName);
        if (directory.Exists)
            return new LocalDirectoryInfo(directory, directory.FullName);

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
        DemandStorableName(file);

        using (var fileStream = overwrite ? File.Create(file.FullName) : File.Open(file.FullName, FileMode.CreateNew))
            stream.CopyTo(fileStream);

        return new LocalFileInfo(new FileInfo(file.FullName), file.FullName);
    }
    public async Task<IFileLinkInfo> WriteFileAsync(FileLink file, Stream stream, bool overwrite)
    {
        DemandStorableName(file);

        var fileStream = overwrite
            ? File.Create(file.FullName)
            : File.Open(file.FullName, FileMode.CreateNew);

#if NETSTANDARD2_1 || NET5_0_OR_GREATER
        await using (fileStream.ConfigureAwait(false))
#else
        using (fileStream)
#endif
            await stream.CopyToAsync(fileStream).ConfigureAwait(false);

        return new LocalFileInfo(new FileInfo(file.FullName), file.FullName);
    }

    public FileAccess GetSupportedDirectAccess(FileLink file) => FileAccess.ReadWrite;
    public Stream OpenFileStream(FileLink file, FileAccess access, bool overwrite)
    {
        if (access != FileAccess.Read)
            DemandStorableName(file);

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
        DemandStorableName(source);
        DemandStorableName(destination);

#if NET5_0_OR_GREATER
        if (overwrite && CanBeHardLinks(source.FullName, destination.FullName))
            ReplaceFile(source.FullName, destination.FullName);
        else
            MoveFile(source.FullName, destination.FullName, overwrite);
#else
        if (overwrite && File.Exists(destination.FullName))
            ReplaceFile(source.FullName, destination.FullName);
        else
            File.Move(source.FullName, destination.FullName);
#endif

        return new LocalFileInfo(new FileInfo(destination.FullName), destination.FullName);
    }
    public Task<IFileLinkInfo> MoveFileAsync(FileLink source, FileLink destination, bool overwrite) => Task.FromResult(MoveFile(source, destination, overwrite));
#if NET5_0_OR_GREATER
    private void MoveFile(string fileName, string newFileName, bool overwrite)
    {
        try
        {
            File.Move(fileName, newFileName, overwrite);
        }
        catch (UnauthorizedAccessException) when (overwrite && File.Exists(fileName) && File.Exists(newFileName))
        {
            ReplaceFile(fileName, newFileName);
        }
    }
    private bool CanBeHardLinks(string fileName, string otherFileName)
    {
        // Outside Windows a rename between two hard links of one file succeeds and leaves both names
        if (IsWindows)
            return false;

        var file = new FileInfo(fileName);
        var otherFile = new FileInfo(otherFileName);
        return file.Exists && otherFile.Exists && file.Length == otherFile.Length && file.LastWriteTimeUtc == otherFile.LastWriteTimeUtc;
    }
#endif
    private void ReplaceFile(string fileName, string replacedFileName)
    {
        var temporaryFileName = Path.Combine(Path.GetDirectoryName(replacedFileName)!, Path.GetRandomFileName());
        File.Move(replacedFileName, temporaryFileName);

        try
        {
            File.Move(fileName, replacedFileName);
        }
        catch (Exception exception)
        {
            // Outside Windows the new name can exist although the old one could not be removed
            if (File.Exists(fileName))
                File.Delete(replacedFileName);

            File.Move(temporaryFileName, replacedFileName);

            // Two paths of one file, e.g. through a linked directory
            if (exception is FileNotFoundException && File.Exists(fileName))
                return;

            throw;
        }

        var attributes = File.GetAttributes(temporaryFileName);
        var isReadOnly = IsWindows && (attributes & FileAttributes.ReadOnly) != 0;
        try
        {
            if (isReadOnly)
                File.SetAttributes(temporaryFileName, FileAttributes.Normal);

            File.Delete(temporaryFileName);
        }
        catch
        {
            File.Move(replacedFileName, fileName);
            File.Move(temporaryFileName, replacedFileName);
            if (isReadOnly)
                File.SetAttributes(replacedFileName, attributes);

            throw;
        }
    }

    public void DeleteFile(FileLink file)
    {
        DemandStorableName(file);

        File.SetAttributes(file.FullName, FileAttributes.Normal);
        File.Delete(file.FullName);
    }
    public Task DeleteFileAsync(FileLink file)
    {
        DeleteFile(file);
        return Task.CompletedTask;
    }

    public IFileSystemStructureLinkInfo CreateDirectory(DirectoryLink directory)
    {
        DemandStorableName(directory);
        return new LocalDirectoryInfo(Directory.CreateDirectory(directory.FullName), directory.FullName);
    }
    public Task<IFileSystemStructureLinkInfo> CreateDirectoryAsync(DirectoryLink directory) => Task.FromResult(CreateDirectory(directory));

    public IFileSystemStructureLinkInfo MoveDirectory(DirectoryLink source, DirectoryLink destination)
    {
        DemandStorableName(source);
        DemandStorableName(destination);

        Directory.Move(source.FullName, destination.FullName);
        return new LocalDirectoryInfo(new DirectoryInfo(destination.FullName), destination.FullName);
    }
    public Task<IFileSystemStructureLinkInfo> MoveDirectoryAsync(DirectoryLink source, DirectoryLink destination) => Task.FromResult(MoveDirectory(source, destination));

    public void DeleteDirectory(DirectoryLink directory, bool recursive)
    {
        DemandStorableName(directory);
        Directory.Delete(directory.FullName, recursive);
    }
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
            .Select(x => ToLinkInfo(x, GetChildName(x)))
            .ToList();

        string GetChildName(FileSystemInfo child)
        {
            if (!PathUtils.IsParentDirectory(info.FullName, child.FullName, DirectorySeparator))
                throw new InvalidOperationException($"Link '{child.FullName}' is not child of '{directory.FullName}'.");

            return Path.Combine(directory.FullName, child.FullName.Substring(info.FullName.Length).TrimStart(DirectorySeparator));
        }
    }
    public Task<IList<IFileSystemStructureLinkInfo>> GetLinksAsync(DirectoryLink directory, FileSystem.ListingOptions options) => Task.FromResult(GetLinks(directory, options));

    public IFileSystemStructureLinkInfo UpdateMetadata(FileSystemStructureLink link, IFileSystemLinkMetadata metadata)
    {
        DemandStorableName(link);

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
        return ToLinkInfo(link is FileLink ? new FileInfo(link.FullName) : new DirectoryInfo(link.FullName), link.FullName);
    }
    public Task<IFileSystemStructureLinkInfo> UpdateMetadataAsync(FileSystemStructureLink link, IFileSystemLinkMetadata metadata) => Task.FromResult(UpdateMetadata(link, metadata));

    public IFileSystemLinkWatcher CreateFileWatcher(FileLink file, Func<IFileSystemLinkWatcher> localWatcherCreator) => new LocalWatcher(file);
    public IFileSystemLinkWatcher CreateDirectoryWatcher(DirectoryLink directory, bool recursive, Func<IFileSystemLinkWatcher> localWatcherCreator) => new LocalWatcher(directory, recursive);

    public string CorrectPath(string path) => IsWindows ? WindowsPathUtils.CorrectPath(path, DirectorySeparator) : PathUtils.CorrectSeparators(path, DirectorySeparator, true);
    public string GetFileName(string path) => IsWindows ? WindowsPathUtils.GetFileName(path) : PathUtils.GetFileName(path);
    public string? GetDirectoryName(string path) => IsWindows ? WindowsPathUtils.GetDirectoryName(path) : PathUtils.GetDirectoryName(path);
    public string CombinePath(string path1, string path2) => IsWindows ? WindowsPathUtils.Combine(path1, path2, DirectorySeparator) : PathUtils.Combine(path1, path2, DirectorySeparator);
    public string GetComparableName(string fullName)
    {
        if (fullName.Length == 0)
            return fullName;

#if !NET5_0_OR_GREATER
        if (IsWindows && fullName.LastIndexOf(Path.VolumeSeparatorChar) > 1 || !PathUtils.IsValidDirectoryName(fullName, s_hostInvalidPathCharacters))
            return fullName;
#endif

        return Path.GetFullPath(fullName);
    }
    public FileSystemStructureLink GetStorageLink(FileSystemStructureLink link)
    {
        var fileSystem = link.FileSystem.Operations is LocalFileSystemOperations || link.Info is LocalFileInfo or LocalDirectoryInfo
            ? FileSystem.Local
            : link.FileSystem;
        var fullName = GetComparableName(link.FullName);

        return link is FileLink
            ? new FileLink(fileSystem, fullName)
            : new DirectoryLink(fileSystem, fullName);
    }

    public bool IsValidRelativePath(string fullName, string relativePath) => !IsWindows || WindowsPathUtils.IsValidRelativePath(fullName, relativePath);
    public void DemandStorableName(FileSystemStructureLink link)
    {
        if (IsWindows)
            WindowsPathUtils.DemandStorableName(link.FullName);
    }

    private static IFileSystemStructureLinkInfo ToLinkInfo(FileSystemInfo info, string fullName)
    {
        return info is FileInfo file
            ? new LocalFileInfo(file, fullName)
            : new LocalDirectoryInfo((DirectoryInfo)info, fullName);
    }
    private static FileSystemInfo? ToLocalInfo(FileSystemStructureLink link)
    {
        return link is FileLink f
            ? ToLocalInfo(f)
            : ToLocalInfo((DirectoryLink)link);
    }
    private static FileInfo? ToLocalInfo(FileLink link) => (link.Info as LocalFileInfo)?.Info;
    private static DirectoryInfo? ToLocalInfo(DirectoryLink link) => (link.Info as LocalDirectoryInfo)?.Info;

    private class LocalFileInfo : IFileLinkInfo
    {
        public FileInfo Info { get; }
        public string FullName { get; }
        public bool Exists => Info.Exists;
        public bool? IsDirectory => false;

        public DateTime? CreationTime => Info.Exists ? Info.CreationTime : null;
        public DateTime? LastWriteTime => Info.Exists ? Info.LastWriteTime : null;
        public bool IsHidden => (Info.Attributes & FileAttributes.Hidden) != 0;
        public bool IsReadOnly => (Info.Attributes & FileAttributes.ReadOnly) != 0;

        public string ContentPath => Info.FullName;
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

        public LocalFileInfo(FileInfo info, string fullName)
        {
            Info = info;
            FullName = fullName;
        }
    }
    private class LocalDirectoryInfo : IFileSystemStructureLinkInfo
    {
        public DirectoryInfo Info { get; }
        public string FullName { get; }
        public bool Exists => Info.Exists;
        public bool? IsDirectory => true;

        public DateTime? CreationTime => Info.Exists ? Info.CreationTime : null;
        public DateTime? LastWriteTime => Info.Exists ? Info.LastWriteTime : null;
        public bool IsHidden => (Info.Attributes & FileAttributes.Hidden) != 0;
        public bool IsReadOnly => false;

        public LocalDirectoryInfo(DirectoryInfo info, string fullName)
        {
            Info = info;
            FullName = fullName;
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
