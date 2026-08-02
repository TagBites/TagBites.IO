namespace TagBites.IO.Operations;

/// <summary>
/// Provides information about the metadata supported by a <see cref="FileSystem"/>.
/// </summary>
[PublicAPI]
public interface IFileSystemMetadataSupport
{
    /// <summary>
    /// Gets whether file system supports hidden metadata.
    /// </summary>
    public bool SupportsIsHiddenMetadata { get; }
    /// <summary>
    /// Gets whether file system supports readonly metadata.
    /// </summary>
    public bool SupportsIsReadOnlyMetadata { get; }
    /// <summary>
    /// Gets whether file system supports last write time metadata.
    /// </summary>
    public bool SupportsLastWriteTimeMetadata { get; }
}
