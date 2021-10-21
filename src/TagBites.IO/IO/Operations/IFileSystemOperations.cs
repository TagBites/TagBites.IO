namespace TagBites.IO.Operations
{
    /// <summary>
    /// Provides basic operations for <see cref="FileSystem"/>.
    /// </summary>
    public interface IFileSystemOperations
    {
        /// <summary>
        /// Returns information about a file/directory for the specified full name.
        /// </summary>
        /// <param name="fullName">The full path of the directory or file.</param>
        /// <returns>A <see cref="IFileSystemStructureLinkInfo"/> representing information about a file/directory.</returns>
        IFileSystemStructureLinkInfo GetLinkInfo(string fullName);

        /// <summary>
        /// Gets a correct path for specified path.
        /// </summary>
        /// <param name="path">The path to correct.</param>
        /// <returns>A <see cref="string"/> representing the correct path.</returns>
        string CorrectPath(string path);
    }
}
