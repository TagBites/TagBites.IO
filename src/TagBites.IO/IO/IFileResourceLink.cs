using System.IO;
using System.Threading.Tasks;

namespace TagBites.IO
{
    /// <summary>
    /// Provides a mechanism for linking to the file/file version.
    /// </summary>
    public interface IFileResourceLink : IFileSystemLink
    {
        /// <summary>
        /// Gets the name without extension part of the file/file version.
        /// <returns>A string containing the name without extension part of the file/file version.</returns>
        /// </summary>
        string NameWithoutExtension { get; }
        /// <summary>
        /// Gets the extension part of the file/file version.
        /// <returns>A string containing the the extension part of the file/file version.</returns>
        /// </summary>
        string Extension { get; }

        /// <summary>
        /// Gets the hash value for the file/file version.
        /// <returns>A <see cref="FileHash"/> object representing hash value for the file/file version.</returns>
        /// </summary>
        FileHash Hash { get; }
        /// <summary>
        /// Gets the size, in bytes, of the file/file version.
        /// </summary>
        /// <returns>The size of the file/file version in bytes.</returns>
        long Length { get; }
        /// <summary>
        /// Gets the path to the content of the file/file version.
        /// </summary>
        /// <returns>A string representing the path to the content of the file/file version.</returns>
        string ContentPath { get; }


        /// <summary>
        /// Reads the file/file version.
        /// </summary>
        /// <returns>A read-only <see cref="Stream"/> on the specified file/file version.</returns>
        Stream Read();
        /// <summary>
        /// Asynchronously reads the file/file version.
        /// </summary>
        /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains a read-only <see cref="Stream"/> on the specified file/file version.</returns>
        Task<Stream> ReadAsync();

        /// <summary>
        /// Returns a value indicating whether the file/file version has equal content to other file/file version.
        /// </summary>
        /// <param name="other">The link to the file/file version to compare.</param>
        /// <returns><see langword="true" /> if the file/file version has equal content to other file/file version; otherwise, <see langword="false" />.</returns>
        bool HasEqualContent(IFileResourceLink other);
        /// <summary>
        /// Asynchronously returns a value indicating whether the file/file version has equal content to other file/file version.
        /// </summary>
        /// <param name="other">The link to the file/file version to compare.</param>
        /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains a <see langword="true" /> if the file/file version has equal content to other file/file version; otherwise, <see langword="false" />.</returns>
        Task<bool> HasEqualContentAsync(IFileResourceLink other);
    }
}
