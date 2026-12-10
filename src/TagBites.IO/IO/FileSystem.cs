using TagBites.IO.Operations;
using TagBites.IO.Streams;
using TagBites.IO.Systems;

namespace TagBites.IO;

internal enum FileSystemLinkTransferMode
{
    Copy,
    Move,
    Sync,
    FullSync
}

/// <summary>
/// Specifies the file system conflict resolve mode.
/// </summary>
public enum FileSystemConflictResolveMode
{
    /// <summary>
    /// Skip.
    /// </summary>
    Skip,
    /// <summary>
    /// Overwrite.
    /// </summary>
    Overwrite,
    /// <summary>
    /// Merge directories.
    /// </summary>
    MergeDirectories,
    /// <summary>
    /// Change source name.
    /// </summary>
    ChangeSourceName,
    /// <summary>
    /// Error.
    /// </summary>
    Error
}
/// <summary>
/// Represents the method that file system resolves conflict.
/// </summary>
/// <param name="source">The source link to file/directory/file version</param>
/// <param name="destination">The destination link to file/directory/file version.</param>
/// <returns>A <see cref="FileSystemConflictResolveMode"/> value represents the file system conflict resolve mode.</returns>
public delegate FileSystemConflictResolveMode FileSystemConflictResolveDelegate(IFileSystemLink source, IFileSystemLink destination);

/// <summary>
/// Specifies the file system exception resolve mode.
/// </summary>
[PublicAPI]
public enum FileSystemExceptionResolveMode
{
    /// <summary>
    /// Leaves the failed item unprocessed and continues with the next one.
    /// </summary>
    Skip,
    /// <summary>
    /// Attempts the failed operation again.
    /// </summary>
    Retry,
    /// <summary>
    /// Stops the operation and rethrows the exception to the caller.
    /// </summary>
    Error
}
/// <summary>
/// Represents the method that file system resolves exceptions.
/// </summary>
/// <param name="source">The source link to file/directory/file version.</param>
/// <param name="destination">The destination link to file/directory/file version.</param>
/// <param name="exception">The error that occurs during a file system operations.</param>
/// <param name="attempt">The number of attempts to resolve the error</param>
/// <returns></returns>
public delegate FileSystemExceptionResolveMode FileSystemExceptionResolveDelegate(IFileSystemLink source, IFileSystemLink destination, Exception exception, int attempt);

/// <summary>
/// Represents the method that compares two links to files/directories.
/// </summary>
/// <param name="item1">The first link to file/directory.</param>
/// <param name="item2">The second link to file/directory.</param>
/// <returns><see langword="true" /> if two links to files/directories are equal; otherwise, <see langword="false" />. If no value is set, returns a null reference.</returns>
public delegate bool? FileLinkContentEqualityComparer(IFileResourceLink item1, IFileResourceLink item2);

/// <summary>
/// Represents the file system contains the procedures that are used to perform file, directory or file version operations.
/// </summary>
[PublicAPI]
public sealed class FileSystem : IDisposable
{
    /// <summary>
    /// Gets the local file system.
    /// </summary>
    /// <returns>A <see cref="FileSystem"/> object representing the local file system.</returns>
    public static FileSystem Local { get; } = new(new LocalFileSystemOperations());

    internal char DirectorySeparator { get; }
    internal string DirectorySeparatorString { get; }
    internal bool UsesDriveLetters { get; }

    /// <summary>
    /// Occurs when a file/directory is creating.
    /// </summary>
    public event EventHandler<FileSystemLinkChangeEventArgs>? Creating;
    /// <summary>
    /// Occurs when a file/directory is created.
    /// </summary>
    public event EventHandler<FileSystemLinkChangeEventArgs>? Created;
    /// <summary>
    /// Occurs when a file/directory is changing.
    /// </summary>
    public event EventHandler<FileSystemLinkChangeEventArgs>? Changing;
    /// <summary>
    /// Occurs when a file/directory is changed.
    /// </summary>
    public event EventHandler<FileSystemLinkChangeEventArgs>? Changed;
    /// <summary>
    /// Occurs when a file/directory is moving.
    /// </summary>
    public event EventHandler<FileSystemLinkMoveEventArgs>? Moving;
    /// <summary>
    /// Occurs when a file/directory is moved.
    /// </summary>
    public event EventHandler<FileSystemLinkMoveEventArgs>? Moved;
    /// <summary>
    /// Occurs when a file/directory is deleting.
    /// </summary>
    public event EventHandler<FileSystemLinkChangeEventArgs>? Deleting;
    /// <summary>
    /// Occurs when a file/directory is deleted.
    /// </summary>
    public event EventHandler<FileSystemLinkChangeEventArgs>? Deleted;

    internal IFileSystemOperations SourceOperations { get; }
    internal IFileSystemOperations Operations => ReadOperations;
    internal IFileSystemReadOperations ReadOperations { get; }
    internal IFileSystemAsyncReadOperations ReadOperationsAsync { get; }
    internal IFileSystemWriteOperations? WriteOperations { get; }
    internal IFileSystemDirectReadWriteOperations? DirectReadWriteOperations { get; }
    internal IFileSystemAsyncDirectReadWriteOperations? DirectReadWriteOperationsAsync { get; }
    internal IFileSystemAsyncWriteOperations? WriteOperationsAsync { get; }
    internal IFileSystemHistoryOperations? HistoryOperations { get; }
    internal IFileSystemAsyncHistoryOperations? HistoryOperationsAsync { get; }
    internal IFileSystemWatchOperations? WatchOperations { get; }
    internal IFileSystemPermissionsOperations? PermissionsOperations { get; }
    internal IFileSystemCustomPathOperations? CustomPathOperation { get; }

    /// <summary>
    /// Gets whether file system supports permissions.
    /// </summary>
    internal bool SupportsPermissions => PermissionsOperations != null;
    /// <summary>
    /// Gets whether file system supports watch operations.
    /// </summary>
    internal bool SupportsWatcher => WatchOperations != null;

    /// <summary>
    /// Gets the optional features supported by the file system.
    /// </summary>
    public FileSystemFeatures Features
    {
        get
        {
            var features = (FileSystemFeatures)OperationsFeatures | FileSystemFeatures.AsynchronousCalls;

            if (SupportsWriteOperations)
                features |= FileSystemFeatures.WriteOperations;

            if (SupportsPermissions)
                features |= FileSystemFeatures.Permissions;

            if (SupportsWatcher)
                features |= FileSystemFeatures.Watcher;

            if (SupportsSynchronousCalls)
                features |= FileSystemFeatures.SynchronousCalls;

            return features;
        }
    }
    /// <summary>
    /// Gets the optional features declared by the underlying operations.
    /// </summary>
    internal FileSystemOperationsFeatures OperationsFeatures => (SourceOperations as IFileSystemFeatureSupport)?.Features ?? default;
    /// <summary>
    /// Gets whether file system supports hidden metadata.
    /// </summary>
    internal bool SupportsHiddenAttribute => (OperationsFeatures & FileSystemOperationsFeatures.HiddenAttribute) != 0;
    /// <summary>
    /// Gets whether file system supports readonly metadata.
    /// </summary>
    internal bool SupportsReadOnlyAttribute => (OperationsFeatures & FileSystemOperationsFeatures.ReadOnlyAttribute) != 0;
    /// <summary>
    /// Gets whether file system supports last write time metadata.
    /// </summary>
    internal bool SupportsLastWriteTimeAttributes => (OperationsFeatures & FileSystemOperationsFeatures.LastWriteTimeAttributes) != 0;
    /// <summary>
    /// Gets whether file system supports sync operations (including when sync over async is possible).
    /// </summary>
    internal bool SupportsSynchronousCalls { get; }
    /// <summary>
    /// Gets whether file system supports write operations.
    /// </summary>
    internal bool SupportsWriteOperations => WriteOperations != null || WriteOperationsAsync != null;
    /// <summary>
    /// Gets whether write operations can run concurrently with other operations.
    /// When <c>false</c>, a write operation waits until every open read stream is closed.
    /// </summary>
    internal bool SupportsConcurrentWriteOperations => (OperationsFeatures & FileSystemOperationsFeatures.ConcurrentWriteOperations) != 0;

    internal bool IsBrowserEnvironment { get; }
    internal bool HasHierarchicalDirectories => (OperationsFeatures & FileSystemOperationsFeatures.HierarchicalDirectories) != 0;
    internal bool HasRootedPaths { get; }

    /// <summary>
    /// Gets a kind of the filesystem.
    /// </summary>
    public string Kind => Operations.Kind;
    /// <summary>
    /// Gets a name of the filesystem.
    /// </summary>
    public string? Name => Operations.Name;
    /// <summary>
    /// Gets a link to the top directory of the file system, or <c>null</c> when the file system has no single top directory.
    /// </summary>
    /// <remarks>
    /// Reading this property asks the file system to resolve the directory separator.
    /// The returned link carries the loaded information, so <see cref="FileSystemStructureLink.Exists"/> costs no further request.
    /// The local file system on Windows has no single top directory, because a path made only of the separator resolves against the current drive.
    /// </remarks>
    public DirectoryLink? Root
    {
        get
        {
            var info = ReadOperations.GetLinkInfo(DirectorySeparatorString);

            return info != null && CorrectPathInternal(info.FullName) == DirectorySeparatorString
                ? new DirectoryLink(this, info)
                : null;
        }
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="FileSystem"/> class for a specified file system operations.
    /// </summary>
    /// <param name="operations">The operations for file system.</param>
    public FileSystem(IFileSystemOperations operations)
    {
        SourceOperations = operations ?? throw new ArgumentNullException(nameof(operations));

        if (operations is ProxyFileSystemOperations proxy)
        {
            ReadOperations = proxy;
            ReadOperationsAsync = proxy;

            WriteOperations = proxy.System.WriteOperations != null ? proxy : null;
            WriteOperationsAsync = proxy.System.WriteOperationsAsync != null ? proxy : null;

            DirectReadWriteOperations = proxy.System.DirectReadWriteOperations != null ? proxy : null;
            DirectReadWriteOperationsAsync = proxy.System.DirectReadWriteOperationsAsync != null ? proxy : null;

            HistoryOperations = proxy.System.HistoryOperations != null ? proxy : null;
            HistoryOperationsAsync = proxy.System.HistoryOperationsAsync != null ? proxy : null;

            WatchOperations = proxy.System.WatchOperations != null ? proxy : null;
            PermissionsOperations = proxy.System.PermissionsOperations != null ? proxy : null;

            SupportsSynchronousCalls = proxy.System.SupportsSynchronousCalls;

            CustomPathOperation = proxy.System.CustomPathOperation;
            UsesDriveLetters = proxy.System.UsesDriveLetters;
        }
        else
        {
            ReadOperations = operations as IFileSystemReadOperations ?? new AsyncToSyncReadOperationsWrapper((IFileSystemAsyncReadOperations)operations);
            ReadOperationsAsync = operations as IFileSystemAsyncReadOperations ?? new SyncToAsyncReadOperationsWrapper((IFileSystemReadOperations)operations);

            WriteOperations = operations as IFileSystemWriteOperations ?? (operations is IFileSystemAsyncWriteOperations aw ? new AsyncToSyncWriteOperationsWrapper(aw) : null);
            WriteOperationsAsync = operations as IFileSystemAsyncWriteOperations ?? (operations is IFileSystemWriteOperations sw ? new SyncToAsyncWriteOperationsWrapper(sw) : null);

            DirectReadWriteOperations = operations as IFileSystemDirectReadWriteOperations ?? (operations is IFileSystemAsyncDirectReadWriteOperations ad ? new AsyncToSyncDirectReadWriteOperationsWrapper(ad) : null);
            DirectReadWriteOperationsAsync = operations as IFileSystemAsyncDirectReadWriteOperations ?? (operations is IFileSystemDirectReadWriteOperations sd ? new SyncToAsyncDirectReadWriteOperationsWrapper(sd) : null);

            HistoryOperations = operations as IFileSystemHistoryOperations ?? (operations is IFileSystemAsyncHistoryOperations ah ? new AsyncToSyncHistoryOperationsWrapper(ah) : null);
            HistoryOperationsAsync = operations as IFileSystemAsyncHistoryOperations ?? (operations is IFileSystemHistoryOperations sh ? new SyncToAsyncHistoryOperationsWrapper(sh) : null);

            WatchOperations = operations as IFileSystemWatchOperations;
            PermissionsOperations = operations as IFileSystemPermissionsOperations;

            SupportsSynchronousCalls = operations is IFileSystemReadOperations;

            CustomPathOperation = operations as IFileSystemCustomPathOperations;
            UsesDriveLetters = operations is LocalFileSystemOperations { IsWindows: true };
        }

        // Cache
        DirectorySeparator = CustomPathOperation?.DirectorySeparator ?? PathUtils.DefaultSeparator;
        DirectorySeparatorString = DirectorySeparator.ToString();
        HasRootedPaths = (OperationsFeatures & FileSystemOperationsFeatures.RootedPaths) != 0;

#if NET5_0_OR_GREATER
        IsBrowserEnvironment = OperatingSystem.IsBrowser();
#endif
        SupportsSynchronousCalls |= !IsBrowserEnvironment;
    }


    /// <summary>
    /// Returns a link to existing file/directory.
    /// </summary>
    /// <param name="fullName">Full name including directory.</param>
    public FileSystemStructureLink? GetExisting(string fullName)
    {
        PathUtils.ArgumentIsValidDirectoryName(fullName, nameof(fullName), UsesDriveLetters);

        var info = ReadOperations.GetLinkInfo(CorrectPathInternal(fullName));
        return GetExistingCore(info);
    }
    /// <summary>
    /// Returns a link to existing file/directory with loaded information.
    /// </summary>
    /// <param name="fullName">Full name including directory.</param>
    public async Task<FileSystemStructureLink?> GetExistingAsync(string fullName)
    {
        PathUtils.ArgumentIsValidDirectoryName(fullName, nameof(fullName), UsesDriveLetters);

        fullName = CorrectPathInternal(fullName);
        var info = await ReadOperationsAsync.GetLinkInfoAsync(fullName).ConfigureAwait(false);
        return GetExistingCore(info);
    }
    private FileSystemStructureLink? GetExistingCore(IFileSystemStructureLinkInfo? info)
    {
        if (info is not { Exists: true }
            || info.IsDirectory is not { } isDirectory
            || !isDirectory && info is not IFileLinkInfo)
        {
            return null;
        }

        if (isDirectory)
            return new DirectoryLink(this, info);

        return new FileLink(this, (IFileLinkInfo)info);
    }

    /// <summary>
    /// Returns a link to file.
    /// </summary>
    /// <param name="fullName">Full name including directory.</param>
    public FileLink GetFile(string fullName)
    {
        PathUtils.ArgumentIsValidFullFileName(fullName, nameof(fullName), UsesDriveLetters);

        return new FileLink(this, CorrectPathInternal(fullName));
    }
    /// <summary>
    /// Returns a link to file with loaded information.
    /// </summary>
    /// <param name="fullName">Full name including directory.</param>
    /// <remarks>The returned link carries the same <see cref="FileSystemStructureLink.FullName"/> as the one from <see cref="GetFile"/>.</remarks>
    public async Task<FileLink> GetFileAsync(string fullName)
    {
        PathUtils.ArgumentIsValidFullFileName(fullName, nameof(fullName), UsesDriveLetters);

        var file = new FileLink(this, CorrectPathInternal(fullName));
        await file.LoadInfoAsync().ConfigureAwait(false);

        return file;
    }

    /// <summary>
    /// Returns a link to directory.
    /// </summary>
    /// <param name="fullName">Full name including parent directories.</param>
    public DirectoryLink GetDirectory(string fullName)
    {
        PathUtils.ArgumentIsValidDirectoryName(fullName, nameof(fullName), UsesDriveLetters);
        return new DirectoryLink(this, CorrectPathInternal(fullName));
    }
    /// <summary>
    /// Returns a link to directory with loaded information.
    /// </summary>
    /// <param name="fullName">Full name including parent directories.</param>
    /// <remarks>The returned link carries the same <see cref="FileSystemStructureLink.FullName"/> as the one from <see cref="GetDirectory"/>.</remarks>
    public async Task<DirectoryLink> GetDirectoryAsync(string fullName)
    {
        PathUtils.ArgumentIsValidDirectoryName(fullName, nameof(fullName), UsesDriveLetters);

        var directory = new DirectoryLink(this, CorrectPathInternal(fullName));
        await directory.LoadInfoAsync().ConfigureAwait(false);

        return directory;
    }

    internal DirectoryLink? GetParentDirectoryLinkInternal(string fullName)
    {
        var p = GetDirectoryName(fullName);
        return p.HasContent()
            ? new DirectoryLink(this, p)
            : null;
    }

    internal string CorrectPathInternal(string path)
    {
        var correctPath = CustomPathOperation != null
            ? CustomPathOperation.CorrectPath(path)
            : PathUtils.CorrectSeparators(path, DirectorySeparator);

        if (!HasRootedPaths || correctPath.Length == 0)
            return correctPath;

        if (PathUtils.HasRelativeSegment(correctPath))
            return PathUtils.ResolveRelativeSegments(correctPath, DirectorySeparator);

        return correctPath[0] != DirectorySeparator
            ? DirectorySeparatorString + correctPath
            : correctPath;
    }
    internal string? GetDirectoryName(string path)
    {
        var index = PathUtils.GetLastDirectorySeparator(path, UsesDriveLetters);
        if (index == -1)
            return null;

        if (UsesDriveLetters)
        {
            if (path[index] == System.IO.Path.VolumeSeparatorChar)
                return null;

            var newPath = index == 0 && path.Length > 1
                ? path[0].ToString()
                : path.Substring(0, index + (index == 2 && path[index - 1] == System.IO.Path.VolumeSeparatorChar ? 1 : 0));

            if (newPath.Length == 0 || newPath == path)
                return null;

            if (newPath.StartsWith("\\\\", StringComparison.Ordinal) && newPath.IndexOf('\\', 2) is var s && (s < 0 || s == newPath.Length - 1))
                return null;

            return newPath;
        }
        else
        {
            var newPath = index == 0 && path.Length > 1
                ? path[0].ToString()
                : path.Substring(0, index);
            return newPath;
        }
    }
    internal string CombinePathInternal(string path1, string path2) => CorrectPathInternal(PathUtils.Combine(path1, path2, DirectorySeparator, UsesDriveLetters));
    internal string GetPathPrefix(string path) => path.Length > 0 && path[path.Length - 1] != DirectorySeparator ? path + DirectorySeparator : path;

    internal IFileSystemStructureLinkInfo GetFileInfoInternal(string fullName)
    {
        var info = ReadOperations.GetLinkInfo(fullName);
        return GetFileInfoCore(fullName, info);
    }
    internal async Task<IFileSystemStructureLinkInfo> GetFileInfoAsyncInternal(string fullName)
    {
        var info = await ReadOperationsAsync.GetLinkInfoAsync(fullName).ConfigureAwait(false);
        return GetFileInfoCore(fullName, info);
    }
    private static IFileSystemStructureLinkInfo GetFileInfoCore(string fullName, IFileSystemStructureLinkInfo? info)
    {
        if (info != null)
        {
            var isDirectory = info.IsDirectory;
            if (info.Exists && isDirectory == null || isDirectory == true || info is not IFileLinkInfo file)
                return new ExistsAsDifferentFileSystemLinkInfo(fullName, true);

            return file;
        }

        return new NotFoundFileLinkInfo(fullName);
    }

    internal void ReadFileInternal(FileLink fileLink, Stream stream)
    {
        fileLink.DemandReadAccess();

        try
        {
            ReadOperations.ReadFile(fileLink, stream);
        }
        catch
        {
            fileLink.NeedRefresh();
            throw;
        }
    }
    internal async Task ReadFileAsyncInternal(FileLink fileLink, Stream stream)
    {
        await fileLink.LoadInfoAsync().ConfigureAwait(false);
        fileLink.DemandReadAccess();

        try
        {
            await ReadOperationsAsync.ReadFileAsync(fileLink, stream).ConfigureAwait(false);
        }
        catch
        {
            fileLink.NeedRefresh();
            throw;
        }
    }

    internal void WriteFileInternal(FileLink fileLink, Stream stream, bool overwrite)
    {
        if (stream == null)
            throw new ArgumentNullException(nameof(stream));

        CheckWriteSupport();

        var parent = HasHierarchicalDirectories ? fileLink.Parent : null;
        var exists = fileLink.Exists;

        if (exists)
        {
            if (!overwrite)
                throw new IOException("File with the same name already exists.");
        }
        else
        {
            if (fileLink.ExistsAsDifferentResource)
                throw new IOException("Can not save file, because directory with the same name already exists.");

            if (parent?.Exists == false)
                parent.Create();
        }

        parent?.DemandWriteAccess();
        fileLink.DemandWriteAccess();

        var e = new FileSystemLinkChangeEventArgs(fileLink, exists ? FileSystemLinkEventType.Change : FileSystemLinkEventType.Create);
        (exists ? Changing : Creating)?.Invoke(this, e);
        {
            // Write
            try
            {
                var info = WriteOperations!.WriteFile(fileLink, stream, overwrite);
                fileLink.Update(info);
            }
            catch
            {
                fileLink.NeedRefresh();
                throw;
            }
        }
        (exists ? Changed : Created)?.Invoke(this, e);
    }
    internal async Task WriteFileAsyncInternal(FileLink fileLink, Stream stream, bool overwrite)
    {
        if (stream == null)
            throw new ArgumentNullException(nameof(stream));

        CheckWriteSupport();

        await fileLink.LoadInfoAsync().ConfigureAwait(false);

        var parent = HasHierarchicalDirectories ? fileLink.Parent : null;
        var exists = fileLink.Exists;

        if (parent != null)
            await parent.LoadInfoAsync().ConfigureAwait(false);

        if (exists)
        {
            if (!overwrite)
                throw new IOException("File with the same name already exists.");
        }
        else
        {
            if (fileLink.ExistsAsDifferentResource)
                throw new IOException("Can not save file, because directory with the same name already exists.");

            if (parent?.Exists == false)
                await parent.CreateAsync().ConfigureAwait(false);
        }

        parent?.DemandWriteAccess();
        fileLink.DemandWriteAccess();

        var e = new FileSystemLinkChangeEventArgs(fileLink, exists ? FileSystemLinkEventType.Change : FileSystemLinkEventType.Create);
        (exists ? Changing : Creating)?.Invoke(this, e);
        {
            // Write
            try
            {
                var info = await WriteOperationsAsync!.WriteFileAsync(fileLink, stream, overwrite).ConfigureAwait(false);
                fileLink.Update(info);
            }
            catch
            {
                fileLink.NeedRefresh();
                throw;
            }
        }
        (exists ? Changed : Created)?.Invoke(this, e);
    }

    internal Stream OpenFileStreamInternal(FileLink fileLink, FileAccess access, bool overwrite)
    {
        if (DirectReadWriteOperations == null || (DirectReadWriteOperations.GetSupportedDirectAccess(fileLink) & access) != access)
        {
            if (!SupportsSynchronousCalls)
                throw new InvalidOperationException("OpenWrite or OpenReadWrite is unsupported in this file system (sync operations is missing).");

            if (access == FileAccess.Write || access == FileAccess.ReadWrite && !fileLink.Exists)
                return new DelayWriteStream(x => WriteFileInternal(fileLink, x, overwrite));

            DelayWriteStream resultStream;

            // Use memory
            if (IsBrowserEnvironment)
            {
                var ms = new MemoryStream();
                fileLink.Read(ms);

                if (access == FileAccess.Read)
                    return ms;

                resultStream = new DelayWriteStream(ms, x => WriteFileInternal(fileLink, x, overwrite));

            }
            // Use file
            else
            {
                resultStream = access == FileAccess.Read
                    ? DelayWriteStream.CreateUsingTempFile(fileLink.Read)
                    : DelayWriteStream.CreateUsingTempFile(fileLink.Read, x => WriteFileInternal(fileLink, x, overwrite));
            }

            if (access == FileAccess.Read)
                resultStream.SetReadonly();

            return resultStream;
        }

        // Checks
        var read = access != FileAccess.Write;
        var write = access != FileAccess.Read;
        var parent = HasHierarchicalDirectories ? fileLink.Parent : null;
        var exists = fileLink.Exists;

        if (exists)
        {
            if (write && !overwrite)
                throw new IOException("File with the same name already exists.");
        }
        else
        {
            if (fileLink.ExistsAsDifferentResource)
                throw new IOException("Can not read or write into a file, because directory with the same name already exists.");

            if (write && parent?.Exists == false)
                parent.Create();
        }

        // Read
        if (read)
        {
            if (!write || fileLink.Exists)
                fileLink.DemandReadAccess();

            if (!write)
            {
                try
                {
                    return DirectReadWriteOperations.OpenFileStream(fileLink, access, overwrite);
                }
                catch
                {
                    fileLink.NeedRefresh();
                    throw;
                }
            }
        }

        // Write or ReadWrite
        if (write)
        {
            parent?.DemandWriteAccess();
            fileLink.DemandWriteAccess();
        }

        // Write
        var e = new FileSystemLinkChangeEventArgs(fileLink, exists ? FileSystemLinkEventType.Change : FileSystemLinkEventType.Create);
        (exists ? Changing : Creating)?.Invoke(this, e);

        var stream = DirectReadWriteOperations.OpenFileStream(fileLink, access, overwrite);

        var notifyStream = new NotifyOnCloseStream(stream, () =>
        {
            fileLink.NeedRefresh();
            (exists ? Changed : Created)?.Invoke(this, e);
        });

        return notifyStream;
    }
    internal async Task<Stream> OpenFileStreamAsyncInternal(FileLink fileLink, FileAccess access, bool overwrite)
    {
        if (DirectReadWriteOperationsAsync == null || (DirectReadWriteOperationsAsync.GetSupportedDirectAccess(fileLink) & access) != access)
        {
            if (access == FileAccess.Write || access == FileAccess.ReadWrite && !fileLink.Exists)
                return new DelayWriteStream(x => WriteFileInternal(fileLink, x, overwrite));

            DelayWriteStream resultStream;

            // Use memory
            if (IsBrowserEnvironment)
            {
                var ms = new MemoryStream();
                await fileLink.ReadAsync(ms).ConfigureAwait(false);

                if (access == FileAccess.Read)
                    return ms;

                resultStream = new DelayWriteStream(ms, x => WriteFileInternal(fileLink, x, overwrite));
            }
            // Use file
            else
            {
                var streamTask = access == FileAccess.Read
                    ? DelayWriteStream.CreateUsingTempFileAsync(fileLink.ReadAsync)
                    : DelayWriteStream.CreateUsingTempFileAsync(fileLink.ReadAsync, x => WriteFileAsyncInternal(fileLink, x, overwrite));

                resultStream = await streamTask.ConfigureAwait(false);
            }

            if (access == FileAccess.Read)
                resultStream.SetReadonly();

            return resultStream;
        }

        // Checks
        var read = access != FileAccess.Write;
        var write = access != FileAccess.Read;
        var parent = HasHierarchicalDirectories ? fileLink.Parent : null;
        var exists = fileLink.Exists;

        if (exists)
        {
            if (write && !overwrite)
                throw new IOException("File with the same name already exists.");
        }
        else
        {
            if (fileLink.ExistsAsDifferentResource)
                throw new IOException("Can not read or write into a file, because directory with the same name already exists.");

            if (write && parent?.Exists == false)
                await parent.CreateAsync().ConfigureAwait(false);
        }

        // Read
        if (read)
        {
            if (!write || fileLink.Exists)
                fileLink.DemandReadAccess();

            if (!write)
            {
                try
                {
                    return await DirectReadWriteOperationsAsync.OpenFileStreamAsync(fileLink, access, overwrite).ConfigureAwait(false);
                }
                catch
                {
                    fileLink.NeedRefresh();
                    throw;
                }
            }
        }

        // Write or ReadWrite
        if (write)
        {
            parent?.DemandWriteAccess();
            fileLink.DemandWriteAccess();
        }

        // Write
        var e = new FileSystemLinkChangeEventArgs(fileLink, exists ? FileSystemLinkEventType.Change : FileSystemLinkEventType.Create);
        (exists ? Changing : Creating)?.Invoke(this, e);

        var stream = await DirectReadWriteOperationsAsync.OpenFileStreamAsync(fileLink, access, overwrite).ConfigureAwait(false);

        var notifyStream = new NotifyOnCloseStream(stream, () =>
        {
            fileLink.NeedRefresh();
            (exists ? Changed : Created)?.Invoke(this, e);
        });

        return notifyStream;
    }

    internal void DeleteFileInternal(FileLink fileLink)
    {
        if (!fileLink.Exists)
            return;

        CheckWriteSupport();
        if (HasHierarchicalDirectories)
            fileLink.Parent?.DemandWriteAccess();

        var e = new FileSystemLinkChangeEventArgs(fileLink, FileSystemLinkEventType.Delete);
        Deleting?.Invoke(this, e);
        {
            try
            {
                WriteOperations!.DeleteFile(fileLink);
                fileLink.Update(new NotFoundFileLinkInfo(fileLink.FullName));
            }
            catch
            {
                fileLink.NeedRefresh();
                throw;
            }
        }
        Deleted?.Invoke(this, e);
    }
    internal async Task DeleteFileAsyncInternal(FileLink fileLink)
    {
        await fileLink.LoadInfoAsync().ConfigureAwait(false);

        if (!fileLink.Exists)
            return;

        CheckWriteSupport();

        if (HasHierarchicalDirectories && fileLink.Parent is { } parent)
        {
            await parent.LoadInfoAsync().ConfigureAwait(false);
            parent.DemandWriteAccess();
        }

        var e = new FileSystemLinkChangeEventArgs(fileLink, FileSystemLinkEventType.Delete);
        Deleting?.Invoke(this, e);
        {
            try
            {
                await WriteOperationsAsync!.DeleteFileAsync(fileLink).ConfigureAwait(false);
                fileLink.Update(new NotFoundFileLinkInfo(fileLink.FullName));
            }
            catch
            {
                fileLink.NeedRefresh();
                throw;
            }
        }
        Deleted?.Invoke(this, e);
    }

    internal bool TryLockFileInternal(FileLink fileLink, bool lockReadAccess, bool takeOver) => throw new NotSupportedException();
    internal void UnlockFileInternal() => throw new NotSupportedException();

    internal IFileSystemStructureLinkInfo GetDirectoryInfoInternal(string fullName)
    {
        var info = ReadOperations.GetLinkInfo(fullName);
        return GetDirectoryInfoCore(fullName, info);
    }
    internal async Task<IFileSystemStructureLinkInfo> GetDirectoryInfoAsyncInternal(string fullName)
    {
        var info = await ReadOperationsAsync.GetLinkInfoAsync(fullName).ConfigureAwait(false);
        return GetDirectoryInfoCore(fullName, info);
    }
    private static IFileSystemStructureLinkInfo GetDirectoryInfoCore(string fullName, IFileSystemStructureLinkInfo? info)
    {
        if (info != null)
        {
            var isDirectory = info.IsDirectory;
            if (info.Exists && isDirectory == null || isDirectory == false)
                return new ExistsAsDifferentFileSystemLinkInfo(fullName, true);

            return info;
        }

        return new NotFoundFileLinkInfo(fullName);
    }

    internal void CreateDirectoryInternal(DirectoryLink directoryLink)
    {
        if (directoryLink.Exists)
            return;

        if (directoryLink.ExistsAsDifferentResource)
            throw new IOException("Can not create directory, because file with the same name already exists.");

        CheckWriteSupport();

        if (HasHierarchicalDirectories)
        {
            var parent = directoryLink.Parent;
            if (parent?.Exists == false)
                parent.Create();

            parent?.DemandWriteAccess();
        }

        var e = new FileSystemLinkChangeEventArgs(directoryLink, FileSystemLinkEventType.Create);
        Creating?.Invoke(this, e);
        {
            try
            {
                var info = WriteOperations!.CreateDirectory(directoryLink);
                directoryLink.Update(info);
            }
            catch
            {
                directoryLink.NeedRefresh();
                throw;
            }
        }
        Created?.Invoke(this, e);
    }
    internal async Task CreateDirectoryAsyncInternal(DirectoryLink directoryLink)
    {
        await directoryLink.LoadInfoAsync().ConfigureAwait(false);

        if (directoryLink.Exists)
            return;

        if (directoryLink.ExistsAsDifferentResource)
            throw new IOException("Can not create directory, because file with the same name already exists.");

        CheckWriteSupport();

        if (HasHierarchicalDirectories)
        {
            var parent = directoryLink.Parent;
            if (parent != null)
                await parent.LoadInfoAsync().ConfigureAwait(false);

            if (parent?.Exists == false)
                await parent.CreateAsync().ConfigureAwait(false);

            parent?.DemandWriteAccess();
        }

        var e = new FileSystemLinkChangeEventArgs(directoryLink, FileSystemLinkEventType.Create);
        Creating?.Invoke(this, e);
        {
            try
            {
                var info = await WriteOperationsAsync!.CreateDirectoryAsync(directoryLink).ConfigureAwait(false);
                directoryLink.Update(info);
            }
            catch
            {
                directoryLink.NeedRefresh();
                throw;
            }
        }
        Created?.Invoke(this, e);
    }
    internal void DeleteDirectoryInternal(DirectoryLink directoryLink, bool recursive)
    {
        if (!directoryLink.Exists)
            return;

        CheckWriteSupport();

        if (HasHierarchicalDirectories)
            directoryLink.Parent?.DemandWriteAccess();

        var e = new FileSystemLinkChangeEventArgs(directoryLink, FileSystemLinkEventType.Delete);
        Deleting?.Invoke(this, e);
        {
            try
            {
                WriteOperations!.DeleteDirectory(directoryLink, recursive);
                directoryLink.Update(new NotFoundFileSystemLinkInfo(directoryLink.FullName));
            }
            catch
            {
                directoryLink.NeedRefresh();
                throw;
            }
        }
        Deleted?.Invoke(this, e);
    }
    internal async Task DeleteDirectoryAsyncInternal(DirectoryLink directoryLink, bool recursive)
    {
        await directoryLink.LoadInfoAsync().ConfigureAwait(false);
        if (!directoryLink.Exists)
            return;

        CheckWriteSupport();

        if (HasHierarchicalDirectories && directoryLink.Parent is { } parent)
        {
            await parent.LoadInfoAsync().ConfigureAwait(false);
            parent.DemandWriteAccess();
        }

        var e = new FileSystemLinkChangeEventArgs(directoryLink, FileSystemLinkEventType.Delete);
        Deleting?.Invoke(this, e);
        {
            try
            {
                await WriteOperationsAsync!.DeleteDirectoryAsync(directoryLink, recursive).ConfigureAwait(false);
                directoryLink.Update(new NotFoundFileSystemLinkInfo(directoryLink.FullName));
            }
            catch
            {
                directoryLink.NeedRefresh();
                throw;
            }
        }
        Deleted?.Invoke(this, e);
    }
    internal IList<T> GetLinksInternal<T>(DirectoryLink directoryLink, string? searchPattern, bool recursive) where T : FileSystemStructureLink
    {
        try
        {
            var items = new List<T>();
            var options = new ListingOptions
            {
                SearchPattern = searchPattern,
                Recursive = recursive,
                SearchForDirectories = typeof(T) != typeof(FileLink),
                SearchForFiles = typeof(T) != typeof(DirectoryLink)
            };

            var stack = new Stack<DirectoryLink>();
            stack.Push(directoryLink);

            while (stack.Count > 0)
            {
                var directory = stack.Pop();

                // Search
                options.SearchPatternHandled = false;
                options.RecursiveHandled = false;

                // ReSharper disable once NullCoalescingConditionIsAlwaysNotNullAccordingToAPIContract
                var source = ReadOperations.GetLinks(directory, options) ?? Array.Empty<IFileSystemStructureLinkInfo>();
                var links = GetLinksCore(source, directory, options.Recursive);

                foreach (var item in links)
                {
                    // Recursive - evaluated on every link, not just ones matching T, so GetFiles still sees the directories it has to descend into.
                    if (item.Type == FileSystemLinkType.Directory && recursive && !options.RecursiveHandled)
                        stack.Push((DirectoryLink)item);

                    // Link Type
                    if (!(options.SearchForFiles && item.Type == FileSystemLinkType.File || options.SearchForDirectories && item.Type == FileSystemLinkType.Directory))
                        continue;

                    // Search Pattern
                    if (options is { SearchPatternHandled: false, HasSearchPattern: true })
                    {
                        if (!WildcardUtils.EqualsWildcard(PathUtils.GetFileName(item.FullName, UsesDriveLetters), options.SearchPattern!, true))
                            continue;
                    }

                    // Add
                    if (item is T typedItem)
                        items.Add(typedItem);
                }
            }

            return items;
        }
        catch
        {
            directoryLink.NeedRefresh();
            throw;
        }
    }
    internal async Task<IList<T>> GetLinksAsyncInternal<T>(DirectoryLink directoryLink, string? searchPattern, bool recursive) where T : FileSystemStructureLink
    {
        try
        {
            var items = new List<T>();
            var options = new ListingOptions
            {
                SearchPattern = searchPattern,
                Recursive = recursive,
                SearchForDirectories = typeof(T) != typeof(FileLink),
                SearchForFiles = typeof(T) != typeof(DirectoryLink)
            };

            var stack = new Stack<DirectoryLink>();
            stack.Push(directoryLink);

            while (stack.Count > 0)
            {
                var directory = stack.Pop();
                await directory.LoadInfoAsync().ConfigureAwait(false);

                // Search
                options.SearchPatternHandled = false;
                options.RecursiveHandled = false;
                var source = await ReadOperationsAsync.GetLinksAsync(directory, options).ConfigureAwait(false);
                var links = GetLinksCore(source, directory, options.Recursive);

                foreach (var item in links)
                {
                    // Recursive - evaluated on every link, not just ones matching T, so GetFiles still sees the directories it has to descend into.
                    if (item.Type == FileSystemLinkType.Directory && recursive && !options.RecursiveHandled)
                        stack.Push((DirectoryLink)item);

                    // Link Type
                    if (!(options.SearchForFiles && item.Type == FileSystemLinkType.File || options.SearchForDirectories && item.Type == FileSystemLinkType.Directory))
                        continue;

                    // Search Pattern
                    if (options is { SearchPatternHandled: false, HasSearchPattern: true })
                    {
                        if (!WildcardUtils.EqualsWildcard(PathUtils.GetFileName(item.FullName, UsesDriveLetters), options.SearchPattern!, true))
                            continue;
                    }

                    // Add
                    if (item is T typedItem)
                        items.Add(typedItem);
                }
            }

            return items;
        }
        catch
        {
            directoryLink.NeedRefresh();
            throw;
        }
    }
    internal List<FileSystemStructureLink> GetLinksCore(IList<IFileSystemStructureLinkInfo> sources, DirectoryLink directoryLink, bool recursive)
    {
        var items = sources
            .Where(x => !HasRootedPaths || !PathUtils.HasRelativeSegment(x.FullName))
            .Select(x => GetLinkCore(directoryLink, x, recursive))
            .ToList();

        if (!recursive)
        {
            Dictionary<string, DirectoryLink?>? parents = null;

            foreach (var item in items)
            {
                if (item.Parent == null)
                {
                    if (parents == null)
                    {
                        parents = items
                            .Where(x => x.Type == FileSystemLinkType.Directory)
                            .ToDictionary(x => x.FullName, x => x as DirectoryLink);
                        parents.Add(directoryLink.FullName, directoryLink);
                    }

                    var parent = item.ParentFullName;
                    if (parent != null)
                        item.Parent = parents.TryGetValue(parent, out var pp) ? pp : null;
                }
            }
        }

        return items;
    }
    private FileSystemStructureLink GetLinkCore(DirectoryLink directoryLink, IFileSystemStructureLinkInfo info, bool recursive)
    {
        FileSystemStructureLink item;
        var isDirectory = info.IsDirectory;

        if (isDirectory == null)
            throw new InvalidOperationException("IFileSystemStructureLinkInfo.IsDirectory == null.");

        if (isDirectory == true)
            item = new DirectoryLink(this, info);
        else if (info is not IFileLinkInfo fileInfo)
            throw new InvalidOperationException("IFileSystemStructureLinkInfo.IsDirectory == false and is not type of IFileLinkInfo.");
        else
            item = new FileLink(this, fileInfo);

        var prefix = GetPathPrefix(directoryLink.FullName);
        if (!PathUtils.IsParentDirectory(prefix, item.FullName, DirectorySeparator))
            throw new InvalidOperationException($"Link '{item.FullName}' is not child of '{directoryLink.FullName}'.");

        if (item.ParentFullName == directoryLink.FullName)
            item.Parent = directoryLink;
        else if (!recursive)
            throw new InvalidOperationException($"Link '{item.FullName}' is not direct child of '{directoryLink.FullName}'.");

        return item;
    }

    internal IFileVersionLinkInfo GetFileVersionInfoInternal(FileVersionLink fileVersionLink)
    {
        CheckFileHistorySupport();

        var info = HistoryOperations!.GetFileVersionInfo(fileVersionLink.Source, fileVersionLink.ModifyTime)
                   ?? new NotFoundFileVersionLinkInfo(fileVersionLink.ModifyTime);
        return info;
    }
    internal async Task<IFileVersionLinkInfo> GetFileVersionInfoAsyncInternal(FileVersionLink fileVersionLink)
    {
        CheckFileHistorySupport();

        var info = await HistoryOperationsAsync!.GetFileVersionInfoAsync(fileVersionLink.Source, fileVersionLink.ModifyTime).ConfigureAwait(false)
                   ?? new NotFoundFileVersionLinkInfo(fileVersionLink.ModifyTime);
        return info;
    }

    internal Stream ReadFileVersionInternal(FileVersionLink fileLink)
    {
        CheckFileHistorySupport();
        fileLink.DemandReadAccess();

        try
        {
            return HistoryOperations!.ReadFileVersion(fileLink);
        }
        catch
        {
            fileLink.NeedRefresh();
            throw;
        }
    }
    internal Task<Stream> ReadFileVersionAsyncInternal(FileVersionLink fileLink)
    {
        CheckFileHistorySupport();
        fileLink.DemandReadAccess();

        try
        {
            return HistoryOperationsAsync!.ReadFileVersionAsync(fileLink);
        }
        catch
        {
            fileLink.NeedRefresh();
            throw;
        }
    }
    internal void DeleteFileVersionInternal(FileVersionLink fileVersionLink)
    {
        CheckFileHistorySupport();

        if (!fileVersionLink.Exists)
            return;

        fileVersionLink.DemandWriteAccess();

        var e = new FileSystemLinkChangeEventArgs(fileVersionLink, FileSystemLinkEventType.Delete);
        Deleting?.Invoke(this, e);
        {
            try
            {
                HistoryOperations!.DeleteFileVersion(fileVersionLink);
                fileVersionLink.Update(new NotFoundFileVersionLinkInfo(fileVersionLink.ModifyTime));
            }
            catch
            {
                fileVersionLink.NeedRefresh();
                throw;
            }
        }
        Deleted?.Invoke(this, e);
    }
    internal async Task DeleteFileVersionAsyncInternal(FileVersionLink fileVersionLink)
    {
        CheckFileHistorySupport();

        if (!fileVersionLink.Exists)
            return;

        fileVersionLink.DemandWriteAccess();

        var e = new FileSystemLinkChangeEventArgs(fileVersionLink, FileSystemLinkEventType.Delete);
        Deleting?.Invoke(this, e);
        {
            try
            {
                await HistoryOperationsAsync!.DeleteFileVersionAsync(fileVersionLink).ConfigureAwait(false);
                fileVersionLink.Update(new NotFoundFileVersionLinkInfo(fileVersionLink.ModifyTime));
            }
            catch
            {
                fileVersionLink.NeedRefresh();
                throw;
            }
        }
        Deleted?.Invoke(this, e);
    }
    internal void RestoreFileVersionInternal(FileVersionLink fileVersionLink)
    {
        CheckFileHistorySupport();
        fileVersionLink.DemandReadAccess();
        fileVersionLink.Source.DemandWriteAccess();

        using var dc = fileVersionLink.Read();
        fileVersionLink.Source.Write(dc);
    }
    internal async Task RestoreFileVersionAsyncInternal(FileVersionLink fileVersionLink)
    {
        CheckFileHistorySupport();
        fileVersionLink.DemandReadAccess();
        fileVersionLink.Source.DemandWriteAccess();

        using var dc = await fileVersionLink.ReadAsync().ConfigureAwait(false);
        await fileVersionLink.Source.WriteAsync(dc).ConfigureAwait(false);
    }
    internal IList<FileVersionLink> GetFileVersionsInternal(FileLink fileLink)
    {
        CheckFileHistorySupport();

        try
        {
            var source = HistoryOperations!.GetFileVersions(fileLink);
            return source.Select(x => new FileVersionLink(fileLink, x)).ToList();
        }
        catch
        {
            fileLink.NeedRefresh();
            throw;
        }
    }
    internal async Task<IList<FileVersionLink>> GetFileVersionsAsyncInternal(FileLink fileLink)
    {
        CheckFileHistorySupport();

        try
        {
            var source = await HistoryOperationsAsync!.GetFileVersionsAsync(fileLink).ConfigureAwait(false);
            return source.Select(x => new FileVersionLink(fileLink, x)).ToList();
        }
        catch
        {
            fileLink.NeedRefresh();
            throw;
        }
    }

    internal void UpdateMetadataInternal(FileSystemStructureLink link, IFileSystemLinkMetadata metadata)
    {
        if (metadata.IsReadOnly.HasValue && !SupportsReadOnlyAttribute)
            throw new NotSupportedException($"Updating field {nameof(metadata.IsReadOnly)} is not supported");

        if (metadata.IsHidden.HasValue && !SupportsHiddenAttribute)
            throw new NotSupportedException($"Updating field {nameof(metadata.IsHidden)} is not supported");

        if (metadata.LastWriteTime.HasValue && !SupportsLastWriteTimeAttributes)
            throw new NotSupportedException($"Updating field {nameof(metadata.LastWriteTime)} is not supported");

        CheckWriteSupport();
        link.DemandReadAccess();
        link.Parent?.DemandWriteAccess();

        var e = new FileSystemLinkChangeEventArgs(link, FileSystemLinkEventType.Change);
        Changing?.Invoke(this, e);
        {
            try
            {
                var info = WriteOperations!.UpdateMetadata(link, metadata);
                link.Update(info);
            }
            catch
            {
                link.NeedRefresh();
                throw;
            }
        }
        Changed?.Invoke(this, e);
    }
    internal async Task UpdateMetadataAsyncInternal(FileSystemStructureLink link, IFileSystemLinkMetadata metadata)
    {
        await link.LoadInfoAsync().ConfigureAwait(false);

        if (metadata.IsReadOnly.HasValue && !SupportsReadOnlyAttribute)
            throw new NotSupportedException($"Updating field {nameof(metadata.IsReadOnly)} is not supported");

        if (metadata.IsHidden.HasValue && !SupportsHiddenAttribute)
            throw new NotSupportedException($"Updating field {nameof(metadata.IsHidden)} is not supported");

        if (metadata.LastWriteTime.HasValue && !SupportsLastWriteTimeAttributes)
            throw new NotSupportedException($"Updating field {nameof(metadata.LastWriteTime)} is not supported");

        CheckWriteSupport();
        link.DemandReadAccess();

        if (link.Parent is { } parent)
        {
            await parent.LoadInfoAsync().ConfigureAwait(false);
            parent.DemandWriteAccess();
        }

        var e = new FileSystemLinkChangeEventArgs(link, FileSystemLinkEventType.Change);
        Changing?.Invoke(this, e);
        {
            try
            {
                var info = await WriteOperationsAsync!.UpdateMetadataAsync(link, metadata).ConfigureAwait(false);
                link.Update(info);
            }
            catch
            {
                link.NeedRefresh();
                throw;
            }
        }
        Changed?.Invoke(this, e);
    }

    internal bool HasEqualContentInternal(IFileResourceLink item1, IFileResourceLink item2)
    {
        // Equals is used instead of comparing paths, because a file and its own history version share a full name but hold different content.
        if (ReferenceEquals(item1, item2) || item1.Equals(item2))
            return true;

        if (item1.Length != item2.Length)
            return false;

        using var a = item1.Read();
        using var b = item2.Read();
        return CompareStreams(a, b);
    }
    internal async Task<bool> HasEqualContentAsyncInternal(IFileResourceLink item1, IFileResourceLink item2)
    {
        // Equals is used instead of comparing paths, because a file and its own history version share a full name but hold different content.
        if (ReferenceEquals(item1, item2) || item1.Equals(item2))
            return true;

        await item1.LoadInfoAsync().ConfigureAwait(false);
        await item2.LoadInfoAsync().ConfigureAwait(false);

        if (item1.Length != item2.Length)
            return false;

        using var a = await item1.ReadAsync().ConfigureAwait(false);
        using var b = await item2.ReadAsync().ConfigureAwait(false);
        return CompareStreams(a, b);
    }
    internal static bool CompareStreams(Stream first, Stream second)
    {
        if (first.CanSeek && second.CanSeek)
        {
            var firstLength = first.Length;
            var secondLength = second.Length;

            if (firstLength < secondLength)
                return false;
            if (firstLength > secondLength)
                return false;

            for (var i = 0; i < firstLength; i++)
            {
                var aByte = first.ReadByte();
                var bByte = second.ReadByte();

                if (aByte.CompareTo(bByte) != 0)
                    return false;
            }
        }
        else
        {
            int aByte, bByte;
            do
            {
                aByte = first.ReadByte();
                bByte = second.ReadByte();
                if (aByte.CompareTo(bByte) != 0)
                    return false;

            } while (aByte != -1 && bByte != -1);
        }

        return true;
    }

    internal bool HasReadRightsInternal(FileSystemStructureLink link)
    {
        if (!link.Exists)
            return false;

        return PermissionsOperations is not { } p || p.HasReadAccess(link);
    }
    internal void DemandReadRightsInternal(FileSystemStructureLink link)
    {
        if (!link.Exists)
            if (link is FileLink)
                throw new FileNotFoundException("File not found.", link.FullName);
            else
                throw new DirectoryNotFoundException($"Directory not found ('{link.FullName}').");

        if (PermissionsOperations is { } p && !p.HasReadAccess(link))
            throw new IOException($"No read access ('{link.FullName}').");
    }
    internal bool HasWriteRightsInternal(FileSystemStructureLink link)
    {
        if (link.ExistsAsDifferentResource)
            return false;

        if (link.IsReadOnly)
            return false;

        return PermissionsOperations is not { } p || p.HasWriteAccess(link);
    }
    internal void DemandWriteRightsInternal(FileSystemStructureLink link)
    {
        if (link.ExistsAsDifferentResource)
            if (link is FileLink)
                throw new IOException($"Directory with the same name already exists ('{link.FullName}').");
            else
                throw new IOException($"File with the same name already exists ('{link.FullName}').");

        if (link.IsReadOnly)
            throw new IOException($"Is read only ('{link.FullName}').");

        if (PermissionsOperations is { } p && !p.HasWriteAccess(link))
            throw new IOException($"No write access ('{link.FullName}').");
    }

    internal bool HasReadRightsInternal(FileVersionLink link)
    {
        if (!link.Exists)
            return false;

        return HistoryOperations!.HasReadAccess(link);
    }
    internal void DemandReadRightsInternal(FileVersionLink link)
    {
        if (!link.Exists)
            throw new FileNotFoundException($"History file from {link.ModifyTime} not found.", link.FullName);

        if (!HistoryOperations!.HasReadAccess(link))
            throw new IOException($"No read access to history file from {link.ModifyTime} ('{link.FullName}').");
    }
    internal bool HasWriteRightsInternal(FileVersionLink link)
    {
        return HistoryOperations!.HasWriteAccess(link);
    }
    internal void DemandWriteRightsInternal(FileVersionLink link)
    {
        if (!HistoryOperations!.HasWriteAccess(link))
            throw new IOException($"No write access to history file from {link.ModifyTime} ('{link.FullName}').");
    }

    internal void CheckWriteSupport()
    {
        if (WriteOperations == null)
            throw new NotSupportedException("This file system is read only.");
    }
    internal void CheckFileHistorySupport()
    {
        if (HistoryOperations == null)
            throw new NotSupportedException("File history is not supported.");
    }

    /// <inheritdoc />
    public void Dispose()
    {
        // ReSharper disable once SuspiciousTypeConversion.Global
        (Operations as IDisposable)?.Dispose();
    }

    internal static FileSystemStructureLink TransferTo(IFileSystemLink source, DirectoryLink destination, TransferOptions options)
    {
        if (source is IFileResourceLink sf)
        {
            var newItem = destination.GetFile(source.Name);
            Transfer(sf, newItem, options);
            return newItem;
        }
        else
        {

            var newItem = destination.GetDirectory(source.Name);
            Transfer((DirectoryLink)source, newItem, options);
            return newItem;
        }
    }
    internal static async Task<FileSystemStructureLink> TransferToAsync(IFileSystemLink source, DirectoryLink destination, TransferOptions options)
    {
        if (source is IFileResourceLink sf)
        {
            var newItem = await destination.GetFileAsync(source.Name).ConfigureAwait(false);
            await TransferAsync(sf, newItem, options).ConfigureAwait(false);
            return newItem;
        }
        else
        {

            var newItem = await destination.GetDirectoryAsync(source.Name).ConfigureAwait(false);
            await TransferAsync((DirectoryLink)source, newItem, options).ConfigureAwait(false);
            return newItem;
        }
    }

    internal static void Transfer(DirectoryLink source, DirectoryLink destination, TransferOptions options)
    {
        var mode = options.Mode;

        if (mode == FileSystemLinkTransferMode.Move)
            source.FileSystem.CheckWriteSupport();
        destination.FileSystem.CheckWriteSupport();

        var toMove = new Stack<Tuple<FileSystemStructureLink, FileSystemStructureLink, bool>>();
        toMove.Push(Tuple.Create((FileSystemStructureLink)source, (FileSystemStructureLink)destination, false));

        while (toMove.Count > 0)
        {
            var (item1, item2, item3) = toMove.Pop();
            if (options.IgnoredPaths?.Contains(item1.FullName) == true)
                continue;

            // Files
            if (item1 is FileLink sf)
            {
                Transfer(sf, (FileLink)item2, options);
                continue;
            }

            // Directories
            var sd = (DirectoryLink)item1;
            var dd = (DirectoryLink)item2;
            var moved = item3;
            var overwrite = false;

            if (mode != FileSystemLinkTransferMode.Sync && mode != FileSystemLinkTransferMode.FullSync && dd.FullNameExists)
            {
                var resolveMode = options.ConflictResolver(sd, dd);
                switch (resolveMode)
                {
                    case FileSystemConflictResolveMode.Skip:
                        continue;
                    case FileSystemConflictResolveMode.ChangeSourceName:
                        dd = GetDirectoryWithNextUniqueName(dd);
                        break;
                    case FileSystemConflictResolveMode.Overwrite:
                        if (dd.ExistsAsDifferentResource)
                            throw new IOException("File with the same name already exists.");
                        overwrite = true;
                        break;
                    case FileSystemConflictResolveMode.MergeDirectories:
                        if (dd.ExistsAsDifferentResource)
                            throw new IOException("File with the same name already exists.");
                        break;
                    case FileSystemConflictResolveMode.Error:
                        throw new IOException($"Directory already exists ({dd.FullName}).");

                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }
            else if (mode is FileSystemLinkTransferMode.Sync or FileSystemLinkTransferMode.FullSync && dd.ExistsAsDifferentResource)
            {
                dd.FileSystem.GetFile(dd.FullName).Delete();
                dd.NeedRefresh();
            }

            if (overwrite)
                dd.Delete(true);

            if (mode == FileSystemLinkTransferMode.Move && sd.FileSystem == dd.FileSystem && !dd.Exists)
            {
                sd.DemandReadAccess();
                dd.DemandWriteAccess();
                dd.Parent?.DemandWriteAccess();

                var e = new FileSystemLinkMoveEventArgs(sd, dd);
                sd.FileSystem.Moving?.Invoke(source.FileSystem, e);
                try
                {
                    sd.FileSystem.CheckWriteSupport();
                    var info = sd.FileSystem.WriteOperations!.MoveDirectory(sd, dd);
                    sd.Update(new NotFoundFileSystemLinkInfo(sd.FullName));
                    dd.Update(info);
                }
                catch
                {
                    sd.NeedRefresh();
                    dd.NeedRefresh();
                    throw;
                }
                sd.FileSystem.Moved?.Invoke(source.FileSystem, e);
            }
            else if (mode == FileSystemLinkTransferMode.Move)
            {
                var e = new FileSystemLinkMoveEventArgs(source, destination);
                if (!moved)
                {
                    source.FileSystem.Moving?.Invoke(source.FileSystem, e);
                    if (source.FileSystem != destination.FileSystem)
                        destination.FileSystem.Moving?.Invoke(source.FileSystem, e);

                    var children = sd.GetLinks();
                    if (children.Count > 0)
                        toMove.Push(Tuple.Create((FileSystemStructureLink)sd, (FileSystemStructureLink)dd, true));
                    else
                        moved = true;

                    // Pushed after the finalize tuple so the LIFO stack moves all children before finalizing the parent directory.
                    foreach (var child in children)
                    {
                        var childLink = child is FileLink
                            ? (FileSystemStructureLink)dd.GetFile(child.Name)
                            : dd.GetDirectory(child.Name);
                        toMove.Push(Tuple.Create(child, childLink, false));
                    }
                }

                if (moved)
                {
                    dd.Create();
                    sd.Delete();

                    source.FileSystem.Moved?.Invoke(source.FileSystem, e);
                    if (source.FileSystem != destination.FileSystem)
                        destination.FileSystem.Moved?.Invoke(source.FileSystem, e);
                }
            }
            else
            {
                dd.Create();

                var existing = mode == FileSystemLinkTransferMode.FullSync
                    ? new HashSet<string>()
                    : null;

                foreach (var child in sd.GetLinks())
                {
                    existing?.Add(child.Name);

                    var childLink = child is FileLink
                        ? (FileSystemStructureLink)dd.GetFile(child.Name)
                        : dd.GetDirectory(child.Name);
                    toMove.Push(Tuple.Create(child, childLink, false));
                }

                if (existing != null)
                {
                    foreach (var child in dd.GetLinks())
                        if (!existing.Contains(child.Name) && options.IgnoredPaths?.Contains(child.FullName) != true)
                        {
                            if (child is DirectoryLink d)
                                d.Delete(true);
                            else
                                child.Delete();
                        }
                }
            }
        }
    }
    internal static async Task TransferAsync(DirectoryLink source, DirectoryLink destination, TransferOptions options)
    {
        var mode = options.Mode;

        if (mode == FileSystemLinkTransferMode.Move)
            source.FileSystem.CheckWriteSupport();
        destination.FileSystem.CheckWriteSupport();

        var toMove = new Stack<Tuple<FileSystemStructureLink, FileSystemStructureLink, bool>>();
        toMove.Push(Tuple.Create((FileSystemStructureLink)source, (FileSystemStructureLink)destination, false));

        while (toMove.Count > 0)
        {
            var (item1, item2, item3) = toMove.Pop();
            if (options.IgnoredPaths?.Contains(item1.FullName) == true)
                continue;

            // Files
            if (item1 is FileLink sf)
            {
                Transfer(sf, (FileLink)item2, options);
                continue;
            }

            // Directories
            var sd = (DirectoryLink)item1;
            var dd = (DirectoryLink)item2;

            await sd.LoadInfoAsync().ConfigureAwait(false);
            await dd.LoadInfoAsync().ConfigureAwait(false);

            var moved = item3;
            var overwrite = false;

            if (mode != FileSystemLinkTransferMode.Sync && mode != FileSystemLinkTransferMode.FullSync && dd.FullNameExists)
            {
                var resolveMode = options.ConflictResolver(sd, dd);
                switch (resolveMode)
                {
                    case FileSystemConflictResolveMode.Skip:
                        continue;
                    case FileSystemConflictResolveMode.ChangeSourceName:
                        dd = GetDirectoryWithNextUniqueName(dd);
                        break;
                    case FileSystemConflictResolveMode.Overwrite:
                        if (dd.ExistsAsDifferentResource)
                            throw new IOException("File with the same name already exists.");
                        overwrite = true;
                        break;
                    case FileSystemConflictResolveMode.MergeDirectories:
                        if (dd.ExistsAsDifferentResource)
                            throw new IOException("File with the same name already exists.");
                        break;
                    case FileSystemConflictResolveMode.Error:
                        throw new IOException($"Directory already exists ({dd.FullName}).");

                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }
            else if (mode is FileSystemLinkTransferMode.Sync or FileSystemLinkTransferMode.FullSync && dd.ExistsAsDifferentResource)
            {
                var file = await dd.FileSystem.GetFileAsync(dd.FullName).ConfigureAwait(false);
                await file.DeleteAsync().ConfigureAwait(false);
                dd.NeedRefresh();
            }

            if (overwrite)
                await dd.DeleteAsync(true).ConfigureAwait(false);

            if (mode == FileSystemLinkTransferMode.Move && sd.FileSystem == dd.FileSystem && !dd.Exists)
            {
                sd.DemandReadAccess();
                dd.DemandWriteAccess();

                if (dd.Parent is { } parent)
                {
                    await parent.LoadInfoAsync().ConfigureAwait(false);
                    parent.DemandWriteAccess();
                }

                var e = new FileSystemLinkMoveEventArgs(sd, dd);
                sd.FileSystem.Moving?.Invoke(source.FileSystem, e);
                try
                {
                    sd.FileSystem.CheckWriteSupport();
                    var info = await sd.FileSystem.WriteOperationsAsync!.MoveDirectoryAsync(sd, dd).ConfigureAwait(false);
                    sd.Update(new NotFoundFileSystemLinkInfo(sd.FullName));
                    dd.Update(info);
                }
                catch
                {
                    sd.NeedRefresh();
                    dd.NeedRefresh();
                    throw;
                }
                sd.FileSystem.Moved?.Invoke(source.FileSystem, e);
            }
            else if (mode == FileSystemLinkTransferMode.Move)
            {
                var e = new FileSystemLinkMoveEventArgs(source, destination);
                if (!moved)
                {
                    source.FileSystem.Moving?.Invoke(source.FileSystem, e);
                    if (source.FileSystem != destination.FileSystem)
                        destination.FileSystem.Moving?.Invoke(source.FileSystem, e);

                    var children = await sd.GetLinksAsync().ConfigureAwait(false);
                    if (children.Count > 0)
                        toMove.Push(Tuple.Create((FileSystemStructureLink)sd, (FileSystemStructureLink)dd, true));
                    else
                        moved = true;

                    // Pushed after the finalize tuple so the LIFO stack moves all children before finalizing the parent directory.
                    foreach (var child in children)
                    {
                        var childLink = child is FileLink
                            ? (FileSystemStructureLink)await dd.GetFileAsync(child.Name).ConfigureAwait(false)
                            : await dd.GetDirectoryAsync(child.Name).ConfigureAwait(false);
                        toMove.Push(Tuple.Create(child, childLink, false));
                    }
                }

                if (moved)
                {
                    await dd.CreateAsync().ConfigureAwait(false);
                    await sd.DeleteAsync().ConfigureAwait(false);

                    source.FileSystem.Moved?.Invoke(source.FileSystem, e);
                    if (source.FileSystem != destination.FileSystem)
                        destination.FileSystem.Moved?.Invoke(source.FileSystem, e);
                }
            }
            else
            {
                await dd.CreateAsync().ConfigureAwait(false);

                var existing = mode == FileSystemLinkTransferMode.FullSync
                    ? new HashSet<string>()
                    : null;

                foreach (var child in await sd.GetLinksAsync().ConfigureAwait(false))
                {
                    existing?.Add(child.Name);

                    var childLink = child is FileLink
                        ? (FileSystemStructureLink)await dd.GetFileAsync(child.Name).ConfigureAwait(false)
                        : await dd.GetDirectoryAsync(child.Name).ConfigureAwait(false);
                    toMove.Push(Tuple.Create(child, childLink, false));
                }

                if (existing != null)
                {
                    foreach (var child in await dd.GetLinksAsync().ConfigureAwait(false))
                        if (!existing.Contains(child.Name) && options.IgnoredPaths?.Contains(child.FullName) != true)
                        {
                            if (child is DirectoryLink d)
                                await d.DeleteAsync(true).ConfigureAwait(false);
                            else
                                await child.DeleteAsync().ConfigureAwait(false);
                        }
                }
            }
        }
    }

    private string GetComparableName(string fullName)
    {
        if (CustomPathOperation is not LocalFileSystemOperations || fullName.Length == 0)
            return fullName;

#if !NET5_0_OR_GREATER
        if (UsesDriveLetters && fullName.LastIndexOf(System.IO.Path.VolumeSeparatorChar) > 1 || !PathUtils.IsValidDirectoryName(fullName, true))
            return fullName;
#endif

        return System.IO.Path.GetFullPath(fullName);
    }

    internal static void Transfer(IFileResourceLink source, FileLink destination, TransferOptions options)
    {
        var mode = options.Mode;
        if (mode == FileSystemLinkTransferMode.FullSync)
            mode = FileSystemLinkTransferMode.Sync;

        if (mode == FileSystemLinkTransferMode.Move)
            source.FileSystem.CheckWriteSupport();
        destination.FileSystem.CheckWriteSupport();

        if (mode != FileSystemLinkTransferMode.Sync && destination.FullNameExists)
        {
            var resolveMode = options.ConflictResolver(source, destination);
            switch (resolveMode)
            {
                case FileSystemConflictResolveMode.Skip:
                    return;
                case FileSystemConflictResolveMode.ChangeSourceName:
                    destination = GetFileWithNextUniqueName(destination);
                    break;
                case FileSystemConflictResolveMode.Overwrite:
                    if (destination.ExistsAsDifferentResource)
                        throw new IOException("Directory with the same name already exists.");
                    break;
                case FileSystemConflictResolveMode.MergeDirectories:
                case FileSystemConflictResolveMode.Error:
                    throw new IOException($"File already exists ({destination.FullName}).");
            }
        }
        else if (mode == FileSystemLinkTransferMode.Sync && destination.ExistsAsDifferentResource)
        {
            var directory = destination.FileSystem.GetDirectory(destination.FullName);
            directory.Delete(true);
            destination.NeedRefresh();
        }

        if (mode == FileSystemLinkTransferMode.Move)
        {
            if (source.FileSystem == destination.FileSystem && source is FileLink sf)
            {
                source.DemandReadAccess();
                destination.DemandWriteAccess();
                destination.Parent?.DemandWriteAccess();

                var e = new FileSystemLinkMoveEventArgs(sf, destination);
                source.FileSystem.Moving?.Invoke(source.FileSystem, e);

                if (destination.Exists)
                    destination.Delete();

                try
                {
                    var info = source.FileSystem.WriteOperations!.MoveFile(sf, destination, true);
                    sf.Update(new NotFoundFileLinkInfo(source.FullName));
                    destination.Update(info);
                }
                catch
                {
                    sf.NeedRefresh();
                    destination.NeedRefresh();
                    throw;
                }
                source.FileSystem.Moved?.Invoke(source.FileSystem, e);
            }
            else
            {
                var e = new FileSystemLinkMoveEventArgs(source, destination);
                source.FileSystem.Moving?.Invoke(source.FileSystem, e);
                if (source.FileSystem != destination.FileSystem)
                    destination.FileSystem.Moving?.Invoke(source.FileSystem, e);

                TransferWrite(source, destination, options, () =>
                {
                    using var dc = source.Read();
                    destination.Write(dc);
                });

                source.Delete();

                source.FileSystem.Moved?.Invoke(source.FileSystem, e);
                if (source.FileSystem != destination.FileSystem)
                    destination.FileSystem.Moved?.Invoke(source.FileSystem, e);
            }
        }
        else
        {
            var overwrite = mode == FileSystemLinkTransferMode.Copy
                            || source.Length != destination.Length
                            || options.FileContentComparer(source, destination) != true;

            if (overwrite)
            {
                TransferWrite(source, destination, options, () =>
                {
                    using var dc = source.Read();
                    destination.Write(dc);
                });

                if (mode == FileSystemLinkTransferMode.Sync /*|| mode == FileSystemLinkTransferMode.FullSync*/)
                    destination.UpdateMetadata(new FileSystemLinkMetadata { LastWriteTime = source.ModifyTime });
            }
        }
    }
    private static void TransferWrite(IFileSystemLink source, IFileSystemLink destination, TransferOptions options, Action write)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                write();
                return;
            }
            catch (Exception ex)
            {
                switch (options.ExceptionResolver(source, destination, ex, attempt))
                {
                    case FileSystemExceptionResolveMode.Skip:
                        return;
                    case FileSystemExceptionResolveMode.Retry:
                        continue;
                    default:
                        throw;
                }
            }
        }
    }
    private static async Task TransferWriteAsync(IFileSystemLink source, IFileSystemLink destination, TransferOptions options, Func<Task> write)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await write().ConfigureAwait(false);
                return;
            }
            catch (Exception ex)
            {
                switch (options.ExceptionResolver(source, destination, ex, attempt))
                {
                    case FileSystemExceptionResolveMode.Skip:
                        return;
                    case FileSystemExceptionResolveMode.Retry:
                        continue;
                    default:
                        throw;
                }
            }
        }
    }
    internal static async Task TransferAsync(IFileResourceLink source, FileLink destination, TransferOptions options)
    {
        await source.LoadInfoAsync().ConfigureAwait(false);
        await destination.LoadInfoAsync().ConfigureAwait(false);

        var mode = options.Mode;
        if (mode == FileSystemLinkTransferMode.FullSync)
            mode = FileSystemLinkTransferMode.Sync;

        if (mode == FileSystemLinkTransferMode.Move)
            source.FileSystem.CheckWriteSupport();
        destination.FileSystem.CheckWriteSupport();

        if (mode != FileSystemLinkTransferMode.Sync && destination.FullNameExists)
        {
            var resolveMode = options.ConflictResolver(source, destination);
            switch (resolveMode)
            {
                case FileSystemConflictResolveMode.Skip:
                    return;
                case FileSystemConflictResolveMode.ChangeSourceName:
                    destination = GetFileWithNextUniqueName(destination);
                    break;
                case FileSystemConflictResolveMode.Overwrite:
                    if (destination.ExistsAsDifferentResource)
                        throw new IOException("Directory with the same name already exists.");
                    break;
                case FileSystemConflictResolveMode.MergeDirectories:
                case FileSystemConflictResolveMode.Error:
                    throw new IOException($"File already exists ({destination.FullName}).");
            }
        }
        else if (mode == FileSystemLinkTransferMode.Sync && destination.ExistsAsDifferentResource)
        {
            var directory = await destination.FileSystem.GetDirectoryAsync(destination.FullName).ConfigureAwait(false);
            await directory.DeleteAsync(true).ConfigureAwait(false);
            destination.NeedRefresh();
        }

        if (mode == FileSystemLinkTransferMode.Move)
        {
            if (source.FileSystem == destination.FileSystem && source is FileLink sf)
            {
                source.DemandReadAccess();
                destination.DemandWriteAccess();

                if (destination.Parent is { } parent)
                {
                    await parent.LoadInfoAsync().ConfigureAwait(false);
                    parent.DemandWriteAccess();
                }

                var e = new FileSystemLinkMoveEventArgs(sf, destination);
                source.FileSystem.Moving?.Invoke(source.FileSystem, e);

                if (destination.Exists)
                    await destination.DeleteAsync().ConfigureAwait(false);

                try
                {
                    var info = await source.FileSystem.WriteOperationsAsync!.MoveFileAsync(sf, destination, true).ConfigureAwait(false);
                    sf.Update(new NotFoundFileLinkInfo(source.FullName));
                    destination.Update(info);
                }
                catch
                {
                    sf.NeedRefresh();
                    destination.NeedRefresh();
                    throw;
                }
                source.FileSystem.Moved?.Invoke(source.FileSystem, e);
            }
            else
            {
                var e = new FileSystemLinkMoveEventArgs(source, destination);
                source.FileSystem.Moving?.Invoke(source.FileSystem, e);
                if (source.FileSystem != destination.FileSystem)
                    destination.FileSystem.Moving?.Invoke(source.FileSystem, e);

                await TransferWriteAsync(source, destination, options, async () =>
                {
                    using var dc = await source.ReadAsync().ConfigureAwait(false);
                    await destination.WriteAsync(dc).ConfigureAwait(false);
                }).ConfigureAwait(false);

                await source.DeleteAsync().ConfigureAwait(false);

                source.FileSystem.Moved?.Invoke(source.FileSystem, e);
                if (source.FileSystem != destination.FileSystem)
                    destination.FileSystem.Moved?.Invoke(source.FileSystem, e);
            }
        }
        else
        {
            var overwrite = mode == FileSystemLinkTransferMode.Copy
                            || source.Length != destination.Length
                            || options.FileContentComparer(source, destination) != true;

            if (overwrite)
            {
                await TransferWriteAsync(source, destination, options, async () =>
                {
                    using var dc = await source.ReadAsync().ConfigureAwait(false);
                    await destination.WriteAsync(dc).ConfigureAwait(false);
                }).ConfigureAwait(false);

                if (mode == FileSystemLinkTransferMode.Sync /*|| mode == FileSystemLinkTransferMode.FullSync*/)
                    await destination.UpdateMetadataAsync(new FileSystemLinkMetadata { LastWriteTime = source.ModifyTime });
            }
        }
    }

    private static FileSystemStructureLink ToStorageLink(FileSystemStructureLink link)
    {
        while (IsVirtual(link.FileSystem) && VirtualFileSystemOperations.GetRealLink(link) is { } realLink)
            link = realLink;

        if (link.FileSystem.CustomPathOperation is not LocalFileSystemOperations)
            return link;

        var fullName = link.FileSystem.GetComparableName(link.FullName);

        return link is FileLink
            ? new FileLink(link.FileSystem, fullName)
            : new DirectoryLink(link.FileSystem, fullName);
    }
    internal static bool IsBelowIgnoringCase(FileSystemStructureLink link, DirectoryLink directory)
    {
        var storageDirectory = ToStorageLink(directory);
        if (storageDirectory.FileSystem.UsesDriveLetters || IsVirtual(storageDirectory.FileSystem))
            return true;

        return IsVirtual(directory.FileSystem)
            && PathUtils.IsParentDirectory(storageDirectory.FileSystem.GetPathPrefix(storageDirectory.FullName), ToStorageLink(link).FullName, storageDirectory.FileSystem.DirectorySeparator);
    }
    private static bool IsVirtual(FileSystem fileSystem)
    {
        return fileSystem.SourceOperations is VirtualFileSystemOperations
            || fileSystem.SourceOperations is ProxyFileSystemOperations proxy && IsVirtual(proxy.System);
    }

    internal IFileSystemLinkWatcher CreateFileWatcherInternal(FileLink fileLink)
    {
        return WatchOperations != null
            ? WatchOperations.CreateFileWatcher(fileLink, () => new LocalWatcher(fileLink))
            : new LocalWatcher(fileLink);
    }
    internal IFileSystemLinkWatcher CreateDirectoryWatcherInternal(DirectoryLink directoryLink, bool recursive)
    {
        return WatchOperations != null
            ? WatchOperations.CreateDirectoryWatcher(directoryLink, recursive, () => new LocalWatcher(directoryLink, recursive))
            : new LocalWatcher(directoryLink, recursive);
    }

    private static DirectoryLink GetDirectoryWithNextUniqueName(DirectoryLink file)
    {
        var newName = GetNextUniqueName(file);
        if (file.Parent == null)
            return file.FileSystem.GetDirectory(newName);

        return file.Parent.GetDirectory(newName);
    }
    private static FileLink GetFileWithNextUniqueName(FileLink file)
    {
        var newName = GetNextUniqueName(file);
        if (file.Parent == null)
            return file.FileSystem.GetFile(newName);

        return file.Parent.GetFile(newName);
    }
    private static string GetNextUniqueName(FileSystemStructureLink link)
    {
        var parent = link.Parent;
        var names = parent != null
            ? new HashSet<string>(parent.GetLinks().Select(x => x.Name))
            : null;

        var f = link as FileLink;
        var prefix = f != null ? f.NameWithoutExtension : link.Name;
        var suffix = f != null ? f.Extension : "";
        var index = 2;
        string name;

        do
        {
            name = prefix + $" {index++}" + suffix;
        }
        while (names?.Contains(name) == true);

        return name;
    }

    #region Command Classes

    /// <summary>
    /// Represents the options for listing files/directories.
    /// </summary>
    public class ListingOptions
    {
        /// <summary>
        /// Gets a value indicating whether the options have defined search pattern.
        /// </summary>
        /// <returns><see langword="true" /> if the options define a search pattern; otherwise, <see langword="false" />.</returns>
        public bool HasSearchPattern => !string.IsNullOrEmpty(SearchPattern) && SearchPattern != ".";
        /// <summary>
        /// Gets the search pattern.
        /// </summary>
        /// <returns>A <see cref="string"/> containing the search pattern.</returns>
        public string? SearchPattern { get; internal set; }
        /// <summary>
        /// Gets a value indicating whether the search pattern is handled.
        /// </summary>
        /// <returns><see langword="true" /> if the search pattern is handled; otherwise, <see langword="false" />.</returns>
        public bool SearchPatternHandled { get; set; }

        /// <summary>
        /// Gets a value indicating whether the search is taking into account subdirectories.
        /// </summary>
        /// <returns><see langword="true" /> if the search is taking into account subdirectories; otherwise, <see langword="false" />.</returns>
        public bool Recursive { get; internal set; }
        /// <summary>
        /// Gets a value indicating whether the recursive search is handled.
        /// </summary>
        /// <returns><see langword="true" /> if the recursive search is handled; otherwise, <see langword="false" />.</returns>
        public bool RecursiveHandled { get; set; }

        /// <summary>
        /// Gets a value indicating whether the search is for files.
        /// </summary>
        /// <returns><see langword="true" /> if the search is for files; otherwise, <see langword="false" />.</returns>
        public bool SearchForFiles { get; internal set; }
        /// <summary>
        /// Gets a value indicating whether the search is for directories.
        /// </summary>
        /// <returns><see langword="true" /> if the search is for directories; otherwise, <see langword="false" />.</returns>
        public bool SearchForDirectories { get; internal set; }
    }
    /// <summary>
    /// Represents the options for file system transfer operations.
    /// </summary>
    public class TransferOptions
    {
        private FileSystemConflictResolveDelegate _conflictResolver;
        private FileSystemExceptionResolveDelegate _exceptionResolver;
        private FileLinkContentEqualityComparer _fileContentComparer;

        internal FileSystemLinkTransferMode Mode { get; }
        /// <summary>
        /// Gets the delegate to whom a file system resolves conflicts.
        /// </summary>
        public FileSystemConflictResolveDelegate ConflictResolver
        {
            get => _conflictResolver;
            // ReSharper disable once NullCoalescingConditionIsAlwaysNotNullAccordingToAPIContract
            internal set => _conflictResolver = value ?? StandardConflictResolver;
        }
        /// <summary>
        /// Gets the delegate to whom a file system resolves exceptions.
        /// </summary>
        public FileSystemExceptionResolveDelegate ExceptionResolver
        {
            get => _exceptionResolver;
            // ReSharper disable once NullCoalescingConditionIsAlwaysNotNullAccordingToAPIContract
            internal set => _exceptionResolver = value ?? StandardExceptionResolver;
        }
        /// <summary>
        /// Gets a comparer for links to files/directories.
        /// </summary>
        public FileLinkContentEqualityComparer FileContentComparer
        {
            get => _fileContentComparer;
            // ReSharper disable once NullCoalescingConditionIsAlwaysNotNullAccordingToAPIContract
            internal set => _fileContentComparer = value ?? StandardFileContentComparer;
        }
        /// <summary>
        /// Gets a list of ignore files/directories.
        /// </summary>
        public ICollection<string>? IgnoredPaths { get; internal set; }

        internal TransferOptions(FileSystemLinkTransferMode mode)
        {
            Mode = mode;
            _conflictResolver = StandardConflictResolver;
            _exceptionResolver = StandardExceptionResolver;
            _fileContentComparer = StandardFileContentComparer;
        }


        private static FileSystemConflictResolveMode StandardConflictResolver(IFileSystemLink s, IFileSystemLink d)
        {
            return FileSystemConflictResolveMode.Error;
        }
        private static FileSystemExceptionResolveMode StandardExceptionResolver(IFileSystemLink source, IFileSystemLink destination, Exception exception, int attempt)
        {
            return FileSystemExceptionResolveMode.Error;
        }
        private static bool? StandardFileContentComparer(IFileResourceLink item1, IFileResourceLink item2)
        {
            if (item1.Length != item2.Length)
                return false;

            if (!item1.Hash.IsEmpty && !item2.Hash.IsEmpty)
                return item1.Hash == item2.Hash;

            return null;
        }
    }

    #endregion

    #region Link Info Classes

    internal class ExistsAsDifferentFileSystemLinkInfo : IFileLinkInfo
    {
        public string FullName { get; }
        public bool? IsDirectory { get; }
        public bool Exists => true;
        public DateTime? CreationTime => null;
        public DateTime? LastWriteTime => null;
        public bool IsHidden => false;
        public bool IsReadOnly => false;
        public string? ContentPath => null;
        public FileHash Hash => FileHash.Empty;
        public long Length => 0;

        public ExistsAsDifferentFileSystemLinkInfo(string fullName, bool isDirectory)
        {
            FullName = fullName;
            IsDirectory = isDirectory;
        }
    }
    internal class NotFoundFileSystemLinkInfo : IFileSystemStructureLinkInfo
    {
        public string FullName { get; }
        public bool Exists => false;
        public virtual bool? IsDirectory => true;

        public DateTime? CreationTime => null;
        public DateTime? LastWriteTime => null;

        public bool IsHidden => false;
        public bool IsReadOnly => false;

        public NotFoundFileSystemLinkInfo(string fullName)
        {
            FullName = fullName;
        }
    }
    internal class NotFoundFileLinkInfo : NotFoundFileSystemLinkInfo, IFileLinkInfo
    {
        public override bool? IsDirectory => false;

        public string? ContentPath => null;
        public FileHash Hash => FileHash.Empty;
        public long Length => 0;

        public NotFoundFileLinkInfo(string fullName)
            : base(fullName)
        { }
    }
    internal class NotFoundFileVersionLinkInfo : IFileVersionLinkInfo
    {
        public bool Exists => false;

        public DateTime CreationTime => ModifyTime;
        public DateTime ModifyTime { get; }

        public string? ContentPath => null;
        public FileHash Hash => FileHash.Empty;
        public long Length => 0;

        public NotFoundFileVersionLinkInfo(DateTime modifyTime)
        {
            ModifyTime = modifyTime;
        }
    }

    #endregion

    #region Watchers Classes

    internal class LocalWatcher : FileSystemLinkWatcher
    {
        public LocalWatcher(IFileSystemLink link, bool recursive = false)
            : base(link, recursive)
        {
            link.FileSystem.Created += FileSystem_Created;
            link.FileSystem.Changed += FileSystem_Changed;
            link.FileSystem.Deleted += FileSystem_Deleted;
            link.FileSystem.Moved += FileSystem_Moved;
        }


        private void FileSystem_Created(object? sender, FileSystemLinkChangeEventArgs e) => OnCreated(e.Link);
        private void FileSystem_Changed(object? sender, FileSystemLinkChangeEventArgs e) => OnChanged(e.Link);
        private void FileSystem_Deleted(object? sender, FileSystemLinkChangeEventArgs e) => OnDeleted(e.Link);
        private void FileSystem_Moved(object? sender, FileSystemLinkMoveEventArgs e)
        {
            if (e.Link.FileSystem == e.Destination.FileSystem)
                OnMoved(e.Link, e.Destination);
            else if (e.Link.FileSystem == FileSystem)
                OnDeleted(e.Link);
            else if (e.Destination.FileSystem == FileSystem)
                OnCreated(e.Destination);
        }

        protected override void Dispose(bool disposing)
        {
            if (!disposing)
                return;

            Link.FileSystem.Created -= FileSystem_Created;
            Link.FileSystem.Changed -= FileSystem_Changed;
            Link.FileSystem.Deleted -= FileSystem_Deleted;
            Link.FileSystem.Moved -= FileSystem_Moved;
        }
    }

    #endregion
}
