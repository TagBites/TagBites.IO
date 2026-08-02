namespace TagBites.IO;

/// <summary>
/// Represents information about the file.
/// </summary>
public interface IFileLinkInfo : IFileSystemStructureLinkInfo
{
    //IFileLinkLockInfo LockInfo { get; }

    /// <summary>
    /// Gets a string representing the path to the content of file.
    /// </summary>
    /// <returns>A string representing the path to the content of file.</returns>
    string? ContentPath { get; }
    /// <summary>
    /// Gets the hash value for a file.
    /// </summary>
    /// <returns>A <see cref="FileHash"/> object representing hash value for a file.</returns>
    FileHash Hash { get; }
    /// <summary>
    /// Gets the size, in bytes, of the current file.
    /// </summary>
    /// <returns>The size of the current file in bytes.</returns>
    long Length { get; }
}
