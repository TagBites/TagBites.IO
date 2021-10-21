using System.IO;
using System.Threading.Tasks;

namespace TagBites.IO.Operations
{
    /// <summary>
    /// Provides an asynchronous operations mechanism for <see cref="FileSystem"/>.
    /// </summary>
    public interface IFileSystemAsyncWriteOperations : IFileSystemAsyncReadOperations
    {
        /// <summary>
        /// Asynchronously creates a file in the specified handle. 
        /// </summary>
        /// <param name="file">The handle for the file being written.</param>
        /// <param name="stream">The stream from which the contents is written to the file.</param>
        /// <returns>A <see cref="IFileLinkInfo"/> object representing information about the link to the created file.</returns>
        Task<IFileLinkInfo> CreateNewFileAsync(FileLink file, Stream stream);
        /// <summary>
        /// Asynchronously creates or overwrites a file in the specified handle. 
        /// </summary>
        /// <param name="file">The handle for the file being written.</param>
        /// <param name="stream">The stream from which the contents is written to the file.</param>
        /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains the information about the link to the created or overwritten file.</returns>
        Task<IFileLinkInfo> WriteFileAsync(FileLink file, Stream stream);
        /// <summary>
        /// Asynchronously moves a specified file and its contents to a new location.
        /// </summary>
        /// <param name="source">The handle for the file being moved.</param>
        /// <param name="destination">The link to the new location of <paramref name="source"/>.</param>
        /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains the information about the link to the moved file.</returns>
        Task<IFileLinkInfo> MoveFileAsync(FileLink source, FileLink destination);
        /// <summary>
        /// Asynchronously deletes the specified file.
        /// </summary>
        /// <param name="file">The link to the file being deleted.</param>
        /// <returns>The task object representing the asynchronous operation.</returns>
        Task DeleteFileAsync(FileLink file);

        /// <summary>
        /// Asynchronously creates all directories and subdirectories in the specified path unless they already exist.
        /// </summary>
        /// <param name="directory">A link to the directory being created.</param>
        /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains the information about the link to the created directory.</returns>
        Task<IFileSystemStructureLinkInfo> CreateDirectoryAsync(DirectoryLink directory);
        /// <summary>
        /// Asynchronously moves a specified directory and its contents to a new location.
        /// </summary>
        /// <param name="source">The handle for the directory being moved.</param>
        /// <param name="destination">The link to the new location of <paramref name="source"/>.</param>
        /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains the information about the link to the moved directory.</returns>
        Task<IFileSystemStructureLinkInfo> MoveDirectoryAsync(DirectoryLink source, DirectoryLink destination);
        /// <summary>
        /// Asynchronously deletes a specified directory, and optionally any subdirectories.
        /// </summary>
        /// <param name="directory">The handle for the directory being  deleted.</param>
        /// <param name="recursive"><see langword="true" /> to remove the current directory, all its subdirectories; otherwise, <see langword="false" />.</param>
        /// <returns>The task object representing the asynchronous operation.</returns>
        Task DeleteDirectoryAsync(DirectoryLink directory, bool recursive);

        /// <summary>
        /// Asynchronously updates a metadata information about the file/directory.
        /// </summary>
        /// <param name="link">The handle for the directory or file to be updated.</param>
        /// <param name="metadata">The metadata of the directory or file.</param>
        /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains the information about the link to the updated file/directory.</returns>
        Task<IFileSystemStructureLinkInfo> UpdateMetadataAsync(FileSystemStructureLink link, IFileSystemLinkMetadata metadata);
    }
}
