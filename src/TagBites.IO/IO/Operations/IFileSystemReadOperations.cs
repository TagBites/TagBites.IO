namespace TagBites.IO.Operations;

/// <summary>
/// Provides an read operations mechanism for <see cref="FileSystem"/>.
/// </summary>
[PublicAPI]
public interface IFileSystemReadOperations : IFileSystemOperations
{
    /// <summary>
    /// Returns information about a file/directory for the specified full name.
    /// </summary>
    /// <param name="fullName">The full path of the directory or file.</param>
    /// <returns>A <see cref="IFileSystemStructureLinkInfo"/> representing information about a file/directory.</returns>
    IFileSystemStructureLinkInfo? GetLinkInfo(string fullName);

    /// <summary>
    /// Reads an existing file to stream
    /// </summary>
    /// <param name="file">The link to the file to be opened for reading.</param>
    /// <param name="stream">Stream to copy file content into.</param>
    void ReadFile(FileLink file, Stream stream);

    /// <summary>
    /// Retrieves a collection of information about files and subdirectories that match the specified search options.
    /// </summary>
    /// <param name="directory">The link to the searched directory.</param>
    /// <param name="options">The options for matching  against the names of directories and files.</param>
    /// <returns>A collection of strongly typed <see cref="IFileSystemStructureLinkInfo"/> objects representing information about the files or subdirectories.</returns>
    IList<IFileSystemStructureLinkInfo> GetLinks(DirectoryLink directory, FileSystem.ListingOptions options);
}
