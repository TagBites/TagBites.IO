namespace TagBites.IO;

/// <summary>
/// Specifies the file system synchronization mode.
/// </summary>
public enum FileSystemSynchronizeMode
{
    /// <summary>
    /// One way.
    /// </summary>
    OneWay,
    /// <summary>
    /// One way with remove not existing.
    /// </summary>
    OneWayWithRemoveNotExisting,
    /// <summary>
    /// Both ways using last write time.
    /// </summary>
    /// <remarks>
    /// Not currently implemented as a true bidirectional sync: <see cref="FileSystemExtensions.SyncWith(DirectoryLink, DirectoryLink, FileSystemSynchronizeMode, FileLinkContentEqualityComparer, FileSystemExceptionResolveDelegate)"/>
    /// and its overloads treat this value identically to <see cref="OneWay"/> (source is only ever copied to destination; destination is never propagated back).
    /// </remarks>
    BothWaysUsingLastWriteTime
}
