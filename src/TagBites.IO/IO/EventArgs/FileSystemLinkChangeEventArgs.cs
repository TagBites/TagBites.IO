namespace TagBites.IO
{
    /// <summary>
    /// Provides data for the directory events: <see cref="E:TagBites.IO.FileSystem.Creating"/>,
    /// <see cref="E:TagBites.IO.FileSystem.Created"/>,
    /// <see cref="E:TagBites.IO.FileSystem.Changing"/>,
    /// <see cref="E:TagBites.IO.FileSystem.Changed"/>,
    /// <see cref="E:TagBites.IO.FileSystem.Deleting"/>,
    /// <see cref="E:TagBites.IO.FileSystem.Deleted"/>.
    /// </summary>
    public class FileSystemLinkChangeEventArgs : FileSystemLinkEventArgs
    {
        /// <summary>
        /// Gets the type of file/directory event that occured.
        /// </summary>
        /// <returns>One of the <see cref="FileSystemLinkEventType" /> values that represents the kind of change detected in the file system.</returns>
        public FileSystemLinkEventType EventType { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="FileSystemLinkChangeEventArgs"/> class.
        /// </summary>
        /// <param name="link">The link to the file/directory/file version to change.</param>
        /// <param name="eventType">The type of file/directory event that occured.</param>
        public FileSystemLinkChangeEventArgs(IFileSystemLink link, FileSystemLinkEventType eventType)
            : base(link)
        {
            EventType = eventType;
        }
    }
}
