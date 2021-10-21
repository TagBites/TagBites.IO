using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using TagBites.Utils;

namespace TagBites.IO
{
    /// <summary>
    /// Provides a mechanism for linking to the file.
    /// This class cannot be inherited.
    /// </summary>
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
        public string DirectoryName => FileSystem.CorrectPathInternal(PathHelper.GetDirectoryName(FullName));
        /// <summary>
        /// Gets the name without extension part of the file.
        /// <returns>A string containing the name without extension part of the file.</returns>
        /// </summary>
        public string NameWithoutExtension => PathHelper.GetFileNameWithoutExtension(FullName);
        /// <summary>
        /// Gets the extension part of the file.
        /// <returns>A string containing the the extension part of the file.</returns>
        /// </summary>
        public string Extension => PathHelper.GetExtension(FullName);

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
        public string ContentPath => Info.ContentPath;

        internal FileLink(FileSystem fileSystem, string fullName)
            : base(fileSystem, fullName)
        { }
        internal FileLink(FileSystem fileSystem, IFileLinkInfo info)
            : base(fileSystem, info)
        { }


        /// <summary>
        /// Reads the file.
        /// </summary>
        /// <returns>A read-only <see cref="Stream"/> on the specified file/file version.</returns>
        public Stream Read() => FileSystem.ReadFileInternal(this);
        /// <summary>
        /// Asynchronously reads the file.
        /// </summary>
        /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains a read-only <see cref="Stream"/> on the specified file.</returns>
        public Task<Stream> ReadAsync() => FileSystem.ReadFileAsyncInternal(this);

        /// <summary>
        /// Creates the file.
        /// </summary>
        /// <param name="stream">The stream to which the contents of the current file will be written.</param>
        public void CreateNew(Stream stream) => FileSystem.CreateNewFileInternal(this, stream);
        /// <summary>
        /// Asynchronously creates the file.
        /// </summary>
        /// <param name="stream">The stream to which the contents of the current file will be written.</param>
        /// <returns>The task object representing the asynchronous operation.</returns>
        public Task CreateNewAsync(Stream stream) => FileSystem.CreateNewFileAsyncInternal(this, stream);
        /// <summary>
        /// Creates or overwrites the file.
        /// </summary>
        /// <param name="stream">The stream to which the contents of the current file will be written.</param>
        public void Write(Stream stream) => FileSystem.WriteFileInternal(this, stream);
        /// <summary>
        /// Asynchronously creates or overwrites the file.
        /// </summary>
        /// <param name="stream">The stream to which the contents of the current file will be written.</param>
        /// <returns>The task object representing the asynchronous operation.</returns>
        public Task WriteAsync(Stream stream) => FileSystem.WriteFileAsyncInternal(this, stream);

        /// <summary>
        /// Retrieves a collection of the file versions.
        /// </summary>
        /// <returns>A collection of strongly typed <see cref="FileVersionLink"/> objects representing the file versions.</returns>
        public IList<FileVersionLink> GetHistoryVersions() => FileSystem.GetFileVersionsInternal(this, null);
        /// <summary>
        /// Asynchronously retrieves a collection of the file versions.
        /// </summary>
        /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains A collection of strongly typed <see cref="FileVersionLink"/> objects representing the file versions.</returns>
        public Task<IList<FileVersionLink>> GetHistoryVersionsAsync() => FileSystem.GetFileVersionsAsyncInternal(this, null);
        /// <summary>
        /// Retrieves a collection of the file versions since specified date time.
        /// </summary>
        /// <param name="since">>A <see cref="DateTime"/> since which the file version are retrieving.</param>
        /// <returns>A collection of strongly typed <see cref="FileVersionLink"/> objects representing the file versions since specified date time.</returns>
        public IList<FileVersionLink> GetHistoryVersions(DateTime since) => FileSystem.GetFileVersionsInternal(this, since);
        /// <summary>
        /// Asynchronously retrieves a collection of the file versions since specified date time.
        /// </summary>
        /// <param name="since">>A <see cref="DateTime"/> since which the file version are retrieving.</param>
        /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains A collection of strongly typed <see cref="FileVersionLink"/> objects representing the file versions since specified date time.</returns>
        public Task<IList<FileVersionLink>> GetHistoryVersionsAsync(DateTime since) => FileSystem.GetFileVersionsAsyncInternal(this, since);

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

        /// <summary>
        /// Gets the information about the file.
        /// </summary>
        /// <returns>A <see cref="IFileSystemStructureLinkInfo"/> object representing the information about the file.</returns>
        protected override IFileSystemStructureLinkInfo GetInfo() => FileSystem.GetFileInfoInternal(this);
    }
}
