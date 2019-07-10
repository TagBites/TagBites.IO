namespace TagBites.IO.Operations
{
    /// <summary>
    /// Provides a permissions mechanism for <see cref="FileSystem"/>.
    /// </summary>
    public interface IFileSystemPermissionsOperations
    {
        /// <summary>
        /// Determines whether a file/directory has access to read.
        /// </summary>
        /// <param name="link">The handle for the file/directory being checked.</param>
        /// <returns><see langword="true" /> if the file/directory can be read; otherwise, <see langword="false" />.</returns>
        bool HasReadAccess(FileSystemStructureLink link);
        /// <summary>
        /// Determines whether a file/directory has access to written.
        /// </summary>
        /// <param name="link">The handle for the file/directory being checked.</param>
        /// <returns><see langword="true" /> if the file/directory can be written; otherwise, <see langword="false" />.</returns>
        bool HasWriteAccess(FileSystemStructureLink link);
    }
}
