using System.ComponentModel;

namespace TagBites.IO;

/// <summary>
/// Provides the base class for both <see cref="DirectoryLink" /> and <see cref="FileLink" /> objects.
/// </summary>
public abstract class FileSystemStructureLink : IFileSystemLink
{
    private IFileSystemStructureLinkInfo? _info;

    /// <inheritdoc />
    public FileSystem FileSystem { get; }
    /// <inheritdoc />
    public abstract FileSystemLinkType Type { get; }
    /// <summary>
    /// Gets information about file/directory.
    /// </summary>
    /// <returns>A <see cref="IFileSystemStructureLinkInfo"/> object representing information about a file/directory.</returns>
    public IFileSystemStructureLinkInfo Info => _info ??= GetInfo();
    /// <summary>
    /// Gets a link to a directory being parent of file/directory associated with current link.
    /// </summary>
    /// <returns>A <see cref="DirectoryLink"/> object representing a directory being parent of file/directory associated with current link.</returns>
    public DirectoryLink? Parent
    {
        get
        {
            if (field == null)
                field = FileSystem.GetParentDirectoryLinkInternal(FullName);

            return field;
        }
        internal set;
    }
    /// <summary>
    /// Gets a full name of a directory being parent of file/directory associated with current link.
    /// </summary>
    /// <returns>A <see cref="string"/> representing a full name of a directory being parent of file/directory associated with current link.</returns>
    public string? ParentFullName
    {
        get
        {
            var p = FileSystem.GetDirectoryName(FullName);
            return p.HasContent()
                ? FileSystem.CorrectPathInternal(p)
                : null;
        }
    }

    /// <summary>
    /// Gets the full path of the file/directory.
    /// </summary>
    /// <returns>A <see cref="string"/> containing the full path of the file/directory.</returns>
    public string FullName { get; }
    /// <summary>
    /// For files, gets the name of the file. For directories, gets the name of the last directory in the hierarchy if a hierarchy exists. Otherwise, the <see langword="Name" /> property gets the name of the directory.
    /// </summary>
    /// <returns>A <see cref="string"/> that is the name of the parent directory, the name of the last directory in the hierarchy, or the name of a file., including the file name extension.</returns>
    public string Name
    {
        get
        {
            var name = PathUtils.GetFileName(FullName, FileSystem.UsesDriveLetters);
            if (string.IsNullOrEmpty(name) && Type == FileSystemLinkType.Directory)
                return FullName;
            return name;
        }
    }

    internal bool FullNameExists => Exists || ExistsAsDifferentResource;
    /// <summary>
    /// Gets a value indicating whether the current link exists is different file system link.
    /// </summary>
    /// <returns><see langword="true" /> if the current link exists is different file system link; otherwise, <see langword="false" />.</returns>
    public bool ExistsAsDifferentResource => Info is FileSystem.ExistsAsDifferentFileSystemLinkInfo;
    /// <summary>
    /// Gets a value indicating whether the file/directory exists.
    /// </summary>
    /// <returns><see langword="true" /> if the file/directory exists; otherwise, <see langword="false" />.</returns>
    public bool Exists => Info.Exists;
    /// <summary>
    /// Gets the creation time of the file/directory.
    /// </summary>
    /// <returns>The creation time of the file/directory.</returns>
    public DateTime? CreationTime => Info.CreationTime;
    /// <summary>
    /// Gets the time when the current file/directory was last modified.
    /// </summary>
    /// <returns>The time the current file/directory was last modified.</returns>
    public DateTime? ModifyTime => Info.LastWriteTime;

    /// <summary>
    /// Gets a value indicating whether the file/directory is read only.
    /// </summary>
    /// <returns><see langword="true" /> if the file/directory is read only; otherwise, <see langword="false" />.</returns>
    public virtual bool IsReadOnly => Info.IsReadOnly;
    /// <summary>
    /// Gets a value indicating whether the file/directory is hidden.
    /// </summary>
    /// <returns></returns>
    public bool IsHidden => Info.IsHidden;

    /// <summary>
    /// Gets a value indicating whether the file/directory can be read.
    /// </summary>
    /// <returns><see langword="true" /> if the file/directory can be read; otherwise, <see langword="false" />.</returns>
    public bool CanRead => FileSystem.HasReadRightsInternal(this);
    /// <summary>
    /// Gets a value indicating whether the file/directory can be written.
    /// </summary>
    /// <returns><see langword="true" /> if the file/directory can be written; otherwise, <see langword="false" />.</returns>
    public bool CanWrite => FileSystem.HasWriteRightsInternal(this);

    /// <inheritdoc />
    public FileSystemLinkBag Bag => field ??= new FileSystemLinkBag();

    /// <summary>
    /// Initializes a new instance of the <see cref="FileSystemStructureLink"/> class for a specified file system and full name.
    /// </summary>
    /// <param name="fileSystem">The file system to which the created object belongs.</param>
    /// <param name="fullName">The full path of the directory or file.</param>
    protected FileSystemStructureLink(FileSystem fileSystem, string fullName)
    {
        FileSystem = fileSystem ?? throw new ArgumentNullException(nameof(fileSystem));
        FullName = fullName ?? throw new ArgumentNullException(nameof(fullName));
    }
    /// <summary>
    /// Initializes a new instance of the <see cref="FileSystemStructureLink"/> class for a specified file system using the specified information.
    /// </summary>
    /// <param name="fileSystem">The file system with which the created object will be associated.</param>
    /// <param name="info">The information about a file/directory.</param>
    protected FileSystemStructureLink(FileSystem fileSystem, IFileSystemStructureLinkInfo info)
    {
        _info = info ?? throw new ArgumentNullException(nameof(info));
        FileSystem = fileSystem ?? throw new ArgumentNullException(nameof(fileSystem));
        FullName = FileSystem.CorrectPathInternal(info.FullName);
    }


    /// <summary>
    /// Deletes the file/directory.
    /// </summary>
    public void Delete()
    {
        if (this is FileLink f)
            FileSystem.DeleteFileInternal(f);
        else
            FileSystem.DeleteDirectoryInternal((DirectoryLink)this, false);
    }
    /// <summary>
    /// Asynchronously deletes the file/directory.
    /// </summary>
    /// <returns>The task object representing the asynchronous operation.</returns>
    public Task DeleteAsync()
    {
        if (this is FileLink f)
            return FileSystem.DeleteFileAsyncInternal(f);

        return FileSystem.DeleteDirectoryAsyncInternal((DirectoryLink)this, false);
    }

    /// <summary>
    /// Updates a metadata information about the file/directory.
    /// </summary>
    /// <param name="metadata">The metadata of the directory or file.</param>
    public void UpdateMetadata(IFileSystemLinkMetadata metadata) => FileSystem.UpdateMetadataInternal(this, metadata);
    /// <summary>
    /// Asynchronously updates a metadata information about the file/directory.
    /// </summary>
    /// <param name="metadata">The metadata of the directory or file.</param>
    /// <returns>The task object representing the asynchronous operation.</returns>
    public Task UpdateMetadataAsync(IFileSystemLinkMetadata metadata) => FileSystem.UpdateMetadataAsyncInternal(this, metadata);

    /// <summary>
    /// Creates a watcher for file/directory associated with link.
    /// </summary>
    /// <returns>A <see cref="IFileSystemLinkWatcher"/> object for listening to a file/directory change notifications and raises events when a file changes.</returns>
    public IFileSystemLinkWatcher CreateWatcher()
    {
        return this is FileLink f
            ? FileSystem.CreateFileWatcherInternal(f)
            : FileSystem.CreateDirectoryWatcherInternal((DirectoryLink)this, false);
    }

    /// <inheritdoc />
    public void LoadInfo() => _info ??= GetInfo();
    /// <inheritdoc />
    public async Task LoadInfoAsync() => _info ??= await GetInfoAsync().ConfigureAwait(false);

    /// <inheritdoc />
    public void RefreshInfo() => _info = GetInfo();
    /// <inheritdoc />
    public async Task RefreshInfoAsync() => _info = await GetInfoAsync().ConfigureAwait(false);

    internal void NeedRefresh() => _info = null;
    internal void Update(IFileSystemStructureLinkInfo info)
    {
        if (FileSystem.CorrectPathInternal(info.FullName) != FullName)
            throw new InvalidOperationException("Different full name in IFileSystemStructureLinkInfo.FullName.");

        //_parent = null;
        _info = info;
    }

    private protected abstract IFileSystemStructureLinkInfo GetInfo();
    private protected abstract Task<IFileSystemStructureLinkInfo> GetInfoAsync();

    /// <summary>
    /// Demands a read access to the file/directory.
    /// </summary>
    public void DemandReadAccess() => FileSystem.DemandReadRightsInternal(this);
    /// <summary>
    /// Demands a read access to the file/directory.
    /// </summary>
    public void DemandWriteAccess() => FileSystem.DemandWriteRightsInternal(this);

    /// <summary>
    /// Gets a value indicating whether the current instance is parent of the<paramref name="link"/>.
    /// </summary>
    /// <param name="link">The other link to a file/directory.</param>
    /// <returns><see langword="true" /> if the current instance is parent of the<paramref name="link"/>; otherwise, <see langword="false" />.</returns>
    public bool IsParentOf(FileSystemStructureLink link)
    {
        var prefix = FileSystem.GetPathPrefix(FullName);
        return PathUtils.IsParentDirectory(prefix, link.FullName, link.FileSystem.DirectorySeparator);
    }
    /// <summary>
    /// Retrieves a relative name of directory associated with specified link.
    /// </summary>
    /// <param name="parent">The link to the directory</param>
    /// <returns>The name of the file/directory relative to <paramref name="parent"/>, or <see langword="null" /> if it is outside that directory.</returns>
    public string? GetRelativeNameTo(DirectoryLink parent)
    {
        var prefix = FileSystem.GetPathPrefix(parent.FullName);
        var separator = parent.FileSystem.DirectorySeparator;

        if (!PathUtils.IsParentDirectory(prefix, FullName, separator)
            && !(PathUtils.IsParentDirectory(prefix, FullName, separator, StringComparison.OrdinalIgnoreCase) && LinkIdentity.IsBelowIgnoringCase(this, parent)))
        {
            return null;
        }

        var name = FullName.Length > prefix.Length
            ? FullName.Substring(prefix.Length)
            : string.Empty;

        return PathUtils.LeadsAbove(name, separator)
            ? null
            : name;
    }

    /// <inheritdoc />
    public override string ToString() => FullName;
    /// <inheritdoc />
    public override bool Equals(object? obj)
    {
        if (ReferenceEquals(this, obj))
            return true;
        if (obj is not FileSystemStructureLink other)
            return false;
        if (obj.GetType() != GetType())
            return false;

        return Equals(FileSystem, other.FileSystem) && string.Equals(FullName, other.FullName);
    }
    /// <inheritdoc />
    public override int GetHashCode()
    {
        unchecked
        {
            return (FileSystem.GetHashCode() * 397)
                   ^ FullName.GetHashCode()
                   ^ Type.GetHashCode();
        }
    }

    /// <summary>
    /// Determines whether the specified <see cref="FileSystemStructureLink"/> instances are considered equal.
    /// </summary>
    /// <param name="left">The first <see cref="FileSystemStructureLink"/> object to compare.</param>
    /// <param name="right">The second <see cref="FileSystemStructureLink"/> object to compare.</param>
    /// <returns><see langword="true" /> if the <see cref="FileSystemStructureLink"/> objects are considered equal; otherwise, <see langword="false" />.</returns>
    public static bool operator ==(FileSystemStructureLink? left, FileSystemStructureLink? right) => Equals(left, right);
    /// <summary>
    /// Determines whether the specified <see cref="FileSystemStructureLink"/> instances are considered different.
    /// </summary>
    /// <param name="left">The first <see cref="FileSystemStructureLink"/> object to compare.</param>
    /// <param name="right">The second <see cref="FileSystemStructureLink"/> object to compare.</param>
    /// <returns><see langword="true" /> if the <see cref="FileSystemStructureLink"/> objects are considered different; otherwise, <see langword="false" />.</returns>
    public static bool operator !=(FileSystemStructureLink? left, FileSystemStructureLink? right) => !Equals(left, right);

    /// <summary>
    /// Refreshes information (like Exists, ModifyTime, etc.) about file/directory.
    /// </summary>
    [Obsolete("Please use " + nameof(RefreshInfo) + "instead.", true), EditorBrowsable(EditorBrowsableState.Never)]
    public void Refresh() => RefreshInfo();
}
