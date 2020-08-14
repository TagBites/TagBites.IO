using System;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;

namespace TagBites.IO
{
    /// <summary>
    /// Provides a mechanism for linking to the file version.
    /// This class cannot be inherited.
    /// </summary>
    public sealed class FileVersionLink : IFileResourceLink
    {
        private IFileVersionLinkInfo _info;
        private FileSystemLinkBag _bag;

        /// <inheritdoc />
        public FileSystem FileSystem => Source.FileSystem;
        /// <inheritdoc />
        public FileSystemLinkType Type => FileSystemLinkType.FileVersion;
        /// <summary>
        /// Gets information about file version.
        /// <returns>A <see cref="IFileVersionLinkInfo"/> object representing information about a file version.</returns>
        /// </summary>
        public IFileVersionLinkInfo Info => _info ??= GetInfo();
        /// <summary>
        /// Gets the link to the source file.
        /// <returns>A <see cref="FileLink"/> object representing the link to the source file.</returns>
        /// </summary>
        public FileLink Source { get; }

        /// <summary>
        /// Gets the full path of the file version.
        /// <returns>A <see cref="string"/> containing the full path of the file version.</returns>
        /// </summary>
        public string FullName => Source.FullName;
        /// <summary>
        /// Gets the name of the file version.
        /// </summary>
        /// <returns>A <see cref="string"/> that is the name of a file version, including the file version name extension.</returns>
        public string Name => Source.Name;
        /// <summary>
        /// Gets the name without extension part of the file version.
        /// <returns>A string containing the name without extension part of the file version.</returns>
        /// </summary>
        public string NameWithoutExtension => Source.NameWithoutExtension;
        /// <summary>
        /// Gets the extension part of the file version.
        /// <returns>A string containing the the extension part of the file version.</returns>
        /// </summary>
        public string Extension => Source.Extension;

        /// <summary>
        /// Gets a value indicating whether the file version exists.
        /// </summary>
        /// <returns><see langword="true" /> if the file version exists; otherwise, <see langword="false" />.</returns>
        public bool Exists => Info.Exists;
        /// <summary>
        /// Gets the creation time of the file version.
        /// <returns>The creation time of the file version.</returns>
        /// </summary>
        public DateTime CreationTime => ModifyTime;
        /// <summary>
        /// Gets the time when the current file version was last modified.
        /// </summary>
        /// <returns>The time the current file version was last modified.</returns>
        public DateTime ModifyTime { get; }

        /// <summary>
        /// Gets a value indicating whether the file version is read only.
        /// <returns><see langword="true" /> if the file version is read only; otherwise, <see langword="false" />.</returns>
        /// </summary>
        public bool IsReadOnly => true;

        /// <summary>
        /// Gets a value indicating whether the file version can be read.
        /// </summary>
        /// <returns><see langword="true" /> if the file version can be read; otherwise, <see langword="false" />.</returns>
        public bool CanRead => FileSystem.HasReadRightsInternal(this);
        /// <summary>
        /// Gets a value indicating whether the file version can be written.
        /// </summary>
        /// <returns><see langword="true" /> if the file version can be written; otherwise, <see langword="false" />.</returns>
        public bool CanWrite => FileSystem.HasWriteRightsInternal(this);

        /// <inheritdoc />
        public FileSystemLinkBag Bag => _bag ??= new FileSystemLinkBag();

        /// <summary>
        /// Gets the hash value for the file version.
        /// <returns>A <see cref="FileHash"/> object representing hash value for the file version.</returns>
        /// </summary>
        public FileHash Hash => Info.Hash;
        /// <summary>
        /// Gets the size, in bytes, of the file version.
        /// </summary>
        /// <returns>The size of the file version in bytes.</returns>
        public long Length => Info.Length;
        /// <summary>
        /// Gets a string representing the path to the content of the file version.
        /// </summary>
        /// <returns>A string representing the path to the content of the file version.</returns>
        public string ContentPath => Info.ContentPath;

        DateTime? IFileSystemLink.CreationTime => ModifyTime;
        DateTime? IFileSystemLink.ModifyTime => ModifyTime;

        internal FileVersionLink(FileLink source, DateTime modifyTime)
        {
            Source = source ?? throw new ArgumentNullException(nameof(source));
            ModifyTime = modifyTime;
        }
        internal FileVersionLink(FileLink source, IFileVersionLinkInfo info)
        {
            Source = source ?? throw new ArgumentNullException(nameof(source));
            _info = info ?? throw new ArgumentNullException(nameof(info));
            ModifyTime = info.ModifyTime;
        }


        /// <summary>
        /// Reads the file version.
        /// </summary>
        /// <returns>A read-only <see cref="Stream"/> on the specified file version.</returns>
        public Stream Read() => FileSystem.ReadFileVersionInternal(this);
        /// <summary>
        /// Asynchronously reads the file version.
        /// </summary>
        /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains a read-only <see cref="Stream"/> on the specified file version.</returns>
        public Task<Stream> ReadAsync() => FileSystem.ReadFileVersionAsyncInternal(this);
        /// <summary>
        /// Creates a file version.
        /// </summary>
        /// <param name="stream">The stream to which the contents of the current file version will be written.</param>
        public void Create(Stream stream) => FileSystem.CreateFileVersionInternal(this, stream);
        /// <summary>
        /// Asynchronously creates a file version.
        /// </summary>
        /// <param name="stream">The stream to which the contents of the current file version will be written.</param>
        /// <returns>The task object representing the asynchronous operation.</returns>
        public Task CreateAsync(Stream stream) => FileSystem.CreateFileVersionAsyncInternal(this, stream);
        /// <summary>
        /// Deletes the file version.
        /// </summary>
        public void Delete() => FileSystem.DeleteFileVersionInternal(this);
        /// <summary>
        /// Asynchronously deletes the file version.
        /// </summary>
        /// <returns>The task object representing the asynchronous operation.</returns>
        public Task DeleteAsync() => FileSystem.DeleteFileVersionAsyncInternal(this);
        /// <summary>
        /// Restores the file version.
        /// </summary>
        public void Restore() => FileSystem.RestoreFileVersionInternal(this);
        /// <summary>
        /// Asynchronously restores the file version.
        /// </summary>
        /// <returns>The task object representing the asynchronous operation.</returns>
        public Task RestoreAsync() => FileSystem.RestoreFileVersionAsyncInternal(this);

        /// <summary>
        /// Refreshes the state of the file version.
        /// </summary>
        public void Refresh() => _info = GetInfo();
        internal void NeedRefresh() => _info = null;
        internal void Update(IFileVersionLinkInfo info) => _info = info;
        private IFileVersionLinkInfo GetInfo() => FileSystem.GetFileVersionInfoInternal(this);

        /// <summary>
        /// Demands a read access to the file version.
        /// </summary>
        public void DemandReadAccess() => FileSystem.DemandReadRightsInternal(this);
        /// <summary>
        /// Demands a write access to the file version.
        /// </summary>
        public void DemandWriteAccess() => FileSystem.DemandWriteRightsInternal(this);

        /// <summary>
        /// Returns a value indicating whether the file version has equal content to other file/file version.
        /// </summary>
        /// <param name="other">The link to the file/file version to compare.</param>
        /// <returns><see langword="true" /> if the file version has equal content to other file/file version; otherwise, <see langword="false" />.</returns>
        public bool HasEqualContent(IFileResourceLink other) => FileSystem.HasEqualContentInternal(this, other);
        /// <summary>
        /// Asynchronously returns a value indicating whether the file version has equal content to other file/file version.
        /// </summary>
        /// <param name="other">The link to the file/file version to compare.</param>
        /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains a <see langword="true" /> if the file version has equal content to other file/file version; otherwise, <see langword="false" />.</returns>
        public Task<bool> HasEqualContentAsync(IFileResourceLink other) => FileSystem.HasEqualContentAsyncInternal(this, other);

        /// <inheritdoc />
        public override string ToString() => $"{FullName}, {ModifyTime.ToString(CultureInfo.InvariantCulture)}";
        private bool Equals(FileVersionLink other)
        {
            return Equals(Source, other.Source) && ModifyTime.Equals(other.ModifyTime);
        }
        /// <inheritdoc />
        public override bool Equals(object obj)
        {
            if (obj is null)
                return false;
            if (ReferenceEquals(this, obj))
                return true;

            return obj is FileVersionLink link && Equals(link);
        }
        /// <inheritdoc />
        public override int GetHashCode()
        {
            unchecked
            {
                return ((Source != null ? Source.GetHashCode() : 0) * 397) ^ ModifyTime.GetHashCode();
            }
        }

        /// <summary>
        /// Determines whether the specified <see cref="FileVersionLink"/> instances are considered equal.
        /// </summary>
        /// <param name="left">The first <see cref="FileVersionLink"/> object to compare.</param>
        /// <param name="right">The second <see cref="FileVersionLink"/> object to compare.</param>
        /// <returns><see langword="true" /> if the <see cref="FileVersionLink"/> objects are considered equal; otherwise, <see langword="false" />.</returns>
        public static bool operator ==(FileVersionLink left, FileVersionLink right) => Equals(left, right);
        /// <summary>
        /// Determines whether the specified <see cref="FileVersionLink"/> instances are considered different.
        /// </summary>
        /// <param name="left">The first <see cref="FileVersionLink"/> object to compare.</param>
        /// <param name="right">The second <see cref="FileVersionLink"/> object to compare.</param>
        /// <returns><see langword="true" /> if the <see cref="FileVersionLink"/> objects are considered different; otherwise, <see langword="false" />.</returns>
        public static bool operator !=(FileVersionLink left, FileVersionLink right) => !Equals(left, right);
    }
}
