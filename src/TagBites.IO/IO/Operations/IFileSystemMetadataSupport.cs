#nullable enable
namespace TagBites.IO.Operations
{
    /// <summary>
    /// Provides a information about supported metadata in <see cref="FileSystem"/>.
    /// </summary>
    public interface IFileSystemMetadataSupport
    {
        /// <summary>
        /// Gets whether file system supports hidden metadata. 
        /// </summary>
        public bool SupportsIsHiddenMetadata { get; }
        /// <summary>
        /// Gets whether file system supports readonly metadata. 
        /// </summary>
        public bool SupportsIsReadOnlyMetadata { get; }
        /// <summary>
        /// Gets whether file system supports last write time metadata. 
        /// </summary>
        public bool SupportsLastWriteTimeMetadata { get; }
    }
}
