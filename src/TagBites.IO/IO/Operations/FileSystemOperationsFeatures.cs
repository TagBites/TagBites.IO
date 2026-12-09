namespace TagBites.IO.Operations;

/// <summary>
/// Specifies the optional features a file system operations object supports.
/// </summary>
/// <remarks>
/// The values match <see cref="FileSystemFeatures"/>, which reports them to a consumer
/// together with the features <see cref="FileSystem"/> derives on its own.
/// </remarks>
[Flags]
[PublicAPI]
public enum FileSystemOperationsFeatures
{
    /// <summary>
    /// The hidden attribute is stored and can be changed.
    /// </summary>
    HiddenAttribute = 1 << 0,
    /// <summary>
    /// The read only attribute is stored and can be changed.
    /// </summary>
    ReadOnlyAttribute = 1 << 1,
    /// <summary>
    /// The last write time is stored and can be changed.
    /// </summary>
    LastWriteTimeAttributes = 1 << 2,
    /// <summary>
    /// More than one write operation may run at a time.
    /// </summary>
    ConcurrentWriteOperations = 1 << 3,
    /// <summary>
    /// Directories are real objects of the storage.
    /// </summary>
    /// <remarks>
    /// When absent, a directory exists only as a prefix of a key, so an empty directory cannot be represented.
    /// </remarks>
    HierarchicalDirectories = 1 << 4,
    /// <summary>
    /// Every path resolves against the root, so <c>x</c> and <c>/x</c> name the same file or directory.
    /// </summary>
    /// <remarks>
    /// When present, every full name starts with the directory separator.
    /// When absent, a path without a leading separator may resolve against a working directory.
    /// </remarks>
    RootedPaths = 1 << 10
}
