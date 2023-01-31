namespace TagBites.IO;

/// <summary>
/// Represents a metadata of file system link.
/// </summary>
public class FileSystemLinkMetadata : IFileSystemLinkMetadata
{
    /// <override />
    public bool? IsHidden { get; set; }
    /// <override />
    public bool? IsReadOnly { get; set; }
    /// <override />
    public DateTime? LastWriteTime { get; set; }
}
