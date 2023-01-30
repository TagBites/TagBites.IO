using System.Threading.Tasks;

namespace TagBites.IO.Operations
{
    /// <summary>
    /// Provides basic async operations for <see cref="FileSystem"/>.
    /// </summary>
    public interface IFileSystemAsyncOperations : IFileSystemOperations
    {
        /// <summary>
        /// Returns information about a file/directory for the specified full name.
        /// </summary>
        /// <param name="fullName">The full path of the directory or file.</param>
        /// <returns>A <see cref="Task"/> of <see cref="IFileSystemStructureLinkInfo"/> representing information about a file/directory.</returns>
        Task<IFileSystemStructureLinkInfo> GetLinkInfoAsync(string fullName);
    }
}
