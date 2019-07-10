using System;
using System.Collections.Generic;
using System.IO;

namespace TagBites.IO.Operations
{
    /// <summary>
    /// Provides a mechanism for file history operations for <see cref="FileSystem"/>.
    /// </summary>
    public interface IFileSystemHistoryOperations
    {
        /// <summary>
        /// Returns information about a file version for the specified file and modification date.
        /// </summary>
        /// <param name="fullName">The full path of the fle.</param>
        /// <param name="modifyTime">The <see cref="DateTime"/> of a file modification.</param>
        /// <returns>A <see cref="IFileVersionLinkInfo"/> object representing a file version.</returns>
        IFileVersionLinkInfo GetFileVersionInfo(string fullName, DateTime modifyTime);

        /// <summary>
        /// Reads the specified file version.
        /// </summary>
        /// <param name="file">The link to the file version to be opened for reading.</param>
        /// <returns>A read-only <see cref="Stream"/> for specified file version.</returns>
        Stream ReadFileVersion(FileVersionLink file);
        /// <summary>
        /// Creates a file version for specified file version link. 
        /// </summary>
        /// <param name="file">The handle for the file version being created.</param>
        /// <param name="stream">The stream to which the contents of the current file version will be created.</param>
        /// <returns>A <see cref="IFileVersionLinkInfo"/> object representing information about the link to the created file version.</returns>
        IFileVersionLinkInfo CreateFileVersion(FileVersionLink file, Stream stream);
        /// <summary>
        /// Deletes the specified file version.
        /// </summary>
        /// <param name="file">The link to the file version being deleted.</param>
        void DeleteFileVersion(FileVersionLink file);
        /// <summary>
        /// Retrieves a collection of file versions since specified date time.
        /// </summary>
        /// <param name="file">The link to the file.</param>
        /// <param name="since">A <see cref="DateTime"/> since which the file version are retrieving.</param>
        /// <returns>A collection of strongly typed <see cref="IFileVersionLinkInfo"/> objects representing the file versions since specified date time.</returns>
        IList<IFileVersionLinkInfo> GetFileVersions(FileLink file, DateTime? since);

        /// <summary>
        /// Determines whether a file version has access to read.
        /// </summary>
        /// <param name="link">The handle for the file version being checked.</param>
        /// <returns><see langword="true" /> if the file version can be read; otherwise, <see langword="false" />.</returns>
        bool HasReadAccess(FileVersionLink link);
        /// <summary>
        /// Determines whether a file version has access to written.
        /// </summary>
        /// <param name="link">he handle for the file version being checked.</param>
        /// <returns><see langword="true" /> if the file version can be written; otherwise, <see langword="false" />.</returns>
        bool HasWriteAccess(FileVersionLink link);
    }
}
