using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace TagBites.IO.Operations
{
    /// <summary>
    /// Provides a mechanism for file history asynchronous operations for <see cref="FileSystem"/>.
    /// </summary>
    public interface IFileSystemAsyncHistoryOperations
    {
        /// <summary>
        /// Returns information about a file version for the specified file and modification date.
        /// </summary>
        /// <param name="fullName">The full path of the fle.</param>
        /// <param name="modifyTime">The <see cref="DateTime"/> of a file modification.</param>
        /// <returns>A <see cref="IFileVersionLinkInfo"/> object representing a file version.</returns>
        IFileVersionLinkInfo GetFileVersionInfo(string fullName, DateTime modifyTime);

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

        /// <summary>
        /// Asynchronously opens an existing file version to read.
        /// </summary>
        /// <param name="file">The link to the file version to be opened for reading.</param>
        /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains a read-only <see cref="Stream"/> for specified file version.</returns>
        Task<Stream> ReadFileVersionAsync(FileVersionLink file);
        /// <summary>
        /// Asynchronously creates a file version for specified file version link.e. 
        /// </summary>
        /// <param name="file">The handle for the file version being created.</param>
        /// <param name="stream">The stream to which the contents of the current file version will be created.</param>
        /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains the information about the link to the created file version.</returns>
        Task<IFileVersionLinkInfo> CreateFileVersionAsync(FileVersionLink file, Stream stream);
        /// <summary>
        /// Asynchronously deletes the specified file version.
        /// </summary>
        /// <param name="file">The link to the file version being deleted.</param>
        /// <returns>The task object representing the asynchronous operation.</returns>
        Task DeleteFileVersionAsync(FileVersionLink file);
        /// <summary>
        /// Asynchronously retrieves a collection of the file versions since specified date time.
        /// </summary>
        /// <param name="file">The link to the file.</param>
        /// <param name="since">A <see cref="DateTime"/> since which the file version are retrieving.</param>
        /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains A collection of strongly typed <see cref="IFileVersionLinkInfo"/> objects representing information the files versions since specified date time.</returns>
        Task<IList<IFileVersionLinkInfo>> GetFileVersionsAsync(FileLink file, DateTime? since);
    }
}
