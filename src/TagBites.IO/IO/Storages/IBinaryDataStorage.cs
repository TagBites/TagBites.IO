using System.IO;

namespace TagBites.IO.Storages
{
    /// <summary>
    /// Provides read, write and delete functionality for binary data storage.
    /// </summary>
    public interface IBinaryDataStorage
    {
        /// <summary>
        /// Reads a binary data related to the specific content path.
        /// </summary>
        /// <param name="contentPath">The storage path to the content.</param>
        /// <returns>A <see cref="Stream"/> object representing a read-only stream for specified <paramref name="contentPath"/>.</returns>
        Stream Read(string contentPath);

        /// <summary>
        /// Writes a binary data related to the specific resource.
        /// </summary>
        /// <param name="extension">The file extension.</param>
        /// <param name="stream">The stream from which the content is written.</param>
        /// <returns>A <see cref="string"/> representing a storage path to written data.</returns>
        string Write(string extension, Stream stream);

        /// <summary>
        /// Deletes binary data related to the specific content path.
        /// </summary>
        /// <param name="contentPath">The storage path to the content.</param>
        /// <returns>Returns <code>true</code> when data related to the specific content path was successfully deleted, otherwise <code>false</code>.</returns>
        bool Delete(string contentPath);
    }
}
