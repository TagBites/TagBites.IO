using System.IO;
using System.Threading.Tasks;

namespace TagBites.IO.Operations
{
    internal class SynchToAsyncWriteOperationsWrapper : SynchToAsyncReadOperationsWrapper, IFileSystemAsyncWriteOperations
    {
        private IFileSystemWriteOperations Proxy { get; }

        public SynchToAsyncWriteOperationsWrapper(IFileSystemWriteOperations operations)
            : base(operations)
        {
            Proxy = operations;
        }



        public Task<IFileLinkInfo> CreateNewFileAsync(FileLink file, Stream stream) => Task.Run(() => Proxy.CreateNewFile(file, stream));
        public Task<IFileLinkInfo> WriteFileAsync(FileLink file, Stream stream) => Task.Run(() => Proxy.WriteFile(file, stream));
        public Task<IFileLinkInfo> MoveFileAsync(FileLink source, FileLink destination) => Task.Run(() => Proxy.MoveFile(source, destination));
        public Task DeleteFileAsync(FileLink file) => Task.Run(() => Proxy.DeleteFile(file));

        public Task<IFileSystemStructureLinkInfo> CreateDirectoryAsync(DirectoryLink directory) => Task.Run(() => Proxy.CreateDirectory(directory));
        public Task<IFileSystemStructureLinkInfo> MoveDirectoryAsync(DirectoryLink source, DirectoryLink destination) => Task.Run(() => Proxy.MoveDirectory(source, destination));
        public Task DeleteDirectoryAsync(DirectoryLink directory, bool recursive) => Task.Run(() => Proxy.DeleteDirectory(directory, recursive));

        public Task<IFileSystemStructureLinkInfo> UpdateMetadataAsync(FileSystemStructureLink link, IFileSystemLinkMetadata metadata) => Task.Run(() => Proxy.UpdateMetadata(link, metadata));
    }
}
