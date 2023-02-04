namespace TagBites.IO.Operations;

/// <summary>
/// Provides direct read/write operations mechanism for <see cref="FileSystem"/>.
/// </summary>
[PublicAPI]
public interface IFileSystemDirectReadWriteOperations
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
    /// <returns>A stream to write content directly.</returns>
    Stream OpenFileStream(FileLink file, FileAccess access, bool overwrite);
}
