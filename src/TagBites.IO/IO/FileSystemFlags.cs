namespace TagBites.IO;

/// <summary>
/// Specifies optional behavior flags for a <see cref="FileSystem"/> instance.
/// </summary>
public enum FileSystemFlags
{
    /// <summary>
    /// Directories are not real, distinct resources but are simulated as key prefixes (as in
    /// object storages like S3 or Azure Blob Storage), so directory-specific bookkeeping such
    /// as automatic parent-directory creation is skipped.
    /// </summary>
    IsDirectoryAsPrefix = 1
}
