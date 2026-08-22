namespace TagBites.IO;

/// <summary>
/// Provides well-known values for <see cref="FileSystem.Kind"/>, identifying which underlying
/// storage a <see cref="FileSystem"/> instance is backed by.
/// </summary>
public static class KnowFileSystemKind
{
    /// <summary>
    /// The local disk file system.
    /// </summary>
    public const string Local = "local";
    /// <summary>
    /// A virtual file system composing directories/files from other file systems into a single tree.
    /// </summary>
    public const string Virtual = "virtual";
    /// <summary>
    /// An FTP file system.
    /// </summary>
    public const string Ftp = "ftp";
    /// <summary>
    /// An HTTP file system.
    /// </summary>
    public const string Http = "http";
    /// <summary>
    /// A ZIP archive file system.
    /// </summary>
    public const string Zip = "zip";
    /// <summary>
    /// An in-memory file system.
    /// </summary>
    public const string Memory = "memory";
}
