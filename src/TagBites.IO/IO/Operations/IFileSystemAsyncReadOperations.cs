namespace TagBites.IO.Operations;

/// <summary>
/// Provides an asynchronous read operations mechanism for <see cref="FileSystem"/>.
/// </summary>
[PublicAPI]
public interface IFileSystemAsyncReadOperations : IFileSystemOperations
{
    /// <summary>
    /// Returns information about a file/directory for the specified full name.
    /// </summary>
    /// <param name="fullName">The full path of the directory or file.</param>
    /// <returns>A <see cref="Task"/> of <see cref="IFileSystemStructureLinkInfo"/> representing information about a file/directory.</returns>
    Task<IFileSystemStructureLinkInfo?> GetLinkInfoAsync(string fullName);

    /// <summary>
    /// Asynchronously reads an existing file to a stream.
    /// </summary>
    /// <param name="file">The link to the file to be opened for reading.</param>
    /// <param name="stream">Stream to copy file content into.</param>
    /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains a read-only <see cref="Stream"/> for specified file.</returns>
    Task ReadFileAsync(FileLink file, Stream stream);

    /// <summary>
    /// Asynchronously retrieves a collection of strongly typed <see cref="IFileSystemStructureLinkInfo"/> objects representing the files and subdirectories that match the specified search criteria.
    /// </summary>
    /// <param name="directory">The link to the searched directory.</param>
    /// <param name="options">The options for matching  against the names of directories and files.</param>
    /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains a collection of information about the files or directories.</returns>
    Task<IList<IFileSystemStructureLinkInfo>> GetLinksAsync(DirectoryLink directory, FileSystem.ListingOptions options);
}
