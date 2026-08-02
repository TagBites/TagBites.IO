namespace TagBites.IO.Operations;

/// <summary>
/// Provides the basic operations of a <see cref="FileSystem"/>.
/// </summary>
[PublicAPI]
public interface IFileSystemOperations
{
    /// <summary>
    /// Gets a kind of the filesystem.
    /// </summary>
    string Kind { get; }

    /// <summary>
    /// Gets a name of the filesystem.
    /// </summary>
    string? Name { get; }
}
