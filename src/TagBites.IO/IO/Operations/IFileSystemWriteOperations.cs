using System.IO;

namespace TagBites.IO.Operations
{
    /// <summary>
    /// Provides an operations mechanism for <see cref="FileSystem"/>.
    /// </summary>
    public interface IFileSystemWriteOperations : IFileSystemReadOperations
    {
        /// <summary>
        /// Creates a file in the specified handle.
        /// </summary>
        /// <param name="file">The handle for the file being written.</param>
        /// <param name="stream">The stream from which the contents is written to the file.</param>
        /// <returns>A <see cref="IFileLinkInfo"/> object representing information about the link to the created file.</returns>
        IFileLinkInfo CreateNewFile(FileLink file, Stream stream);
        /// <summary>
        /// Creates or overwrites a file in the specified handle.
        /// </summary>
        /// <param name="file">The handle for the file being written.</param>
        /// <param name="stream">The stream from which the contents is written to the file.</param>
        /// <returns>A <see cref="IFileLinkInfo"/> object representing information about the link to the created or overwritten file.</returns>
        IFileLinkInfo WriteFile(FileLink file, Stream stream);
        /// <summary>
        /// Moves a specified file and its contents to a new location.
        /// </summary>
        /// <param name="source">The handle for the file being moved.</param>
        /// <param name="destination">The link to the new location of <paramref name="source"/>.</param>
        /// <returns>A <see cref="IFileLinkInfo"/> object representing information about the link to the moved file.</returns>
        IFileLinkInfo MoveFile(FileLink source, FileLink destination);
        /// <summary>
        /// Deletes the specified file.
        /// </summary>
        /// <param name="file">The link to the file being deleted.</param>
        void DeleteFile(FileLink file);

        /// <summary>
        /// Creates all directories and subdirectories in the specified path unless they already exist.
        /// </summary>
        /// <param name="directory">A link to the directory being created.</param>
        /// <returns>A <see cref="IFileSystemStructureLinkInfo"/> object representing information about the link to the created directory.</returns>
        IFileSystemStructureLinkInfo CreateDirectory(DirectoryLink directory);
        /// <summary>
        /// Moves a specified directory and its contents to a new location.
        /// </summary>
        /// <param name="source">The handle for the directory being moved.</param>
        /// <param name="destination">The link to the new location of <paramref name="source"/>.</param>
        /// <returns>A <see cref="IFileSystemStructureLinkInfo"/> object representing information about the link to the moved directory.</returns>
        IFileSystemStructureLinkInfo MoveDirectory(DirectoryLink source, DirectoryLink destination);
        /// <summary>
        /// Deletes a specified directory, and optionally any subdirectories.
        /// </summary>
        /// <param name="directory">The handle for the directory being  deleted.</param>
        /// <param name="recursive"><see langword="true" /> to remove directories, subdirectories, and files in path; otherwise, <see langword="false" />.</param>
        void DeleteDirectory(DirectoryLink directory, bool recursive);

        /// <summary>
        /// Updates a metadata information about the file/directory.
        /// </summary>
        /// <param name="link">The handle for the directory or file to be updated.</param>
        /// <param name="metadata">The metadata of the directory or file.</param>
        /// <returns>A <see cref="IFileSystemStructureLinkInfo"/> object representing information about the link to the updated file/directory.</returns>
        IFileSystemStructureLinkInfo UpdateMetadata(FileSystemStructureLink link, IFileSystemLinkMetadata metadata);
    }
}
