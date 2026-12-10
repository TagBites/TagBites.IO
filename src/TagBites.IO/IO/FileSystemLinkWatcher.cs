namespace TagBites.IO;

/// <summary>
/// Provides the base class for watchers that listen to file system notifications and raise events when a file or directory changes.
/// </summary>
[PublicAPI]
public abstract class FileSystemLinkWatcher : IFileSystemLinkWatcher
{
    /// <summary>
    /// Occurs when the file system link is created.
    /// </summary>
    public event EventHandler<FileSystemLinkChangeEventArgs>? Created;
    /// <summary>
    /// Occurs when the file system link is changed.
    /// </summary>
    public event EventHandler<FileSystemLinkChangeEventArgs>? Changed;
    /// <summary>
    /// Occurs when the file system link is deleted.
    /// </summary>
    public event EventHandler<FileSystemLinkChangeEventArgs>? Deleted;
    /// <summary>
    /// Occurs when the file system link is moved.
    /// </summary>
    public event EventHandler<FileSystemLinkMoveEventArgs>? Moved;

    /// <summary>
    /// Gets the link to a file/directory/file version.
    /// </summary>
    /// <returns>A <see cref="IFileSystemLink"/> object representing the link to the file/directory/file version.</returns>
    public IFileSystemLink Link { get; }
    /// <summary>
    /// Gets the file system to which the <see cref="Link"/> belongs.
    /// </summary>
    /// <returns>A <see cref="IO.FileSystem"/> object representing file system to which the handle belongs.</returns>
    protected FileSystem FileSystem => Link.FileSystem;
    /// <summary>
    /// Gets a value indicating whether to watch the current directory, all its subdirectories.
    /// </summary>
    /// <returns><see langword="true" /> to watch the current directory, all its subdirectories; otherwise, <see langword="false" />.</returns>
    protected bool Recursive { get; }
    /// <summary>
    /// Gets a value indicating whether this instance has been disposed.
    /// </summary>
    /// <remarks>No event is raised once the watcher is disposed, including one already scheduled by a derived class.</remarks>
    public bool IsDisposed { get; private set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="FileSystemLinkWatcher"/> class for a specified link system and full name.
    /// </summary>
    /// <param name="link">The link to a file/directory/file version.</param>
    /// <param name="recursive"><see langword="true" /> to watch the current directory, all its subdirectories; otherwise, <see langword="false" />.</param>
    protected FileSystemLinkWatcher(IFileSystemLink link, bool recursive)
    {
        Link = link ?? throw new ArgumentNullException(nameof(link));
        Recursive = recursive;
    }
    /// <summary>
    /// Finalizes the instance. A derived class releases its unmanaged resources through <see cref="Dispose(bool)"/>.
    /// </summary>
    ~FileSystemLinkWatcher()
    {
        Dispose(false);
    }


    /// <summary>
    /// Raises the <see cref="Created"/> event.
    /// </summary>
    /// <param name="fullName">The full path of the directory or file.</param>
    protected void OnCreated(string fullName)
    {
        if (IsDisposed)
            return;

        var eh = Created;
        if (eh == null)
            return;

        var link = GetLink(fullName);
        if (link == null)
            return;

        eh(this, new FileSystemLinkChangeEventArgs(link, FileSystemLinkEventType.Create));
    }
    /// <summary>
    /// Raises the <see cref="Created"/> event.
    /// </summary>
    /// <param name="link">The link.</param>
    protected void OnCreated(IFileSystemLink link)
    {
        if (!IsDisposed)
            Created?.Invoke(this, new FileSystemLinkChangeEventArgs(link, FileSystemLinkEventType.Create));
    }

    /// <summary>
    /// Raises the <see cref="Changed"/> event.
    /// </summary>
    /// <param name="fullName">The full path of the directory or file.</param>
    protected void OnChanged(string fullName)
    {
        if (IsDisposed)
            return;

        var eh = Changed;
        if (eh == null)
            return;

        var link = GetLink(fullName);
        if (link == null)
            return;

        eh(this, new FileSystemLinkChangeEventArgs(link, FileSystemLinkEventType.Change));
    }
    /// <summary>
    /// Raises the <see cref="Changed"/> event.
    /// </summary>
    /// <param name="link">The link.</param>
    protected void OnChanged(IFileSystemLink link)
    {
        if (!IsDisposed)
            Changed?.Invoke(this, new FileSystemLinkChangeEventArgs(link, FileSystemLinkEventType.Change));
    }

    /// <summary>
    /// Raises the <see cref="Deleted"/> event.
    /// </summary>
    /// <param name="fullName">The full path of the directory or file.</param>
    protected void OnDeleted(string fullName)
    {
        if (IsDisposed)
            return;

        var eh = Deleted;
        if (eh == null)
            return;

        var link = GetLink(fullName);
        if (link == null)
            return;

        eh(this, new FileSystemLinkChangeEventArgs(link, FileSystemLinkEventType.Delete));
    }
    /// <summary>
    /// Raises the <see cref="Deleted"/> event.
    /// </summary>
    /// <param name="link">The link.</param>
    protected void OnDeleted(IFileSystemLink link)
    {
        if (!IsDisposed)
            Deleted?.Invoke(this, new FileSystemLinkChangeEventArgs(link, FileSystemLinkEventType.Delete));
    }

    /// <summary>
    /// Raises the <see cref="Moved"/> event.
    /// </summary>
    /// <param name="sourceFullName">The full path of the source directory or file.</param>
    /// <param name="destinationFullName">The full path of the destination directory or file.</param>
    protected void OnMoved(string sourceFullName, string destinationFullName)
    {
        if (IsDisposed)
            return;

        var eh = Moved;
        if (eh == null)
            return;

        var source = GetLink(sourceFullName, filterToLinkRelated: false);
        var destination = GetLink(destinationFullName, filterToLinkRelated: false);
        if (source == null || destination == null)
            return;

        eh(this, new FileSystemLinkMoveEventArgs(source, destination));
    }
    /// <summary>
    /// Raises the <see cref="Moved"/> event.
    /// </summary>
    /// <param name="source">A source link.</param>
    /// <param name="destination">A destination link.</param>
    protected void OnMoved(IFileSystemLink source, IFileSystemLink destination)
    {
        if (!IsDisposed)
            Moved?.Invoke(this, new FileSystemLinkMoveEventArgs(source, destination));
    }

    private IFileSystemLink? GetLink(string fullName, bool forDelete = false, bool filterToLinkRelated = true)
    {
        var correctPath = FileSystem.CorrectPathInternal(fullName);
        if (Link.FullName == correctPath)
            return Link;

        if (filterToLinkRelated)
        {
            if (Link.Type != FileSystemLinkType.Directory)
                return null;

            var prefix = Link.FileSystem.GetPathPrefix(Link.FullName);
            if (!correctPath.StartsWith(prefix, StringComparison.Ordinal))
                return null;

            if (!Recursive)
            {
                if (!string.IsNullOrEmpty(FileSystem.GetDirectoryName(correctPath.Remove(0, prefix.Length))))
                    return null;
            }
        }

        FileSystemStructureLink? link = null;
        if (!forDelete)
            link = FileSystem.GetExisting(correctPath);

        if (link == null)
        {
            var isDirectory = correctPath.EndsWith(FileSystem.DirectorySeparatorString, StringComparison.Ordinal) || string.IsNullOrEmpty(PathUtils.GetExtension(PathUtils.GetFileName(correctPath, FileSystem.UsesDriveLetters)));
            link = isDirectory
                ? FileSystem.GetDirectory(correctPath)
                : FileSystem.GetFile(correctPath);
        }

        return link;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (IsDisposed)
            return;

        IsDisposed = true;
        Dispose(true);
        GC.SuppressFinalize(this);
    }
    /// <summary>
    /// Releases all resources used by this.
    /// </summary>
    /// <param name="disposing"><see langword="true" /> to release both managed and unmanaged resources; <see langword="false" /> to release only unmanaged resources.</param>
    protected virtual void Dispose(bool disposing)
    { }
}
