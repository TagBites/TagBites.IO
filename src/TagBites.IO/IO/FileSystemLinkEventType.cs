namespace TagBites.IO
{
    /// <summary>
    /// Changes that might occur to a file/directory.
    /// </summary>
    public enum FileSystemLinkEventType
    {
        /// <summary>
        /// The creation of a file or folder.
        /// </summary>
        Create,
        /// <summary>
        ///  The change of a file or folder. The types of changes include: changes to size, attributes, security settings, last write, and last access time.
        /// </summary>
        Change,
        /// <summary>
        /// The deletion of a file or folder.
        /// </summary>
        Delete,
        /// <summary>
        /// The movement of a file or folder.
        /// </summary>
        Move
    }
}
