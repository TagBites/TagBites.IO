using System.Collections.Generic;
using System.IO;

namespace TagBites.IO.Operations
{
    /// <summary>
    /// Provides an read operations mechanism for <see cref="FileSystem"/>.
    /// </summary>
    public interface IFileSystemReadOperations
    {
        /// <summary>
        /// Returns information about a file/directory for the specified full name.
        /// </summary>
        /// <param name="fullName">The full path of the directory or file.</param>
        /// <returns>A <see cref="IFileSystemStructureLinkInfo"/> representing information about a file/directory.</returns>
        IFileSystemStructureLinkInfo GetLinkInfo(string fullName);

        /// <summary>
        /// Opens an existing file to read.
        /// </summary>
        /// <param name="file">The link to the file to be opened for reading.</param>
        /// <returns>A <see cref="Stream"/> object representing a read-only stream for specified file.</returns>
        Stream ReadFile(FileLink file);

        /// <summary>
        /// Retrieves a collection of information about files and subdirectories that match the specified search options.
        /// </summary>
        /// <param name="directory">The link to the searched directory.</param>
        /// <param name="options">The options for matching  against the names of directories and files.</param>
        /// <returns>A collection of strongly typed <see cref="IFileSystemStructureLinkInfo"/> objects representing information about the files or subdirectories.</returns>
        IList<IFileSystemStructureLinkInfo> GetLinks(DirectoryLink directory, FileSystem.ListingOptions options);

        /// <summary>
        /// Gets a correct path for specified path.
        /// </summary>
        /// <param name="path">The path to correct.</param>
        /// <returns>A <see cref="string"/> representing the correct path.</returns>
        string CorrectPath(string path);
    }
}
