using TagBites.IO.Systems;

namespace TagBites.IO;

/// <summary>
/// Exposes static methods for creating an in-memory file system.
/// </summary>
/// <remarks>
/// The content is held by the returned <see cref="FileSystem"/> instance and never reaches a disk
/// or any external storage. Disposing the instance releases it.
/// </remarks>
[PublicAPI]
public static class MemoryFileSystem
{
    /// <summary>
    /// Creates a new, empty in-memory file system.
    /// </summary>
    /// <remarks>
    /// Each call returns a separate file system, so two of them share no content.
    /// Hidden, read-only and last write time metadata are supported, as are permissions
    /// and direct stream access. Changes raise no watcher notification.
    /// </remarks>
    /// <returns>A <see cref="FileSystem"/> object backed entirely by memory.</returns>
    public static FileSystem CreateMemory() => new(new MemoryFileSystemOperations());
}
