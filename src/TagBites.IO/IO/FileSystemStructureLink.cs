using System;
using System.ComponentModel;
using System.Threading.Tasks;
using TagBites.Utils;

namespace TagBites.IO
{
    /// <summary>
    /// Provides the base class for both <see cref="DirectoryLink" /> and <see cref="FileLink" /> objects.
    /// </summary>
    public abstract class FileSystemStructureLink : IFileSystemLink
    {
        private DirectoryLink _parent;
        private IFileSystemStructureLinkInfo _info;
        private FileSystemLinkBag _bag;

        /// <inheritdoc />
        public FileSystem FileSystem { get; }
        /// <inheritdoc />
        public abstract FileSystemLinkType Type { get; }
        /// <summary>
        /// Gets information about file/directory.
        /// <returns>A <see cref="IFileSystemStructureLinkInfo"/> object representing information about a file/directory.</returns>
        /// </summary>
        public IFileSystemStructureLinkInfo Info => _info ??= GetInfo();
        /// <summary>
        /// Gets a link to a directory being parent of file/directory associated with current link.
        /// <returns>A <see cref="DirectoryLink"/> object representing a directory being parent of file/directory associated with current link.</returns>
        /// </summary>
        public DirectoryLink Parent
        {
            get
            {
                if (_parent == null)
                    _parent = FileSystem.GetParentDirectoryLinkInternal(FullName);

                return _parent;
            }
            internal set => _parent = value;
        }
        /// <summary>
        /// Gets a full name of a directory being parent of file/directory associated with current link.
        /// <returns>A <see cref="string"/> representing a full name of a directory being parent of file/directory associated with current link.</returns>
        /// </summary>
        public string ParentFullName
        {
            get
            {
                var p = PathHelper.GetDirectoryName(FullName);
                if (string.IsNullOrEmpty(p))
                    return null;
                return FileSystem.CorrectPathInternal(p);
            }
        }

        /// <summary>
        /// Gets the full path of the file/directory.
        /// <returns>A <see cref="string"/> containing the full path of the file/directory.</returns>
        /// </summary>
        public string FullName { get; }
        /// <summary>
        /// For files, gets the name of the file. For directories, gets the name of the last directory in the hierarchy if a hierarchy exists. Otherwise, the <see langword="Name" /> property gets the name of the directory.
        /// </summary>
        /// <returns>A <see cref="string"/> that is the name of the parent directory, the name of the last directory in the hierarchy, or the name of a file., including the file name extension.</returns>
        public string Name
        {
            get
            {
                var name = PathHelper.GetFileName(FullName);
                if (string.IsNullOrEmpty(name) && Type == FileSystemLinkType.Directory)
                    return FullName;
                return name;
            }
        }

        internal bool FullNameExists => Exists || ExistsAsDifferentResource;
        /// <summary>
        /// Gets a value indicating whether the current link exists is different file system link.
        /// <returns><see langword="true" /> if the current link exists is different file system link; otherwise, <see langword="false" />.</returns>
        /// </summary>
        public bool ExistsAsDifferentResource => Info is FileSystem.ExistsAsDifferentFileSystemLinkInfo;
        /// <summary>
        /// Gets a value indicating whether the file/directory exists.
        /// </summary>
        /// <returns><see langword="true" /> if the file/directory exists; otherwise, <see langword="false" />.</returns>
        public bool Exists => Info.Exists;
        /// <summary>
        /// Gets the creation time of the file/directory.
        /// <returns>The creation time of the file/directory.</returns>
        /// </summary>
        public DateTime? CreationTime => Info.CreationTime;
        /// <summary>
        /// Gets the time when the current file/directory was last modified.
        /// </summary>
        /// <returns>The time the current file/directory was last modified.</returns>
        public DateTime? ModifyTime => Info.LastWriteTime;

        /// <summary>
        /// Gets a value indicating whether the file/directory is read only.
        /// <returns><see langword="true" /> if the file/directory is read only; otherwise, <see langword="false" />.</returns>
        /// </summary>
        public virtual bool IsReadOnly => Info.IsReadOnly;
        /// <summary>
        /// Gets a value indicating whether the file/directory is hidden.
        /// <returns></returns>
        /// </summary>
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
        public FileSystemLinkBag Bag => _bag ??= new FileSystemLinkBag();

        /// <summary>
        /// Initializes a new instance of the <see cref="FileSystemStructureLink"/> class for a specified file system and full name.
        /// </summary>
        /// <param name="fileSystem">The file system to which the the created object belongs.</param>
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
                throw new Exception("Different full name in IFileSystemStructureLinkInfo.FullName.");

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
        /// <returns><see langword="true" /> if the current the current instance is parent of the<paramref name="link"/>; otherwise, <see langword="false" />.</returns>
        public bool IsParentOf(FileSystemStructureLink link)
        {
            var prefix = !FullName.EndsWith("/") ? FullName + "/" : FullName;
            return link.FullName.StartsWith(prefix);
        }
        /// <summary>
        /// Retrieves a relative name of directory associated with specified link.
        /// </summary>
        /// <param name="parent">The link to the directory</param>
        /// <returns>A <see cref="string"/> containing the a relative name of directory associated with specified link.</returns>
        public string GetRelativeNameTo(DirectoryLink parent)
        {
            var prefix = !parent.FullName.EndsWith("/") ? parent.FullName + "/" : parent.FullName;
            if (!FullName.StartsWith(prefix))
                return null;

            return FullName.Remove(0, prefix.Length);
        }

        /// <inheritdoc />
        public override string ToString() => FullName;
        /// <inheritdoc />
        public override bool Equals(object obj)
        {
            if (obj is null)
                return false;
            if (ReferenceEquals(this, obj))
                return true;
            if (obj.GetType() != GetType())
                return false;

            var other = (FileSystemStructureLink)obj;
            return Equals(FileSystem, other.FileSystem) && string.Equals(FullName, other.FullName);
        }
        /// <inheritdoc />
        public override int GetHashCode()
        {
            unchecked
            {
                return ((FileSystem != null ? FileSystem.GetHashCode() : 0) * 397)
                       ^ (FullName != null ? FullName.GetHashCode() : 0)
                       ^ Type.GetHashCode();
            }
        }

        /// <summary>
        /// Determines whether the specified <see cref="FileSystemStructureLink"/> instances are considered equal.
        /// </summary>
        /// <param name="left">The first <see cref="FileSystemStructureLink"/> object to compare.</param>
        /// <param name="right">The second <see cref="FileSystemStructureLink"/> object to compare.</param>
        /// <returns><see langword="true" /> if the <see cref="FileSystemStructureLink"/> objects are considered equal; otherwise, <see langword="false" />.</returns>
        public static bool operator ==(FileSystemStructureLink left, FileSystemStructureLink right) => Equals(left, right);
        /// <summary>
        /// Determines whether the specified <see cref="FileSystemStructureLink"/> instances are considered different.
        /// </summary>
        /// <param name="left">The first <see cref="FileSystemStructureLink"/> object to compare.</param>
        /// <param name="right">The second <see cref="FileSystemStructureLink"/> object to compare.</param>
        /// <returns><see langword="true" /> if the <see cref="FileSystemStructureLink"/> objects are considered different; otherwise, <see langword="false" />.</returns>
        public static bool operator !=(FileSystemStructureLink left, FileSystemStructureLink right) => !Equals(left, right);

        /// <summary>
        /// Refreshes information (like Exists, ModifyTime, etc.) about file/directory.
        /// </summary>
        [Obsolete("Please use " + nameof(RefreshInfo) + "instead.", true), EditorBrowsable(EditorBrowsableState.Never)]
        public void Refresh() => RefreshInfo();
    }
}
