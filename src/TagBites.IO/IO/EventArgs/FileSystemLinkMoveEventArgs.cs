namespace TagBites.IO;

/// <summary>
/// Provides data for the directory events: <see cref="E:TagBites.IO.FileSystem.Moving"/> and <see cref="E:TagBites.IO.FileSystem.Moved"/>
/// </summary>
public class FileSystemLinkMoveEventArgs : FileSystemLinkChangeEventArgs
{
    /// <summary>
    /// Gets the link the file or directory is moved to.
    /// </summary>
    /// <returns>A <see cref="IFileSystemLink"/> object representing the destination of the move.</returns>
    public IFileSystemLink Destination { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="FileSystemLinkMoveEventArgs"/> class.
    /// </summary>
    /// <param name="link">The link to the file/directory/file version to move.</param>
    /// <param name="destination">The link to the destination file/directory/file version.</param>
    public FileSystemLinkMoveEventArgs(IFileSystemLink link, IFileSystemLink destination)
        : base(link, FileSystemLinkEventType.Move)
    {
        Destination = destination ?? throw new ArgumentNullException(nameof(destination));
    }
}
