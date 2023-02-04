namespace TagBites.IO.Operations;

/// <summary>
/// Provides asynchronous and direct read/write operations mechanism for <see cref="FileSystem"/>.
/// </summary>
[PublicAPI]
public interface IFileSystemAsyncDirectReadWriteOperations
{
    /// <summary>
    /// Supported direct access kind.
    /// ReadWrite means that all 3 kinds are supported.
    /// </summary>
    FileAccess GetSupportedDirectAccess(FileLink file);

    /// <summary>
    /// Opens stream for the file in the specified handle.
    /// </summary>
    /// <param name="file">The handle for the file being written.</param>
    /// <param name="access">Type of access to file.</param>
    /// <param name="overwrite"><see langword="true" /> if the file can be overwritten; otherwise, if the file exists, an exception will be thrown.</param>
    /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains a file stream.</returns>
    Task<Stream> OpenFileStreamAsync(FileLink file, FileAccess access, bool overwrite);
}
