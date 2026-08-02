namespace TagBites.IO;

/// <summary>
/// Provides data for the directory events.
/// </summary>
[PublicAPI]
public abstract class FileSystemLinkEventArgs : EventArgs
{
    /// <summary>
    /// Gets the link to the file/directory/file version.
    /// </summary>
    /// <returns>A <see cref="IFileSystemLink"/> object representing the link to the file/directory/file version.</returns>
    public IFileSystemLink Link { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="FileSystemLinkEventArgs"/> class.
    /// </summary>
    /// <param name="link">The link to the file/directory/file version.</param>
    protected FileSystemLinkEventArgs(IFileSystemLink link)
    {
        Link = link ?? throw new ArgumentNullException(nameof(link));
    }
}
