using System.IO;
using System.Threading.Tasks;

namespace TagBites.IO.Operations
{
    public interface IFileSystemAsyncOperations : IFileSystemAsyncReadOperations
    {
        Task<IFileLinkInfo> WriteFileAsync(FileLink file, Stream stream);
        Task<IFileLinkInfo> MoveFileAsync(FileLink source, FileLink destination);
        Task DeleteFileAsync(FileLink file);

        Task<IFileSystemStructureLinkInfo> CreateDirectoryAsync(DirectoryLink directory);
        Task<IFileSystemStructureLinkInfo> MoveDirectoryAsync(DirectoryLink source, DirectoryLink destination);
        Task DeleteDirectoryAsync(DirectoryLink directory, bool recursive);

        Task<IFileSystemStructureLinkInfo> UpdateMetadataAsync(FileSystemStructureLink link, IFileSystemLinkMetadata metadata);
    }
}
