using TagBites.IO.Operations;

namespace TagBites.IO;

/// <summary>
/// Specifies the optional features a <see cref="FileSystem"/> supports.
/// </summary>
/// <remarks>
/// The values shared with <see cref="FileSystemOperationsFeatures"/> are declared by the underlying operations.
/// The rest are derived by <see cref="FileSystem"/> from the interfaces the operations implement, so no provider declares them.
/// </remarks>
[Flags]
[PublicAPI]
public enum FileSystemFeatures
{
    /// <summary>
    /// <inheritdoc cref="FileSystemOperationsFeatures.HiddenAttribute" />
    /// </summary>
    HiddenAttribute = 1 << 0,
    /// <summary>
    /// <inheritdoc cref="FileSystemOperationsFeatures.ReadOnlyAttribute" />
    /// </summary>
    ReadOnlyAttribute = 1 << 1,
    /// <summary>
    /// <inheritdoc cref="FileSystemOperationsFeatures.LastWriteTimeAttributes" />
    /// </summary>
    LastWriteTimeAttributes = 1 << 2,
    /// <summary>
    /// <inheritdoc cref="FileSystemOperationsFeatures.ConcurrentWriteOperations" />
    /// </summary>
    ConcurrentWriteOperations = 1 << 3,
    /// <summary>
    /// <inheritdoc cref="FileSystemOperationsFeatures.HierarchicalDirectories" />
    /// </summary>
    HierarchicalDirectories = 1 << 4,
    /// <summary>
    /// <inheritdoc cref="FileSystemOperationsFeatures.RootedPaths" />
    /// </summary>
    RootedPaths = 1 << 10,

    /// <summary>
    /// Files and directories can be created, changed and removed.
    /// </summary>
    /// <remarks>
    /// When absent, every write operation throws <see cref="NotSupportedException"/>.
    /// </remarks>
    WriteOperations = 1 << 5,
    /// <summary>
    /// Read and write rights can be queried before an operation runs.
    /// </summary>
    /// <remarks>
    /// The rights are advisory. They stop calls made through this API, not access to the storage itself.
    /// </remarks>
    Permissions = 1 << 6,
    /// <summary>
    /// Changes can be observed through <see cref="DirectoryLink.CreateWatcher"/>.
    /// </summary>
    Watcher = 1 << 7,
    /// <summary>
    /// Operations can be called synchronously.
    /// </summary>
    /// <remarks>
    /// This is about the shape of the call, not about directory synchronization.
    /// </remarks>
    SynchronousCalls = 1 << 8,
    /// <summary>
    /// Operations can be called asynchronously.
    /// </summary>
    AsynchronousCalls = 1 << 9
}
