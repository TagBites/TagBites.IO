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
        /// <param name="contentPath">The path to the content.</param>
        /// <returns>A <see cref="Stream"/> object representing a read-only stream for specified <paramref name="contentPath"/>.</returns>
        Stream Read(string contentPath);
        /// <summary>
        /// Writes a binary data related to the specific content path.
        /// </summary>
        /// <param name="contentPath">The path to the content.</param>
        /// <param name="data">The stream from which the content is written</param>
        /// <returns>A <see cref="string"/> representing a written data.</returns>
        string Write(string contentPath, Stream data);
        /// <summary>
        /// Deletes binary data related to the specific content path.
        /// </summary>
        /// <param name="contentPath">The path to the content.</param>
        void Delete(string contentPath);
    }
}
