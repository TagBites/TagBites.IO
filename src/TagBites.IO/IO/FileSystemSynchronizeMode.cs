namespace TagBites.IO
{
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
        BothWaysUsingLastWriteTime
    }
}
