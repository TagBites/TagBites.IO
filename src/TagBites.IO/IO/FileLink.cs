namespace TagBites.IO;

/// <summary>
/// Provides a mechanism for linking to the file.
/// This class cannot be inherited.
/// </summary>
[PublicAPI]
public sealed class FileLink : FileSystemStructureLink, IFileResourceLink
{
    /// <inheritdoc />
    public override FileSystemLinkType Type => FileSystemLinkType.File;
    /// <summary>
    /// Gets information about file.
    /// <returns>A <see cref="IFileLinkInfo"/> object representing information about a file.</returns>
    /// </summary>
    public new IFileLinkInfo Info => (IFileLinkInfo)base.Info;

    /// <summary>
    /// Gets a string representing the directory's full path.
    /// <returns>A <see cref="string"/> representing the directory's full path.</returns>
    /// </summary>
    public string DirectoryName => FileSystem.CorrectPathInternal(PathHelper.GetDirectoryName(FullName)!);
    /// <summary>
    /// Gets the name without extension part of the file.
    /// <returns>A string containing the name without extension part of the file.</returns>
    /// </summary>
    public string NameWithoutExtension => PathHelper.GetFileNameWithoutExtension(FullName);
    /// <summary>
    /// Gets the extension part of the file.
    /// <returns>A string containing the the extension part of the file.</returns>
    /// </summary>
    public string? Extension => PathHelper.GetExtension(FullName);

    /// <summary>
    /// Gets the hash value for the file.
    /// <returns>A <see cref="FileHash"/> object representing hash value for the file.</returns>
    /// </summary>
    public FileHash Hash => Info.Hash;
    /// <summary>
    /// Gets the size, in bytes, of the file.
    /// </summary>
    /// <returns>The size of the file in bytes.</returns>
    public long Length => Info.Length;
    /// <summary>
    /// Gets the path to the content of the file.
    /// </summary>
    /// <returns>A string representing the path to the content of the file.</returns>
    public string? ContentPath => Info.ContentPath;

    internal FileLink(FileSystem fileSystem, string fullName)
        : base(fileSystem, fullName)
    { }
    internal FileLink(FileSystem fileSystem, IFileLinkInfo info)
        : base(fileSystem, info)
    { }

    /// <summary>
    /// Reads the file to a stream.
    /// </summary>
    /// <returns>A read-only <see cref="Stream"/> on the specified file/file version.</returns>
    public void Read(Stream stream) => FileSystem.ReadFileInternal(this, stream);
    /// <summary>
    /// Asynchronously reads the file to a stream.
    /// </summary>
    /// <returns>The task object representing the asynchronous operation.</returns>
    public Task ReadAsync(Stream stream) => FileSystem.ReadFileAsyncInternal(this, stream);

    /// <summary>
    /// Creates or overwrites the file.
    /// </summary>
    /// <param name="stream">The stream to which the contents of the current file will be written.</param>
    /// <param name="overwrite"><see langword="true" /> if the file can be overwritten; otherwise, if the file exists, an exception will be thrown.</param>
    public void Write(Stream stream, bool overwrite = true) => FileSystem.WriteFileInternal(this, stream, overwrite);
    /// <summary>
    /// Asynchronously creates or overwrites the file.
    /// </summary>
    /// <param name="stream">The stream to which the contents of the current file will be written.</param>
    /// <param name="overwrite"><see langword="true" /> if the file can be overwritten; otherwise, if the file exists, an exception will be thrown.</param>
    /// <returns>The task object representing the asynchronous operation.</returns>
    public Task WriteAsync(Stream stream, bool overwrite = true) => FileSystem.WriteFileAsyncInternal(this, stream, overwrite);

    /// <summary>
    /// Opens direct stream for this file.
    /// </summary>
    /// <returns>A direct stream to content.</returns>
    public Stream Open(FileAccess mode) => FileSystem.OpenFileStreamInternal(this, mode, false);
    /// <summary>
    /// Asynchronously opens direct stream for this file.
    /// </summary>
    /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains a direct stream to content.</returns>
    public Task<Stream> OpenAsync(FileAccess mode) => FileSystem.OpenFileStreamAsyncInternal(this, mode, false);

    /// <summary>
    /// Opens direct read stream for this file.
    /// </summary>
    /// <returns>A stream to read content directly.</returns>
    public Stream OpenRead() => FileSystem.OpenFileStreamInternal(this, FileAccess.Read, false);
    /// <summary>
    /// Asynchronously opens direct read stream for this file.
    /// </summary>
    /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains a read-only <see cref="Stream"/> on the specified file.</returns>
    public Task<Stream> OpenReadAsync() => FileSystem.OpenFileStreamAsyncInternal(this, FileAccess.Read, false);

    /// <summary>
    /// Opens direct write stream for this file.
    /// </summary>
    /// <param name="overwrite"><see langword="true" /> if the file can be overwritten; otherwise, if the file exists, an exception will be thrown.</param>
    /// <returns>A stream to write content directly.</returns>
    public Stream OpenWrite(bool overwrite = true) => FileSystem.OpenFileStreamInternal(this, FileAccess.Write, overwrite);
    /// <summary>
    /// Asynchronously opens direct write stream for this file.
    /// </summary>
    /// <param name="overwrite"><see langword="true" /> if the file can be overwritten; otherwise, if the file exists, an exception will be thrown.</param>
    /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains a direct stream to write file's content.</returns>
    public Task<Stream> OpenWriteAsync(bool overwrite = true) => FileSystem.OpenFileStreamAsyncInternal(this, FileAccess.Write, overwrite);

    /// <summary>
    /// Opens direct read/write stream for this file.
    /// </summary>
    /// <returns>A stream to read/write content directly.</returns>
    public Stream OpenReadWrite() => FileSystem.OpenFileStreamInternal(this, FileAccess.ReadWrite, true);
    /// <summary>
    /// Asynchronously opens direct read/write stream for this file.
    /// </summary>
    /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains a direct stream to read/write file's content.</returns>
    public Task<Stream> OpenReadWriteAsync() => FileSystem.OpenFileStreamAsyncInternal(this, FileAccess.ReadWrite, true);

    /// <summary>
    /// Retrieves a collection of the file versions.
    /// </summary>
    /// <returns>A collection of strongly typed <see cref="FileVersionLink"/> objects representing the file versions.</returns>
    public IList<FileVersionLink> GetHistoryVersions() => FileSystem.GetFileVersionsInternal(this);
    /// <summary>
    /// Asynchronously retrieves a collection of the file versions.
    /// </summary>
    /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains A collection of strongly typed <see cref="FileVersionLink"/> objects representing the file versions.</returns>
    public Task<IList<FileVersionLink>> GetHistoryVersionsAsync() => FileSystem.GetFileVersionsAsyncInternal(this);

    //public bool TryLock(bool lockReadAccess = false, bool takeOver = false) => FileSystem.TryLockFileInternal(this, lockReadAccess, takeOver);
    //public void Unlock() => FileSystem.UnlockFileInternal();

    /// <summary>
    /// Returns a value indicating whether the file has equal content to other file/file version.
    /// </summary>
    /// <param name="other">The link to the file/file version to compare.</param>
    /// <returns><see langword="true" /> if the file has equal content to other file/file version; otherwise, <see langword="false" />.</returns>
    public bool HasEqualContent(IFileResourceLink other) => FileSystem.HasEqualContentInternal(this, other);
    /// <summary>
    /// Asynchronously returns a value indicating whether the file has equal content to other file/file version.
    /// </summary>
    /// <param name="other">The link to the file/file version to compare.</param>
    /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains a <see langword="true" /> if the file has equal content to other file/file version; otherwise, <see langword="false" />.</returns>
    public Task<bool> HasEqualContentAsync(IFileResourceLink other) => FileSystem.HasEqualContentAsyncInternal(this, other);

    private protected override IFileSystemStructureLinkInfo GetInfo() => FileSystem.GetFileInfoInternal(FullName);
    private protected override Task<IFileSystemStructureLinkInfo> GetInfoAsync() => FileSystem.GetFileInfoAsyncInternal(FullName);

    /// <summary>
    /// Reads the file.
    /// </summary>
    /// <returns>A read-only <see cref="Stream"/> on the specified file/file version.</returns>
    [Obsolete("Please use OpenRead instead.")]
    public Stream Read() => OpenRead();
    /// <summary>
    /// Asynchronously reads the file.
    /// </summary>
    /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains a read-only <see cref="Stream"/> on the specified file.</returns>
    [Obsolete("Please use OpenReadAsync instead.")]
    public Task<Stream> ReadAsync() => OpenReadAsync();
}
