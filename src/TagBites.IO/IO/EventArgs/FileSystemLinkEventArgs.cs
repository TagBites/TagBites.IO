using System;

namespace TagBites.IO
{
    /// <summary>
    /// Provides data for the directory events.
    /// </summary>
    public class FileSystemLinkEventArgs : System.EventArgs
    {
        /// <summary>
        /// Gets the link to the file/directory/file version.
        /// <return>A <see cref="IFileSystemLink"/> object representing the link to the file/directory/file version.</return>
        /// </summary>
        public IFileSystemLink Link { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="FileSystemLinkEventArgs"/> class.
        /// </summary>
        /// <param name="link">The link to the file/directory/file version.</param>
        public FileSystemLinkEventArgs(IFileSystemLink link)
        {
            Link = link ?? throw new ArgumentNullException(nameof(link));
        }
    }
}
