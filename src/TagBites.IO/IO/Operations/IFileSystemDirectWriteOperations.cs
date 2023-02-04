namespace TagBites.IO.Operations;

/// <summary>
/// Provides direct write operations mechanism for <see cref="FileSystem"/>.
/// </summary>
public interface IFileSystemDirectWriteOperations : IFileSystemOperations
{
    /// <summary>
    /// Opens write stream for the file in the specified handle.
    /// </summary>
    /// <param name="file">The handle for the file being written.</param>
    /// <param name="overwrite"><see langword="true" /> if the file can be overwritten; otherwise, if the file exists, an exception will be thrown.</param>
    /// <returns>A stream to write content directly.</returns>
    Stream OpenFileWrite(FileLink file, bool overwrite);

    /// <summary>
    /// Opens read/write stream for the file in the specified handle.
    /// </summary>
    /// <param name="file">The handle for the file.</param>
    /// <returns>A stream to read/write content directly.</returns>
    Stream OpenFileReadWrite(FileLink file);
}
