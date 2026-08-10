namespace TagBites.IO.Operations;

/// <summary>
/// Provides information about the optional features supported by a <see cref="FileSystem"/>.
/// </summary>
/// <remarks>
/// Operations that do not implement this interface support no optional feature.
/// </remarks>
[PublicAPI]
public interface IFileSystemFeatureSupport
{
    /// <summary>
    /// Gets the optional features supported by the file system.
    /// </summary>
    FileSystemOperationsFeatures Features { get; }
}
