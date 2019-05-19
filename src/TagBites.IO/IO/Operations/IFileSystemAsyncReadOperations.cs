using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace TagBites.IO.Operations
{
    public interface IFileSystemAsyncReadOperations
    {
        IFileSystemStructureLinkInfo GetLinkInfo(string fullName);

        Task<Stream> ReadFileAsync(FileLink file);

        Task<IList<IFileSystemStructureLinkInfo>> GetLinksAsync(DirectoryLink directory, FileSystem.ListingOptions options);
    }
}
