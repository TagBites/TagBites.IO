using System.Collections.Generic;
using System.IO;

namespace TagBites.IO.Operations
{
    /// <summary>
    /// Provides an read operations mechanism for <see cref="FileSystem"/>.
    /// </summary>
    public interface IFileSystemReadOperations : IFileSystemOperations
    {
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
    }
}
