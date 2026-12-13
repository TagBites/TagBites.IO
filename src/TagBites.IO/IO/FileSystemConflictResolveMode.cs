namespace TagBites.IO;

/// <summary>
/// Specifies the file system conflict resolve mode.
/// </summary>
public enum FileSystemConflictResolveMode
{
    /// <summary>
    /// Skip.
    /// </summary>
    Skip,
    /// <summary>
    /// Overwrite.
    /// </summary>
    Overwrite,
    /// <summary>
    /// Merge directories.
    /// </summary>
    MergeDirectories,
    /// <summary>
    /// Change source name.
    /// </summary>
    ChangeSourceName,
    /// <summary>
    /// Error.
    /// </summary>
    Error
}
